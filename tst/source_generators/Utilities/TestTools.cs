// <copyright file="TestTools.cs" company="VoxelGame">
//     VoxelGame - a voxel-based video game.
//     Copyright (C) 2026 Jean Patrick Mathes
//
//     This program is free software: you can redistribute it and/or modify
//     it under the terms of the GNU General Public License as published by
//     the Free Software Foundation, either version 3 of the License, or
//     (at your option) any later version.
//
//     This program is distributed in the hope that it will be useful,
//     but WITHOUT ANY WARRANTY; without even the implied warranty of
//     MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//     GNU General Public License for more details.
//
//     You should have received a copy of the GNU General Public License
//     along with this program.  If not, see <https://www.gnu.org/licenses/>.
// </copyright>
// <author>jeanpmathes</author>

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using VoxelGame.SourceGenerators.Generators;
using Xunit;

namespace VoxelGame.SourceGenerators.Tests.Utilities;

/// <summary>
///     Tools to help with testing source generators.
/// </summary>
public static class TestTools
{
    private static readonly CSharpParseOptions parseOptions = new CSharpParseOptions(LanguageVersion.Preview, DocumentationMode.Diagnose)
        .WithFeatures([new KeyValuePair<String, String>("InterceptorsNamespaces", AccessInterceptorGenerator.InterceptorNamespace)]);

    /// <summary>
    ///     Runs a generator and gets one of the generated files.
    /// </summary>
    /// <param name="source">The source code to process.</param>
    /// <param name="fileSuffix">The suffix of the generated file path.</param>
    /// <param name="dependencies">Types whose assemblies are added as metadata references.</param>
    /// <typeparam name="T">The generator type.</typeparam>
    /// <returns>The text of the generated file whose path ends with the given suffix.</returns>
    public static String RunGenerator<T>(String source, String fileSuffix, params Type[] dependencies) where T : IIncrementalGenerator, new()
    {
        return RunGenerator<T>([source], fileSuffix, dependencies);
    }

    /// <summary>
    ///     Runs a generator on several source files and gets one of the generated files.
    /// </summary>
    /// <param name="sources">The source files to process.</param>
    /// <param name="fileSuffix">The suffix of the generated file path.</param>
    /// <param name="dependencies">Types whose assemblies are added as metadata references.</param>
    /// <typeparam name="T">The generator type.</typeparam>
    /// <returns>The text of the generated file whose path ends with the given suffix.</returns>
    public static String RunGenerator<T>(String[] sources, String fileSuffix, params Type[] dependencies) where T : IIncrementalGenerator, new()
    {
        GeneratorDriver driver = CreateDriver<T>(trackSteps: false).RunGenerators(CreateCompilation(sources, dependencies));

        SyntaxTree generated = driver.GetRunResult().GeneratedTrees.Single(t => t.FilePath.EndsWith(fileSuffix, StringComparison.OrdinalIgnoreCase));

        return generated.GetText().ToString();
    }

    /// <summary>
    ///     Runs a generator and compiles the sources together with the generated code.
    /// </summary>
    /// <param name="sources">The source files to process.</param>
    /// <param name="dependencies">Types whose assemblies are added as metadata references.</param>
    /// <typeparam name="T">The generator type.</typeparam>
    /// <returns>The diagnostics that the generator reports, followed by the errors of the compilation.</returns>
    public static IReadOnlyList<Diagnostic> RunGeneratorAndCompile<T>(String[] sources, params Type[] dependencies) where T : IIncrementalGenerator, new()
    {
        return RunGeneratorAndCompile<T>(sources, DiagnosticSeverity.Error, dependencies);
    }

    /// <summary>
    ///     Runs a generator and compiles the sources together with the generated code, including warnings.
    /// </summary>
    /// <param name="sources">The source files to process.</param>
    /// <param name="dependencies">Types whose assemblies are added as metadata references.</param>
    /// <typeparam name="T">The generator type.</typeparam>
    /// <returns>The diagnostics that the generator reports, followed by the errors and warnings of the compilation.</returns>
    public static IReadOnlyList<Diagnostic> RunGeneratorAndCompileWithWarnings<T>(String[] sources, params Type[] dependencies) where T : IIncrementalGenerator, new()
    {
        return RunGeneratorAndCompile<T>(sources, DiagnosticSeverity.Warning, dependencies);
    }

