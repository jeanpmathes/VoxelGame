// <copyright file="Text.cs" company="VoxelGame">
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
using VoxelGame.GUI.Drawing.Brushes;
using VoxelGame.GUI.Texts;
using VoxelGame.GUI.Themes;
using VoxelGame.GUI.Utilities;

namespace VoxelGame.GUI.Visuals;

/// <summary>
///     Displays text.
/// </summary>
/// <seealso cref="Controls.Text" />
[GenerateHostedPropertyAccessors]
public partial class Text : Visual
{
    private IFormattedText? formattedText;

    #region TEXT

    /// <inheritdoc />
    public override void OnAttach()
    {
        if (formattedText == null)
        {
            CreateFormattedText();

            return;
        }

        formattedText.SetContent(Content.Value);
        formattedText.SetFormat(GetFormat());

        InvalidateMeasure();
    }

    /// <inheritdoc />
    public override void OnDetach(Boolean isReparenting)
    {
        if (isReparenting) return;

        formattedText?.Dispose();
        formattedText = null;
    }

    private void OnContentChanged()
    {
        formattedText?.SetContent(Content.Value);

        InvalidateMeasure();
    }

    private void OnFormatChanged()
    {
        formattedText?.SetFormat(GetFormat());

        InvalidateMeasure();
    }

    private TextFormat GetFormat()
    {
        return new TextFormat(
            new Font
            {
                Family = FontFamily.Value,
                Size = FontSize.Value,
                Style = FontStyle.Value,
                Weight = FontWeight.Value,
                Stretch = FontStretch.Value
            },
            Wrapping.Value,
            Alignment.Value,
            Trimming.Value,
            LineHeight.Value
        );
    }

    private void CreateFormattedText()
    {
        formattedText = Renderer.CreateFormattedText(Content.Value, GetFormat());

        InvalidateMeasure();
    }

    /// <inheritdoc />
    protected override void OnRender()
    {
        base.OnRender();

        formattedText?.Draw(finalTextRectangle, TextBrush.Value);
    }

    #endregion TEXT

    #region LAYOUT

    private Rectangle finalTextRectangle;

    /// <inheritdoc />
    public override Size OnMeasure(Size availableSize)
    {
        if (formattedText == null)
            return Size.Empty;

        availableSize -= Padding.Value;

        Size textSize = formattedText.Measure(Size.MaxComponents(Size.Empty, availableSize));

        return textSize + Padding.Value;
    }

    /// <inheritdoc />
    public override void OnArrange(Rectangle finalRectangle)
    {
        finalTextRectangle = finalRectangle - Padding.Value;
    }

    #endregion LAYOUT

    #region PROPERTIES

    /// <summary>
    ///     The font family.
    ///     Updates the formatted text and invalidates measurement when changed.
    /// </summary>
    protected static readonly VisualProperty<String, Text> FontFamilyProperty = VisualProperty.Declare<String, Text>(
        nameof(FontFamily),
        "",
        onChanged: static (self, _, _) => self.OnFormatChanged());

    /// <summary>
    ///     The font size.
    ///     Updates the formatted text and invalidates measurement when changed.
    /// </summary>
    protected static readonly VisualProperty<Single, Text> FontSizeProperty = VisualProperty.Declare<Single, Text>(
        nameof(FontSize),
        Defaults.Text.Size,
        onChanged: static (self, _, _) => self.OnFormatChanged());

    /// <summary>
    ///     The font style, such as normal or italic.
    ///     Updates the formatted text and invalidates measurement when changed.
    /// </summary>
    protected static readonly VisualProperty<Style, Text> FontStyleProperty = VisualProperty.Declare<Style, Text>(
        nameof(FontStyle),
        Style.Normal,
        onChanged: static (self, _, _) => self.OnFormatChanged());

    /// <summary>
    ///     The font weight, such as normal or bold.
    ///     Updates the formatted text and invalidates measurement when changed.
    /// </summary>
    protected static readonly VisualProperty<Weight, Text> FontWeightProperty = VisualProperty.Declare<Weight, Text>(
        nameof(FontWeight),
        Weight.Normal,
        onChanged: static (self, _, _) => self.OnFormatChanged());

    /// <summary>
    ///     The font stretch, such as condensed or expanded.
    ///     Updates the formatted text and invalidates measurement when changed.
    /// </summary>
    protected static readonly VisualProperty<Stretch, Text> FontStretchProperty = VisualProperty.Declare<Stretch, Text>(
        nameof(FontStretch),
        Stretch.Normal,
        onChanged: static (self, _, _) => self.OnFormatChanged());

    /// <summary>
    ///     The text wrapping behavior.
    ///     Updates the formatted text and invalidates measurement when changed.
    /// </summary>
    protected static readonly VisualProperty<TextWrapping, Text> WrappingProperty = VisualProperty.Declare<TextWrapping, Text>(
        nameof(Wrapping),
        TextWrapping.Wrap,
        onChanged: static (self, _, _) => self.OnFormatChanged());

    /// <summary>
    ///     The text alignment, such as leading, center, or trailing.
    ///     Updates the formatted text and invalidates measurement when changed.
    /// </summary>
    protected static readonly VisualProperty<TextAlignment, Text> AlignmentProperty = VisualProperty.Declare<TextAlignment, Text>(
        nameof(Alignment),
        TextAlignment.Leading,
        onChanged: static (self, _, _) => self.OnFormatChanged());

    /// <summary>
    ///     The text trimming behavior, such as none, character ellipsis, or word ellipsis.
    ///     Updates the formatted text and invalidates measurement when changed.
    /// </summary>
    protected static readonly VisualProperty<TextTrimming, Text> TrimmingProperty = VisualProperty.Declare<TextTrimming, Text>(
        nameof(Trimming),
        TextTrimming.None,
        onChanged: static (self, _, _) => self.OnFormatChanged());

    /// <summary>
    ///     The line height multiplier for multi-line text.
    ///     Updates the formatted text and invalidates measurement when changed.
    /// </summary>
    protected static readonly VisualProperty<Single, Text> LineHeightProperty = VisualProperty.Declare<Single, Text>(
        nameof(LineHeight),
        Defaults.Text.LineHeight,
        onChanged: static (self, _, _) => self.OnFormatChanged());

    /// <summary>
    ///     The text content to display.
    ///     Updates the formatted text and invalidates measurement when changed.
    /// </summary>
    protected static readonly VisualProperty<String, Text> ContentProperty = VisualProperty.Declare<String, Text>(
        nameof(Content),
        "",
        onChanged: static (self, _, _) => self.OnContentChanged());

    /// <summary>
    ///     The brush used to render the text.
    ///     Falls back to the template owner's foreground brush if available, otherwise theme default.
    ///     Invalidates rendering when changed.
    /// </summary>
    protected static readonly VisualProperty<Brush, Text> TextBrushProperty = VisualProperty.Declare<Brush, Text>(
        nameof(TextBrush),
        static self => self.TemplateOwner != null ? self.TemplateOwner.Foreground.Value : Defaults.ForegroundBrush,
        Invalidation.Render);

    #endregion PROPERTIES
}
