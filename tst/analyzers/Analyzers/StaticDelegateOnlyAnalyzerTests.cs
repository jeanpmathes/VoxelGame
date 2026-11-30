// <copyright file="StaticDelegateOnlyAnalyzerTests.cs" company="VoxelGame">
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
using Verifier = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<VoxelGame.Analyzers.Analyzers.StaticDelegateOnlyAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;

namespace VoxelGame.Analyzers.Tests.Analyzers;

[TestSubject(typeof(StaticDelegateOnlyAnalyzer))]
public class StaticDelegateOnlyAnalyzerTests
{
    private static String GetTestCode(String body)
    {
        return $$"""
                 #nullable enable

                 using System;
                 using VoxelGame.Annotations.Attributes;

                 namespace TestNamespace;

                 public class API
                 {
                     public API([StaticDelegateOnly] Func<Int32, Int32> function) {}

                     public static void Run([StaticDelegateOnly] Func<Int32, Int32> function, Func<Int32, Int32>? other = null) {}

                     public static void Generic<T>([StaticDelegateOnly] Func<T, T> function) {}

                     public static void Optional([StaticDelegateOnly] Func<Int32, Int32>? function = null) {}

                     public void Instance([StaticDelegateOnly] Func<Int32, Int32> function) {}
                 }

                 public static class UserExtensions
                 {
                     public static Int32 Shift(this User user, Int32 x) => x + 1;

                     public static Int32 Identity(this Int32 x) => x;
                 }

                 public class User
                 {
                     private Int32 captured;

                     private static Int32 Twice(Int32 x) => x * 2;

                     private Int32 Add(Int32 x) => x + captured;

                     public void Use(Func<Int32, Int32> unmarked, [StaticDelegateOnly] Func<Int32, Int32> marked)
                     {
                         {{body}}
                     }
                 }
                 """;
    }

    private static Task RunAsync(String body, Boolean expectDiagnostic, String method = "API.Run(Func<int, int>, Func<int, int>?)")
    {
        CSharpAnalyzerTest<StaticDelegateOnlyAnalyzer, DefaultVerifier> test = new()
        {
            TestCode = GetTestCode(body),
            ReferenceAssemblies = TestTools.DefaultAssembly,
            SolutionTransforms = {TestTools.DefaultSolutionTransform},
            TestState =
            {
                AdditionalReferences =
                {
                    MetadataReference.CreateFromFile(typeof(StaticDelegateOnlyAttribute).Assembly.Location)
                }
            }
        };

        if (expectDiagnostic)
            test.ExpectedDiagnostics.Add(Verifier.Diagnostic(StaticDelegateOnlyAnalyzer.DiagnosticID).WithLocation(0).WithArguments("function", method));

        return test.RunAsync();
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldAcceptStaticLambda()
    {
        await RunAsync("API.Run(static x => x + 1);", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldAcceptStaticAnonymousMethod()
    {
        await RunAsync("API.Run(static delegate(Int32 x) { return x; });", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldAcceptStaticMethodGroup()
    {
        await RunAsync("API.Run(Twice);", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldAcceptUnboundExtensionMethodGroup()
    {
        await RunAsync("API.Run(UserExtensions.Identity);", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldAcceptNull()
    {
        await RunAsync("API.Optional(null);", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldAcceptOmittedOptionalArgument()
    {
        await RunAsync("API.Optional();", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldAcceptForwardedMarkedParameter()
    {
        await RunAsync("API.Run(marked);", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldAcceptStaticLambdaForGenericMethod()
    {
        await RunAsync("API.Generic<String>(static s => s);", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldAcceptStaticLambdaForConstructor()
    {
        await RunAsync("_ = new API(static x => x);", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldAcceptStaticLambdaForInstanceMethod()
    {
        await RunAsync("new API(static x => x).Instance(static x => x);", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldAcceptStaticLambdaAsNamedArgument()
    {
        await RunAsync("API.Run(other: x => x + captured, function: static x => x);", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldIgnoreUnmarkedParameters()
    {
        await RunAsync("API.Run(static x => x, unmarked);", expectDiagnostic: false);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldRejectCapturingLambda()
    {
        await RunAsync("API.Run({|#0:x => x + captured|});", expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldRejectNonStaticLambdaWithoutCapture()
    {
        await RunAsync("API.Run({|#0:x => x|});", expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldRejectNonStaticAnonymousMethod()
    {
        await RunAsync("API.Run({|#0:delegate(Int32 x) { return x; }|});", expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldRejectInstanceMethodGroup()
    {
        await RunAsync("API.Run({|#0:Add|});", expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldRejectBoundExtensionMethodGroup()
    {
        await RunAsync("API.Run({|#0:this.Shift|});", expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldRejectUnmarkedParameter()
    {
        await RunAsync("API.Run({|#0:unmarked|});", expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldRejectLocalVariable()
    {
        await RunAsync(body: """
                             Func<Int32, Int32> local = static x => x;
                             API.Run({|#0:local|});
                             """,
            expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldRejectLambdaParameterOfEnclosingLambda()
    {
        await RunAsync("Action<Func<Int32, Int32>> forward = static function => API.Run({|#0:function|});", expectDiagnostic: true);
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldRejectCapturingLambdaForGenericMethod()
    {
        await RunAsync("API.Generic<Int32>({|#0:x => x + captured|});", expectDiagnostic: true, "API.Generic<T>(Func<T, T>)");
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldRejectCapturingLambdaForConstructor()
    {
        await RunAsync("_ = new API({|#0:x => x + captured|});", expectDiagnostic: true, "API.API(Func<int, int>)");
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldRejectCapturingLambdaForInstanceMethod()
    {
        await RunAsync("new API(static x => x).Instance({|#0:x => x + captured|});", expectDiagnostic: true, "API.Instance(Func<int, int>)");
    }

    [Fact]
    public async Task StaticDelegateOnlyAnalyzer_ShouldRejectCapturingLambdaAsNamedArgument()
    {
        await RunAsync("API.Run(other: static x => x, function: {|#0:x => x + captured|});", expectDiagnostic: true);
    }
}
