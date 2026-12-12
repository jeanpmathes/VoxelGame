// <copyright file="Button.cs" company="VoxelGame">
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
using Brush = VoxelGame.GUI.Drawing.Brushes.Brush;

namespace VoxelGame.GUI.Controls;

/// <summary>
///     The property interface of <see cref="Button{TContent}" />.
/// </summary>
[GeneratePropertyInterface(typeof(Button<>))]
public partial interface IButton : IDisplay;

/// <summary>
///     A <see cref="Display{TContent}" /> that can be clicked to perform an action.
/// </summary>
/// <typeparam name="TContent">The type of the content displayed on the button.</typeparam>
[GenerateHostedPropertyAccessors]
public sealed partial class Button<TContent> : ButtonBase<TContent, Button<TContent>>, IButton
    where TContent : class
{
    /// <summary>
    ///     Creates a new instance of the <see cref="Button{TContent}" /> class.
    /// </summary>
    public Button() {}

    /// <inheritdoc />
    protected override ControlTemplate<Button<TContent>> CreateDefaultTemplate()
    {
        return ControlTemplate.Create<Button<TContent>>(static control => new Visuals.Border
        {
            BorderBrush = Binding.Observe(control, static c => c.BorderBrush.Value),
            BorderWidth = Binding.Observe(control, static c => c.BorderWidth.Value),
            BorderRadius = Binding.Observe(control, static c => c.BorderRadius.Value),
            BorderStrokeStyle = Binding.Observe(control, static c => c.BorderStrokeStyle.Value),

            Child = new ChildPresenter()
        });
    }

    #region PROPERTIES

    /// <summary>
    ///     The brush used to draw the border.
    /// </summary>
    private static readonly Property<Brush, Button<TContent>> borderBrushProperty = Property.Declare<Brush, Button<TContent>>(
        nameof(BorderBrush),
        static self => self.Enablement.Value.IsDisabled
            ? Defaults.Button.Colors.DisabledBorder
            : self.IsKeyboardFocused
                ? Defaults.Button.Colors.FocusedBorder
                : Brush.Transparent);

    /// <summary>
    ///     The width of the border.
    /// </summary>
    private static readonly Property<Width, Button<TContent>> borderWidthProperty = Property.Declare<Width, Button<TContent>>(
        nameof(BorderWidth),
        new Width(2.0f));

    /// <summary>
    ///     The corner radius of the border.
    /// </summary>
    private static readonly Property<Radius, Button<TContent>> borderRadiusProperty = Property.Declare<Radius, Button<TContent>>(
        nameof(BorderRadius),
        Defaults.Radius);

    /// <summary>
    ///     The stroke style of the border lines.
    /// </summary>
    private static readonly Property<StrokeStyle, Button<TContent>> borderStrokeStyleProperty = Property.Declare<StrokeStyle, Button<TContent>>(
        nameof(BorderStrokeStyle),
        static self => self.IsKeyboardFocused ? StrokeStyle.Squared : StrokeStyle.Solid);

    static Button()
    {
        IsNavigableProperty.Override<Button<TContent>>(value: true);
        PaddingProperty.Override<Button<TContent>>(new Thickness(left: 16.0f, top: 5.0f, right: 16.0f, bottom: 5.0f));

        ForegroundProperty.Override<Button<TContent>>(static self =>
            self.Enablement.Value.IsDisabled
                ? Defaults.Button.Colors.DisabledForeground
                : self is {IsKeyboardFocused: true, IsPressed: false}
                    ? Defaults.Button.Colors.FocusedForeground
                    : Defaults.Button.Colors.Foreground);

        BackgroundProperty.Override<Button<TContent>>(static self =>
            self.Enablement.Value.IsDisabled
                ? Defaults.Button.Colors.DisabledBackground
                : self.IsPressed
                    ? Defaults.Button.Colors.PressedBackground
                    : self.IsKeyboardFocused
                        ? Defaults.Button.Colors.FocusedBackground
                        : self.IsHovered
                            ? Defaults.Button.Colors.HoveredBackground
                            : Defaults.Button.Colors.Background);
    }

    #endregion PROPERTIES
}
