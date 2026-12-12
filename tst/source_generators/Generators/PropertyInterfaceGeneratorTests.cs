// <copyright file="PropertyInterfaceGeneratorTests.cs" company="VoxelGame">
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

[TestSubject(typeof(PropertyInterfaceGenerator))]
public class PropertyInterfaceGeneratorTests
{
    private const String BindingsStub = """
                                        namespace VoxelGame.GUI.Bindings
                                        {
                                            /// <summary>Test property value.</summary>
                                            public struct PropertyValue<T> {}

                                            /// <summary>Test property.</summary>
                                            public class Property<T> {}

                                            /// <summary>Test hosted property.</summary>
                                            public class Property<TValue, THost> : Property<TValue> {}
                                        }
                                        """;

    /// <summary>
    ///     Only the interface generator runs, so the accessors are written by hand.
    /// </summary>
    private const String Source = """
                                  namespace TestNamespace
                                  {
                                      using System;
                                      using VoxelGame.Annotations.Attributes;
                                      using VoxelGame.GUI.Bindings;

                                      /// <summary>Test base interface.</summary>
                                      [GeneratePropertyInterface(typeof(BaseControl))]
                                      public partial interface IBaseControl;

                                      /// <summary>Test base control.</summary>
                                      [GenerateHostedPropertyAccessors]
                                      public class BaseControl : IBaseControl
                                      {
                                          /// <summary>Test size property.</summary>
                                          public static readonly Property<Int32, BaseControl> SizeProperty = new();

                                          /// <summary>Test size accessor.</summary>
                                          public PropertyValue<Int32> Size { get => default; set {} }

                                          /// <summary>Test active flag.</summary>
                                          public Boolean IsActive { get; private set; }
                                      }

                                      /// <summary>Test derived interface.</summary>
                                      [GeneratePropertyInterface(typeof(DerivedControl<>))]
                                      public partial interface IDerivedControl : IBaseControl
                                      {
                                          /// <summary>Test name.</summary>
                                          String Name { get; set; }
                                      }

                                      /// <summary>Test derived control.</summary>
                                      [GenerateHostedPropertyAccessors]
                                      public class DerivedControl<T> : BaseControl, IDerivedControl
                                      {
                                          /// <summary>Test label property.</summary>
                                          public static readonly Property<String, DerivedControl<T>> LabelProperty = new();

                                          /// <summary>Test value property.</summary>
                                          public static readonly Property<T, DerivedControl<T>> ValueProperty = new();

                                          /// <summary>Test label accessor.</summary>
                                          public PropertyValue<String> Label { get => default; set {} }

                                          /// <summary>Test value accessor.</summary>
                                          public PropertyValue<T> Value { get => default; set {} }

                                          /// <summary>Test active flag.</summary>
                                          public new Boolean IsActive { get; set; }

                                          /// <summary>Test name.</summary>
                                          public String Name { get; set; } = "";

                                          /// <summary>Test note.</summary>
                                          public String? Note { get; init; }

                                          /// <summary>Test item.</summary>
                                          public T? Item { get; set; }

                                          internal String Hidden { get; set; } = "";

                                          /// <summary>Test shared property.</summary>
                                          public static String Shared { get; set; } = "";
                                      }

                                      /// <summary>Test plain interface.</summary>
                                      [GeneratePropertyInterface(typeof(PlainControl))]
                                      public partial interface IPlainControl;

                                      /// <summary>Test plain control.</summary>
                                      public class PlainControl : IPlainControl
                                      {
                                          private Int32 backing;

                                          /// <summary>Test width property.</summary>
                                          public static readonly Property<Int32, PlainControl> WidthProperty = new();

                                          /// <summary>Test width accessor.</summary>
                                          public PropertyValue<Int32> Width { get => default; set {} }

                                          /// <summary>Test mutable ref property.</summary>
                                          public ref Int32 MutableRef => ref backing;

                                          /// <summary>Test readonly ref property.</summary>
                                          public ref readonly Int32 ReadOnlyRef => ref backing;
                                      }

                                      /// <summary>Test style.</summary>
                                      public sealed class Style<TControl>;

                                      /// <summary>Test text base.</summary>
                                      [GenerateHostedPropertyAccessors]
                                      public abstract class TextBase<TControl> : BaseControl where TControl : TextBase<TControl>
                                      {
                                          /// <summary>Test font size property.</summary>
                                          protected static readonly Property<Int32, TextBase<TControl>> FontSizeProperty = new();

                                          /// <summary>Test font size accessor.</summary>
                                          public PropertyValue<Int32> FontSize { get => default; set {} }

                                          /// <summary>Test style.</summary>
                                          public Style<TControl>? Style { get; set; }

                                          /// <summary>Test bold flag.</summary>
                                          public Boolean IsBold { get; set; }
                                      }

                                      /// <summary>Test text interface.</summary>
                                      [GeneratePropertyInterface(typeof(TextControl))]
                                      public partial interface ITextControl : IBaseControl;

                                      /// <summary>Test text control.</summary>
                                      public sealed class TextControl : TextBase<TextControl>, ITextControl;
                                  }
                                  """;