    private static IReadOnlyList<Diagnostic> RunGeneratorAndCompile<T>(String[] sources, DiagnosticSeverity minimumSeverity, Type[] dependencies) where T : IIncrementalGenerator, new()
    {
        CreateDriver<T>(trackSteps: false).RunGeneratorsAndUpdateCompilation(CreateCompilation(sources, dependencies), out Compilation output, out ImmutableArray<Diagnostic> diagnostics);

        return [.. diagnostics, .. output.GetDiagnostics().Where(d => d.Severity >= minimumSeverity)];
    }

    /// <summary>
    ///     Runs a generator, adds an unrelated class to the source, runs the generator again, and asserts that the second
    ///     run reuses all outputs of the first one.
    /// </summary>
    /// <param name="source">The source code to process.</param>
    /// <param name="dependencies">Types whose assemblies are added as metadata references.</param>
    /// <typeparam name="T">The generator type.</typeparam>
    public static void AssertCachedAfterUnrelatedEdit<T>(String source, params Type[] dependencies) where T : IIncrementalGenerator, new()
    {
        AssertCachedAfterUnrelatedEdit<T>([source], dependencies);
    }

    /// <summary>
    ///     Runs a generator, adds an unrelated class to the first source, runs the generator again, and asserts that the
    ///     second run reuses all outputs of the first one.
    /// </summary>
    /// <param name="sources">The source files to process.</param>
    /// <param name="dependencies">Types whose assemblies are added as metadata references.</param>
    /// <typeparam name="T">The generator type.</typeparam>
    public static void AssertCachedAfterUnrelatedEdit<T>(String[] sources, params Type[] dependencies) where T : IIncrementalGenerator, new()
    {
        GeneratorDriver driver = CreateDriver<T>(trackSteps: true);

        CSharpCompilation compilation = CreateCompilation(sources, dependencies);
        driver = driver.RunGenerators(compilation);

        String editedSource = $"{sources[0]}\ninternal static class UnrelatedEdit {{}}\n";

        compilation = compilation.ReplaceSyntaxTree(compilation.SyntaxTrees.First(), CSharpSyntaxTree.ParseText(editedSource, parseOptions));
        driver = driver.RunGenerators(compilation);

        AssertAllOutputsCached(driver);
    }

    private static void AssertAllOutputsCached(GeneratorDriver driver)
    {
        List<IncrementalStepRunReason> reasons =
        [
            .. driver.GetRunResult().Results.Single().TrackedOutputSteps
                .SelectMany(pair => pair.Value)
                .SelectMany(step => step.Outputs)
                .Select(output => output.Reason)
        ];

        Assert.NotEmpty(reasons);
        Assert.All(reasons, reason => Assert.Equal(IncrementalStepRunReason.Cached, reason));
    }

    private static CSharpGeneratorDriver CreateDriver<T>(Boolean trackSteps) where T : IIncrementalGenerator, new()
    {
        return CSharpGeneratorDriver.Create(
            [new T().AsSourceGenerator()],
            parseOptions: parseOptions,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackSteps));
    }

    private static CSharpCompilation CreateCompilation(String[] sources, Type[] dependencies)
    {
        HashSet<Assembly> assemblies = [];

        foreach (Type dependency in dependencies) assemblies.Add(dependency.Assembly);

        return CSharpCompilation.Create("compilation",
            sources.Select(source => CSharpSyntaxTree.ParseText(source, parseOptions)),
            [
                .. ((String) AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).Select(path => MetadataReference.CreateFromFile(path)),
                .. assemblies.Select(assembly => MetadataReference.CreateFromFile(assembly.Location))
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
    }
}
