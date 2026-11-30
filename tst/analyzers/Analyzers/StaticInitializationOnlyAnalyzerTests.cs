// <copyright file="StaticInitializationOnlyAnalyzerTests.cs" company="VoxelGame">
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
using Verifier = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<VoxelGame.Analyzers.Analyzers.StaticInitializationOnlyAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;

namespace VoxelGame.Analyzers.Tests.Analyzers;

[TestSubject(typeof(StaticInitializationOnlyAnalyzer))]
public class StaticInitializationOnlyAnalyzerTests
{
    private const String Method = "API.Declare()";

    private static String GetTestCode(String members)
    {
        return $$"""
                 using System;
                 using VoxelGame.Annotations.Attributes;

                 namespace TestNamespace;

                 public static class API
                 {
                     [StaticInitializationOnly]
                     public static Int32 Declare() => 0;

                     [StaticInitializationOnly]
                     public static Int32 DeclareExtension(this User user) => 0;
                 }

                 public class User
                 {
                     {{members}}
                 }
                 """;
    }

    private static Task RunAsync(String members, Boolean expectDiagnostic, String method = Method)
    {
        CSharpAnalyzerTest<StaticInitializationOnlyAnalyzer, DefaultVerifier> test = new()
        {
            TestCode = GetTestCode(members),
            ReferenceAssemblies = TestTools.DefaultAssembly,
            SolutionTransforms = {TestTools.DefaultSolutionTransform},
            TestState =
            {
                AdditionalReferences =
                {
                    MetadataReference.CreateFromFile(typeof(StaticInitializationOnlyAttribute).Assembly.Location)
                }
            }
        };

        if (expectDiagnostic)
            test.ExpectedDiagnostics.Add(Verifier.Diagnostic(StaticInitializationOnlyAnalyzer.DiagnosticID).WithLocation(0).WithArguments(method));

        return test.RunAsync();
    }

    [Fact]
    public async Task StaticInitializationOnlyAnalyzer_ShouldAcceptCallInStaticFieldInitializer()
    {
        await RunAsync("private static readonly Int32 value = API.Declare();", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticInitializationOnlyAnalyzer_ShouldAcceptCallInStaticPropertyInitializer()
    {
        await RunAsync("private static Int32 Value { get; } = API.Declare();", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticInitializationOnlyAnalyzer_ShouldAcceptCallInStaticConstructor()
    {
        await RunAsync("static User() { API.Declare(); }", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticInitializationOnlyAnalyzer_ShouldAcceptCallInMarkedMethod()
    {
        await RunAsync("[StaticInitializationOnly] private static void Forward() { API.Declare(); }", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticInitializationOnlyAnalyzer_ShouldReportCallInInstanceFieldInitializer()
    {
        await RunAsync("private readonly Int32 value = {|#0:API.Declare()|};", expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticInitializationOnlyAnalyzer_ShouldReportCallInStaticPropertyGetter()
    {
        await RunAsync("private static Int32 Value => {|#0:API.Declare()|};", expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticInitializationOnlyAnalyzer_ShouldReportCallInInstanceConstructor()
    {
        await RunAsync("public User() { {|#0:API.Declare()|}; }", expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticInitializationOnlyAnalyzer_ShouldReportCallInUnmarkedMethod()
    {
        await RunAsync("private static void Run() { {|#0:API.Declare()|}; }", expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticInitializationOnlyAnalyzer_ShouldReportCallInLambdaInStaticConstructor()
    {
        await RunAsync("static User() { Func<Int32> later = static () => {|#0:API.Declare()|}; }", expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticInitializationOnlyAnalyzer_ShouldReportCallInLocalFunctionInStaticConstructor()
    {
        await RunAsync("static User() { static Int32 Later() => {|#0:API.Declare()|}; }", expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticInitializationOnlyAnalyzer_ShouldReportMethodGroupInStaticConstructor()
    {
        await RunAsync("static User() { Func<Int32> later = {|#0:API.Declare|}; }", expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticInitializationOnlyAnalyzer_ShouldAcceptNameOfInUnmarkedMethod()
    {
        await RunAsync("private static String Name() => nameof(API.Declare);", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticInitializationOnlyAnalyzer_ShouldAcceptExtensionCallInStaticConstructor()
    {
        await RunAsync("static User() { new User().DeclareExtension(); }", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticInitializationOnlyAnalyzer_ShouldReportExtensionCallInUnmarkedMethod()
    {
        await RunAsync("private void Run() { {|#0:this.DeclareExtension()|}; }", expectDiagnostic: true, "API.DeclareExtension(User)");
    }
}