    private static String RunGenerator(String fileSuffix)
    {
        return TestTools.RunGenerator<PropertyInterfaceGenerator>([BindingsStub, Source], fileSuffix, typeof(GeneratePropertyInterfaceAttribute));
    }

    [Fact]
    public void PropertyInterfaceGenerator_ShouldAddAccessorsAndPropertiesOfClass()
    {
        const String expected = """
                                // <auto-generated />
                                // by PropertyInterfaceGenerator

                                #nullable enable

                                namespace TestNamespace;

                                public partial interface IBaseControl
                                {
                                    /// <inheritdoc cref="global::TestNamespace.BaseControl.SizeProperty" />
                                    global::VoxelGame.GUI.Bindings.PropertyValue<global::System.Int32> Size { get; set; }

                                    /// <inheritdoc cref="global::TestNamespace.BaseControl.IsActive" />
                                    global::System.Boolean IsActive { get; }
                                }
                                """;

        Assert.Equal(expected.ReplaceLineEndings(), RunGenerator("IBaseControl_PropertyInterface.g.cs").TrimEnd().ReplaceLineEndings());
    }

    [Fact]
    public void PropertyInterfaceGenerator_ShouldSkipMembersOfInterfacesAndMembersUsingTypeParameters()
    {
        const String expected = """
                                // <auto-generated />
                                // by PropertyInterfaceGenerator

                                #nullable enable

                                namespace TestNamespace;

                                public partial interface IDerivedControl
                                {
                                    /// <inheritdoc cref="global::TestNamespace.DerivedControl{T}.LabelProperty" />
                                    global::VoxelGame.GUI.Bindings.PropertyValue<global::System.String> Label { get; set; }

                                    /// <inheritdoc cref="global::TestNamespace.DerivedControl{T}.Note" />
                                    global::System.String? Note { get; init; }
                                }
                                """;

        Assert.Equal(expected.ReplaceLineEndings(), RunGenerator("IDerivedControl_PropertyInterface.g.cs").TrimEnd().ReplaceLineEndings());
    }

    [Fact]
    public void PropertyInterfaceGenerator_ShouldSkipAccessorsWhenClassDoesNotGenerateThemAndSkipRefProperties()
    {
        const String expected = """
                                // <auto-generated />
                                // by PropertyInterfaceGenerator

                                #nullable enable

                                namespace TestNamespace;

                                public partial interface IPlainControl
                                {
                                    /// <inheritdoc cref="global::TestNamespace.PlainControl.Width" />
                                    global::VoxelGame.GUI.Bindings.PropertyValue<global::System.Int32> Width { get; set; }
                                }
                                """;

        Assert.Equal(expected.ReplaceLineEndings(), RunGenerator("IPlainControl_PropertyInterface.g.cs").TrimEnd().ReplaceLineEndings());
    }

    [Fact]
    public void PropertyInterfaceGenerator_ShouldIncludeMembersFromBaseClassesWithoutOwnInterface()
    {
        const String expected = """
                                // <auto-generated />
                                // by PropertyInterfaceGenerator

                                #nullable enable

                                namespace TestNamespace;

                                public partial interface ITextControl
                                {
                                    /// <inheritdoc cref="global::TestNamespace.TextBase{TControl}.FontSizeProperty" />
                                    global::VoxelGame.GUI.Bindings.PropertyValue<global::System.Int32> FontSize { get; set; }

                                    /// <inheritdoc cref="global::TestNamespace.TextBase{TControl}.IsBold" />
                                    global::System.Boolean IsBold { get; set; }
                                }
                                """;

        Assert.Equal(expected.ReplaceLineEndings(), RunGenerator("ITextControl_PropertyInterface.g.cs").TrimEnd().ReplaceLineEndings());
    }

    [Fact]
    public void PropertyInterfaceGenerator_ShouldProduceCodeWithoutErrorsOrWarnings()
    {
        IReadOnlyList<Diagnostic> problems = TestTools.RunGeneratorAndCompileWithWarnings<PropertyInterfaceGenerator>([BindingsStub, Source], typeof(GeneratePropertyInterfaceAttribute));

        Assert.Empty(problems);
    }

    [Fact]
    public void PropertyInterfaceGenerator_ShouldCacheOutputAfterUnrelatedEdit()
    {
        TestTools.AssertCachedAfterUnrelatedEdit<PropertyInterfaceGenerator>([Source, BindingsStub], typeof(GeneratePropertyInterfaceAttribute));
    }
}
