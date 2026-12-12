// <copyright file="Border.cs" company="VoxelGame">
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

using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Drawing;
using VoxelGame.GUI.Themes;
using VoxelGame.GUI.Utilities;
using Brush = VoxelGame.GUI.Drawing.Brushes.Brush;

namespace VoxelGame.GUI.Visuals;

/// <summary>
///     Draws a border and background around its child visual.
/// </summary>
/// <seealso cref="Controls.Border" />
[GenerateHostedPropertyAccessors]
public partial class Border : Visual
{
    /// <summary>
    ///     Gets or sets the single child visual.
    /// </summary>
    public Visual? Child
    {
        get => Children.Count > 0 ? Children[0] : null;
        init => SetChild(value);
    }

    /// <inheritdoc />
    public override Size OnMeasure(Size availableSize)
    {
        Thickness borderThickness = BorderWidth.Value.ToThickness();

        availableSize -= borderThickness;

        Size desiredSize = base.OnMeasure(availableSize);

        desiredSize += borderThickness;

        return desiredSize;
    }

    /// <inheritdoc />
    public override void OnArrange(Rectangle finalRectangle)
    {
        finalRectangle -= BorderWidth.Value.ToThickness();
        finalRectangle -= Padding.Value;

        if (finalRectangle.IsEmpty)
            return;

        foreach (Visual child in Children)
            child.Arrange(finalRectangle);
    }

    /// <inheritdoc />
    protected override void OnRender()
    {
        Renderer.DrawFilledRectangle(LocalBounds, BorderRadius.Value, Background.Value);
        Renderer.DrawLinedRectangle(LocalBounds, BorderWidth.Value, BorderRadius.Value, BorderStrokeStyle.Value, BorderBrush.Value);
    }

    #region PROPERTIES

    /// <summary>
    ///     The brush used to draw the border.
    ///     Falls back to the template owner's foreground brush if available, otherwise theme default.
    ///     Invalidates rendering when changed.
    /// </summary>
    protected static readonly VisualProperty<Brush, Border> BorderBrushProperty = VisualProperty.Declare<Brush, Border>(
        nameof(BorderBrush),
        static self => self.TemplateOwner != null ? self.TemplateOwner.Foreground.Value : Defaults.ForegroundBrush,
        Invalidation.Render);

    /// <summary>
    ///     The thickness of the border.
    ///     Invalidates measurement when changed.
    /// </summary>
    protected static readonly VisualProperty<Width, Border> BorderWidthProperty = VisualProperty.Declare<Width, Border>(
        nameof(BorderWidth),
        Width.One,
        Invalidation.Measure);

    /// <summary>
    ///     The corner radius of the border.
    ///     Invalidates rendering when changed.
    /// </summary>
    protected static readonly VisualProperty<Radius, Border> BorderRadiusProperty = VisualProperty.Declare<Radius, Border>(
        nameof(BorderRadius),
        Radius.Zero,
        Invalidation.Render);

    /// <summary>
    ///     The stroke style of the border lines.
    ///     Invalidates rendering when changed.
    /// </summary>
    protected static readonly VisualProperty<StrokeStyle, Border> BorderStrokeStyleProperty = VisualProperty.Declare<StrokeStyle, Border>(
        nameof(BorderStrokeStyle),
        StrokeStyle.Solid,
        Invalidation.Render);

    #endregion PROPERTIES
}
