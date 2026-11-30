// <copyright file="HostedPropertyFieldAnalyzerTests.cs" company="VoxelGame">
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
using Xunit;
using Verifier = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<VoxelGame.Analyzers.Analyzers.HostedPropertyFieldAnalyzer, Microsoft.CodeAnalysis.Testing.DefaultVerifier>;

namespace VoxelGame.Analyzers.Tests.Analyzers;

[TestSubject(typeof(HostedPropertyFieldAnalyzer))]
public class HostedPropertyFieldAnalyzerTests
{
    private const String BindingsStub = """

                                        namespace VoxelGame.GUI.Bindings
                                        {
                                            public abstract class PropertyHost {}

                                            public class Property<T> {}

                                            public class Property<TValue, THost> : Property<TValue> {}
                                        }
                                        """;

    private static async Task RunAsync(String source, params DiagnosticResult[] expected)
    {
        CSharpAnalyzerTest<HostedPropertyFieldAnalyzer, DefaultVerifier> test = new()
        {
            TestCode = source + BindingsStub,

            ReferenceAssemblies = TestTools.DefaultAssembly,
            SolutionTransforms = {TestTools.DefaultSolutionTransform}
        };

        test.ExpectedDiagnostics.AddRange(expected);

        await test.RunAsync();
    }

    private static DiagnosticResult Expect(Int32 marker, String field, DiagnosticDescriptor rule)
    {
        return Verifier.Diagnostic(rule).WithLocation(marker).WithArguments(field);
    }

    [Fact]
    public async Task HostedPropertyFieldAnalyzer_ShouldNotReportWhenFieldsAreDeclaredCorrectly()
    {
        const String source = """
                              using System;
                              using VoxelGame.GUI.Bindings;

                              public class OpenClass : PropertyHost
                              {
                                  protected static readonly Property<Int32, OpenClass> SizeProperty = new();
                                  public static readonly Int32 Count = 0;
                              }

                              public sealed class SealedClass : PropertyHost
                              {
                                  private static readonly Property<Int32, SealedClass> sizeProperty = new();
                              }

                              public sealed class NotAHost
                              {
                                  private readonly Property<Int32> property = new();
                              }
                              """;

        await RunAsync(source);
    }

    [Fact]
    public async Task HostedPropertyFieldAnalyzer_ShouldReportWhenNameLacksSuffix()
    {
        const String source = """
                              using System;
                              using VoxelGame.GUI.Bindings;

                              public class TestClass : PropertyHost
                              {
                                  protected static readonly Property<Int32, TestClass> {|#0:SizeProp|} = new();
                                  protected static readonly Property<Int32, TestClass> {|#1:Property|} = new();
                              }
                              """;

        await RunAsync(source,
            Expect(marker: 0, "SizeProp", HostedPropertyFieldAnalyzer.MissingSuffixRule),
            Expect(marker: 1, "Property", HostedPropertyFieldAnalyzer.MissingSuffixRule));
    }

    [Fact]
    public async Task HostedPropertyFieldAnalyzer_ShouldReportWhenFieldIsNotStaticReadonly()
    {
        const String source = """
                              using System;
                              using VoxelGame.GUI.Bindings;

                              public class TestClass : PropertyHost
                              {
                                  protected readonly Property<Int32, TestClass> {|#0:SizeProperty|} = new();
                                  protected static Property<Int32, TestClass> {|#1:CountProperty|} = new();
                              }
                              """;

        await RunAsync(source,
            Expect(marker: 0, "SizeProperty", HostedPropertyFieldAnalyzer.NotStaticReadonlyRule),
            Expect(marker: 1, "CountProperty", HostedPropertyFieldAnalyzer.NotStaticReadonlyRule));
    }

    [Fact]
    public async Task HostedPropertyFieldAnalyzer_ShouldReportWhenFieldOfOpenClassIsNotProtected()
    {
        const String source = """
                              using System;
                              using VoxelGame.GUI.Bindings;

                              public class TestClass : PropertyHost
                              {
                                  public static readonly Property<Int32, TestClass> {|#0:SizeProperty|} = new();
                                  private static readonly Property<Int32, TestClass> {|#1:countProperty|} = new();
                              }
                              """;

        await RunAsync(source,
            Expect(marker: 0, "SizeProperty", HostedPropertyFieldAnalyzer.NotProtectedRule),
            Expect(marker: 1, "countProperty", HostedPropertyFieldAnalyzer.NotProtectedRule));
    }

    [Fact]
    public async Task HostedPropertyFieldAnalyzer_ShouldReportWhenFieldOfSealedClassIsNotPrivate()
    {
        const String source = """
                              using System;
                              using VoxelGame.GUI.Bindings;

                              public sealed class TestClass : PropertyHost
                              {
                                  public static readonly Property<Int32, TestClass> {|#0:SizeProperty|} = new();
                              }
                              """;

        await RunAsync(source,
            Expect(marker: 0, "SizeProperty", HostedPropertyFieldAnalyzer.NotPrivateRule));
    }
}
