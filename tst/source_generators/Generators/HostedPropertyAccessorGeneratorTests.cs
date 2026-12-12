// <copyright file="HostedPropertyAccessorGeneratorTests.cs" company="VoxelGame">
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
using JetBrains.Annotations;
using Microsoft.CodeAnalysis;
using VoxelGame.Annotations.Attributes;
using VoxelGame.SourceGenerators.Generators;
using VoxelGame.SourceGenerators.Tests.Utilities;
using Xunit;

namespace VoxelGame.SourceGenerators.Tests.Generators;

[TestSubject(typeof(HostedPropertyAccessorGenerator))]
public class HostedPropertyAccessorGeneratorTests
{
    private const String BindingsStub = """
                                        namespace VoxelGame.GUI.Bindings
                                        {
                                            /// <summary>Test property value.</summary>
                                            public struct PropertyValue<T> {}

                                            /// <summary>Test property.</summary>
                                            public class Property<T> {}

                                            /// <summary>Test hosted property.</summary>
                                            public class Property<TValue, THost> : Property<TValue>
                                            {
                                                /// <summary>Gets the property value.</summary>
                                                public PropertyValue<TValue> Get(THost host) => default;

                                                /// <summary>Sets the property value.</summary>
                                                public void Set(THost host, PropertyValue<TValue> value) {}
                                            }

                                            /// <summary>Test visual property.</summary>
                                            public sealed class VisualProperty<TValue, TVisual> : Property<TValue, TVisual> {}
                                        }
                                        """;

    private const String Source = """
                                  namespace TestNamespace
                                  {
                                      using System;
                                      using VoxelGame.Annotations.Attributes;
                                      using VoxelGame.GUI.Bindings;

                                      /// <summary>Test sample.</summary>
                                      [GenerateHostedPropertyAccessors]
                                      public partial class Sample<T>
                                      {
                                          /// <summary>Test size property.</summary>
                                          protected static readonly Property<Int32, Sample<T>> SizeProperty = new();

                                          /// <summary>Test value property.</summary>
                                          public static readonly VisualProperty<T, Sample<T>> ValueProperty = new();

                                          /// <summary>Test label field.</summary>
                                          public static readonly Property<String, Sample<T>> Label = new();

                                          /// <summary>Test count field.</summary>
                                          public static readonly Int32 CountProperty = 0;

                                          private readonly Property<String, Sample<T>> instanceProperty = new();
                                      }
                                  }
                                  """;

    private const String NestedSource = """
                                        namespace TestNamespace
                                        {
                                            using System;
                                            using VoxelGame.Annotations.Attributes;
                                            using VoxelGame.GUI.Bindings;

                                            /// <summary>Test outer class.</summary>
                                            public partial class Outer
                                            {
                                                [GenerateHostedPropertyAccessors]
                                                internal partial class Inner
                                                {
                                                    /// <summary>Test size property.</summary>
                                                    public static readonly Property<Int32, Inner> SizeProperty = new();
                                                }
                                            }
                                        }
                                        """;

    private const String GlobalSource = """
                                        using System;
                                        using VoxelGame.Annotations.Attributes;
                                        using VoxelGame.GUI.Bindings;

                                        /// <summary>Test global sample.</summary>
                                        [GenerateHostedPropertyAccessors]
                                        public partial class GlobalSample
                                        {
                                            /// <summary>Test size property.</summary>
                                            public static readonly Property<Int32, GlobalSample> SizeProperty = new();
                                        }
                                        """;

    private const String SealedSource = """
                                        namespace TestNamespace
                                        {
                                            using System;
                                            using VoxelGame.Annotations.Attributes;
                                            using VoxelGame.GUI.Bindings;

                                            /// <summary>Test sealed sample.</summary>
                                            [GenerateHostedPropertyAccessors]
                                            public sealed partial class SealedSample
                                            {
                                                /// <summary>Test size property.</summary>
                                                private static readonly Property<Int32, SealedSample> sizeProperty = new();
                                            }
                                        }
                                        """;

