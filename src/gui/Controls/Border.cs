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
using VoxelGame.GUI.Controls.Bases;
using VoxelGame.GUI.Controls.Templates;
using VoxelGame.GUI.Drawing;
using VoxelGame.GUI.Themes;
using VoxelGame.GUI.Utilities;
using VoxelGame.GUI.Visuals;

namespace VoxelGame.GUI.Controls;

/// <summary>
///     The property interface of <see cref="Border" />.
/// </summary>
[GeneratePropertyInterface(typeof(Border))]
public partial interface IBorder : IControl;

/// <summary>
///     A <see cref="Border" /> draws a border and background around its child control.
/// </summary>
/// <seealso cref="Visuals.Border" />
[GeneratePropertyAccessors]
public sealed partial class Border : BorderBase<Border>, IBorder
{
    /// <inheritdoc />
    protected override ControlTemplate<Border> CreateDefaultTemplate()
    {
        return ControlTemplate.Create<Border>(static control => new Visuals.Border
        {
            BorderWidth = Binding.Observe(control, static c => c.BorderWidth.Value),
            BorderRadius = Binding.Observe(control, static c => c.BorderRadius.Value),
            BorderStrokeStyle = Binding.Observe(control, static c => c.BorderStrokeStyle.Value),

            Child = new ChildPresenter()
        });
    }

    // todo: sometimes properties are above the code, sometimes below. make it consistent (below)

    #region PROPERTIES

    /// <summary>
    ///     The width of the border.
    /// </summary>
    private static readonly Property<Width, Border> borderWidthProperty = Property.Declare<Width, Border>(
        nameof(BorderWidth),
        Width.One);

    /// <summary>
    ///     The corner radius of the border.
    /// </summary>
    private static readonly Property<Radius, Border> borderRadiusProperty = Property.Declare<Radius, Border>(
        nameof(BorderRadius),
        Defaults.Radius);

    /// <summary>
    ///     The stroke style of the border lines.
    /// </summary>
    private static readonly Property<StrokeStyle, Border> borderStrokeStyleProperty = Property.Declare<StrokeStyle, Border>(
        nameof(BorderStrokeStyle),
        StrokeStyle.Solid);

    static Border()
    {
        PaddingProperty.Override<Border>(Defaults.Border.Padding);
    }

    #endregion PROPERTIES
}
