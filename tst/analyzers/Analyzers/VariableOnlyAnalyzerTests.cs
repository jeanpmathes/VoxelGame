// <copyright file="VariableOnlyAnalyzerTests.cs" company="VoxelGame">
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
using System.Threading.Tasks;
using JetBrains.Annotations;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using VoxelGame.Analyzers.Analyzers;
using VoxelGame.Analyzers.Tests.Utilities;
using VoxelGame.Annotations.Attributes;
using Xunit;
using Verifier = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<VoxelGame.Analyzers.Analyzers.VariableOnlyAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;

namespace VoxelGame.Analyzers.Tests.Analyzers;

[TestSubject(typeof(VariableOnlyAnalyzer))]
public class VariableOnlyAnalyzerTests
{
    private static String GetTestCode(String body)
    {
        return $$"""
                 #nullable enable

                 using System;
                 using System.Collections;
                 using VoxelGame.Annotations.Attributes;

                 namespace TestNamespace;

                 public class API
                 {
                     public API([VariableOnly] Object target) {}

                     public static void Run<T>([VariableOnly] T target, Object? other = null) {}

                     public static void Number([VariableOnly] Int32 target) {}
                 }

                 public class Bag : IEnumerable
                 {
                     public IEnumerator GetEnumerator() => Array.Empty<Object>().GetEnumerator();
                 }

                 public static class TargetExtensions
                 {
                     public static void Watch<T>([VariableOnly] this T target) where T : class {}

                     public static void Add([VariableOnly] this Bag target, Int32 item) {}
                 }

                 public class Target
                 {
                     private readonly Target? field = null;

                     public Target Property => this;

                     public Target Create() => new();

                     public static implicit operator Int32(Target target) => 0;

                     public void Use(Target parameter, Int32 number)
                     {
                         {{body}}
                     }
                 }
                 """;
    }

    private static Task RunAsync(String body, Boolean expectDiagnostic, String method = "API.Run<T>(T, object?)")
    {
        CSharpAnalyzerTest<VariableOnlyAnalyzer, DefaultVerifier> test = new()
        {
            TestCode = GetTestCode(body),
            ReferenceAssemblies = TestTools.DefaultAssembly,
            SolutionTransforms = {TestTools.DefaultSolutionTransform},
            TestState =
            {
                AdditionalReferences =
                {
                    MetadataReference.CreateFromFile(typeof(VariableOnlyAttribute).Assembly.Location)
                }
            }
        };

        if (expectDiagnostic)
            test.ExpectedDiagnostics.Add(Verifier.Diagnostic(VariableOnlyAnalyzer.DiagnosticID).WithLocation(0).WithArguments("target", method));

        return test.RunAsync();
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldAcceptLocalVariable()
    {
        await RunAsync(body: """
                             Target local = parameter;
                             API.Run(local);
                             """,
            expectDiagnostic: false);
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldAcceptParameter()
    {
        await RunAsync("API.Run(parameter);", expectDiagnostic: false);
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldAcceptThis()
    {
        await RunAsync("API.Run(this);", expectDiagnostic: false);
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldAcceptParameterWithConversion()
    {
        await RunAsync("_ = new API(number);", expectDiagnostic: false);
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldAcceptParameterAsExtensionReceiver()
    {
        await RunAsync("parameter.Watch();", expectDiagnostic: false);
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldAcceptLambdaParameter()
    {
        await RunAsync("Action<Target> action = static target => API.Run(target);", expectDiagnostic: false);
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldAcceptLocalAsNullConditionalExtensionReceiver()
    {
        await RunAsync(body: """
                             Target? local = parameter;
                             local?.Watch();
                             """,
            expectDiagnostic: false);
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldIgnoreUnmarkedParameters()
    {
        await RunAsync("API.Run(parameter, Property);", expectDiagnostic: false);
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldRejectPropertyAccess()
    {
        await RunAsync("API.Run({|#0:parameter.Property|});", expectDiagnostic: true);
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldRejectFieldAccess()
    {
        await RunAsync("API.Run({|#0:field|});", expectDiagnostic: true);
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldRejectMethodResult()
    {
        await RunAsync("API.Run({|#0:Create()|});", expectDiagnostic: true);
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldRejectObjectCreation()
    {
        await RunAsync("API.Run({|#0:new Target()|});", expectDiagnostic: true);
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldRejectTupleLiteral()
    {
        await RunAsync("API.Run({|#0:(parameter, number)|});", expectDiagnostic: true);
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldRejectPropertyAccessWithConversion()
    {
        await RunAsync("_ = new API({|#0:parameter.Property|});", expectDiagnostic: true, "API.API(object)");
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldRejectPropertyAccessAsExtensionReceiver()
    {
        await RunAsync("{|#0:Property|}.Watch();", expectDiagnostic: true, "TargetExtensions.Watch<T>(T)");
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldRejectPropertyAsNullConditionalExtensionReceiver()
    {
        await RunAsync("{|#0:parameter.Property|}?.Watch();", expectDiagnostic: true, "TargetExtensions.Watch<T>(T)");
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldRejectUserDefinedConversion()
    {
        await RunAsync("API.Number({|#0:parameter|});", expectDiagnostic: true, "API.Number(int)");
    }

    [Fact]
    public async Task VariableOnlyAnalyzer_ShouldRejectImplicitReceiverOfCollectionInitializer()
    {
        await RunAsync("_ = new {|#0:Bag|} { 1 };", expectDiagnostic: true, "TargetExtensions.Add(Bag, int)");
    }
}