    [Fact]
    public void HostedPropertyAccessorGenerator_ShouldGenerateAccessorForEachStaticPropertyFieldWithSuffix()
    {
        const String expected = """
                                // <auto-generated />
                                // by HostedPropertyAccessorGenerator

                                #nullable enable

                                namespace TestNamespace;

                                public partial class Sample<T>
                                {
                                    /// <inheritdoc cref="SizeProperty" />
                                    public global::VoxelGame.GUI.Bindings.PropertyValue<global::System.Int32> Size
                                    {
                                        get => SizeProperty.Get(this);
                                        set => SizeProperty.Set(this, value);
                                    }

                                    /// <inheritdoc cref="ValueProperty" />
                                    public global::VoxelGame.GUI.Bindings.PropertyValue<T> Value
                                    {
                                        get => ValueProperty.Get(this);
                                        set => ValueProperty.Set(this, value);
                                    }
                                }
                                """;

        String generated = TestTools.RunGenerator<HostedPropertyAccessorGenerator>([BindingsStub, Source], "_HostedPropertyAccessors.g.cs", typeof(GenerateHostedPropertyAccessorsAttribute));

        Assert.Equal(expected.ReplaceLineEndings(), generated.TrimEnd().ReplaceLineEndings());
    }

    [Fact]
    public void HostedPropertyAccessorGenerator_ShouldGenerateAccessorInsideContainingTypeWhenClassIsNested()
    {
        const String expected = """
                                // <auto-generated />
                                // by HostedPropertyAccessorGenerator

                                #nullable enable

                                namespace TestNamespace;

                                public partial class Outer
                                {
                                    internal partial class Inner
                                    {
                                        /// <inheritdoc cref="SizeProperty" />
                                        public global::VoxelGame.GUI.Bindings.PropertyValue<global::System.Int32> Size
                                        {
                                            get => SizeProperty.Get(this);
                                            set => SizeProperty.Set(this, value);
                                        }
                                    }
                                }
                                """;

        String generated = TestTools.RunGenerator<HostedPropertyAccessorGenerator>([BindingsStub, NestedSource], "_HostedPropertyAccessors.g.cs", typeof(GenerateHostedPropertyAccessorsAttribute));

        Assert.Equal(expected.ReplaceLineEndings(), generated.TrimEnd().ReplaceLineEndings());
    }

    [Fact]
    public void HostedPropertyAccessorGenerator_ShouldGenerateAccessorWithoutNamespaceWhenClassIsInGlobalNamespace()
    {
        const String expected = """
                                // <auto-generated />
                                // by HostedPropertyAccessorGenerator

                                #nullable enable

                                public partial class GlobalSample
                                {
                                    /// <inheritdoc cref="SizeProperty" />
                                    public global::VoxelGame.GUI.Bindings.PropertyValue<global::System.Int32> Size
                                    {
                                        get => SizeProperty.Get(this);
                                        set => SizeProperty.Set(this, value);
                                    }
                                }
                                """;

        String generated = TestTools.RunGenerator<HostedPropertyAccessorGenerator>([BindingsStub, GlobalSource], "_HostedPropertyAccessors.g.cs", typeof(GenerateHostedPropertyAccessorsAttribute));

        Assert.Equal(expected.ReplaceLineEndings(), generated.TrimEnd().ReplaceLineEndings());
    }

    [Fact]
    public void HostedPropertyAccessorGenerator_ShouldStartAccessorNameWithUppercaseLetterWhenFieldIsCamelCase()
    {
        const String expected = """
                                // <auto-generated />
                                // by HostedPropertyAccessorGenerator

                                #nullable enable

                                namespace TestNamespace;

                                public partial class SealedSample
                                {
                                    /// <inheritdoc cref="sizeProperty" />
                                    public global::VoxelGame.GUI.Bindings.PropertyValue<global::System.Int32> Size
                                    {
                                        get => sizeProperty.Get(this);
                                        set => sizeProperty.Set(this, value);
                                    }
                                }
                                """;

        String generated = TestTools.RunGenerator<HostedPropertyAccessorGenerator>([BindingsStub, SealedSource], "_HostedPropertyAccessors.g.cs", typeof(GenerateHostedPropertyAccessorsAttribute));

        Assert.Equal(expected.ReplaceLineEndings(), generated.TrimEnd().ReplaceLineEndings());
    }

    [Fact]
    public void HostedPropertyAccessorGenerator_ShouldProduceCodeWithoutErrorsOrWarnings()
    {
        IReadOnlyList<Diagnostic> problems = TestTools.RunGeneratorAndCompileWithWarnings<HostedPropertyAccessorGenerator>([BindingsStub, Source, NestedSource, GlobalSource, SealedSource], typeof(GenerateHostedPropertyAccessorsAttribute));

        Assert.Empty(problems);
    }

    [Fact]
    public void HostedPropertyAccessorGenerator_ShouldCacheOutputAfterUnrelatedEdit()
    {
        TestTools.AssertCachedAfterUnrelatedEdit<HostedPropertyAccessorGenerator>([Source, BindingsStub], typeof(GenerateHostedPropertyAccessorsAttribute));
    }
}
