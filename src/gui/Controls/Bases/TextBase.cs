// <copyright file="TextBase.cs" company="VoxelGame">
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
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls.Internals;
using VoxelGame.GUI.Texts;
using VoxelGame.GUI.Themes;

namespace VoxelGame.GUI.Controls.Bases;

/// <summary>
///     Abstract base class for text block controls, which display read-only text content.
/// </summary>
/// <typeparam name="TControl">The type of the control that inherits from this base class.</typeparam>
[GenerateHostedPropertyAccessors]
public abstract partial class TextBase<TControl> : SingleChildControl<TControl>
    where TControl : TextBase<TControl>
{
    /// <summary>
    ///     Creates a new instance of the <see cref="TextBase{TControl}" /> class.
    /// </summary>
    protected TextBase() {}

    #region PROPERTIES

    /// <summary>
    ///     The family of the font used to display the text content.
    /// </summary>
    protected static readonly Property<String, TextBase<TControl>> FontFamilyProperty = Property.Declare<String, TextBase<TControl>>(
        nameof(FontFamily),
        "");

    /// <summary>
    ///     The size of the font used to display the text content.
    /// </summary>
    protected static readonly Property<Single, TextBase<TControl>> FontSizeProperty = Property.Declare<Single, TextBase<TControl>>(
        nameof(FontSize),
        Defaults.Text.Size);

    /// <summary>
    ///     The style of the font used to display the text content, such as normal, italic, or oblique.
    /// </summary>
    protected static readonly Property<Style, TextBase<TControl>> FontStyleProperty = Property.Declare<Style, TextBase<TControl>>(
        nameof(FontStyle),
        Texts.Style.Normal);

    /// <summary>
    ///     The weight of the font used to display the text content, such as normal, bold, or light.
    /// </summary>
    protected static readonly Property<Weight, TextBase<TControl>> FontWeightProperty = Property.Declare<Weight, TextBase<TControl>>(
        nameof(FontWeight),
        Weight.Normal);

    /// <summary>
    ///     The stretch of the font used to display the text content, such as normal, condensed, or expanded.
    /// </summary>
    protected static readonly Property<Stretch, TextBase<TControl>> FontStretchProperty = Property.Declare<Stretch, TextBase<TControl>>(
        nameof(FontStretch),
        Stretch.Normal);

    /// <summary>
    ///     How text wraps when it exceeds the layout width.
    /// </summary>
    protected static readonly Property<TextWrapping, TextBase<TControl>> TextWrappingProperty = Property.Declare<TextWrapping, TextBase<TControl>>(
        nameof(TextWrapping),
        Texts.TextWrapping.Wrap);

    /// <summary>
    ///     The horizontal alignment of text within the layout bounds.
    /// </summary>
    protected static readonly Property<TextAlignment, TextBase<TControl>> TextAlignmentProperty = Property.Declare<TextAlignment, TextBase<TControl>>(
        nameof(TextAlignment),
        Texts.TextAlignment.Leading);

    /// <summary>
    ///     How text is trimmed when it overflows the layout bounds.
    /// </summary>
    protected static readonly Property<TextTrimming, TextBase<TControl>> TextTrimmingProperty = Property.Declare<TextTrimming, TextBase<TControl>>(
        nameof(TextTrimming),
        Texts.TextTrimming.None);

    /// <summary>
    ///     The line height as a relative measurement of the natural line height.
    ///     Use <c>1.0</c> for a line height as decided by the used font.
    /// </summary>
    protected static readonly Property<Single, TextBase<TControl>> LineHeightProperty = Property.Declare<Single, TextBase<TControl>>(
        nameof(LineHeight),
        Defaults.Text.LineHeight);

    /// <summary>
    ///     The text content to be displayed by the control.
    /// </summary>
    protected static readonly Property<String, TextBase<TControl>> ContentProperty = Property.Declare<String, TextBase<TControl>>(
        nameof(Content),
        "");

    #endregion PROPERTIES
}
