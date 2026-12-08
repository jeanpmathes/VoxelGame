// <copyright file="Defaults.cs" company="VoxelGame">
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
using VoxelGame.Core.Visuals.Colors;
using VoxelGame.GUI.Controls;
using VoxelGame.GUI.Controls.Templates;
using VoxelGame.GUI.Drawing;
using VoxelGame.GUI.Drawing.Brushes;
using VoxelGame.GUI.Styles;
using VoxelGame.GUI.Utilities;
using Brush = VoxelGame.GUI.Drawing.Brushes.Brush;

namespace VoxelGame.GUI.Themes;

/// <summary>
///     Default values for control styling and design.
/// </summary>
public static class Defaults
{
    /// <summary>
    ///     The default space between adjacent children of a layout.
    /// </summary>
    public const Single Spacing = 8.0f;

    /// <summary>
    ///     The default background color, used for <see cref="BackgroundBrush" /> and derived theme colors.
    /// </summary>
    public static readonly ColorS BackgroundColor = ColorS.FromRGB32(red: 17, green: 17, blue: 17);

    /// <summary>
    ///     The default foreground color, used for <see cref="ForegroundBrush" /> and derived theme colors.
    /// </summary>
    public static readonly ColorS ForegroundColor = ColorS.FromRGB32(red: 245, green: 245, blue: 245);

    /// <summary>
    ///     The default background brush.
    /// </summary>
    public static readonly Brush BackgroundBrush = new SolidColorBrush(BackgroundColor);

    /// <summary>
    ///     The default semi-transparent background brush.
    /// </summary>
    public static readonly Brush TransparentBackgroundBrush = SolidColorBrush.FromRGBA32(red: 17, green: 17, blue: 17, alpha: 204);

    /// <summary>
    ///     The default darker / alternative background brush.
    /// </summary>
    public static readonly Brush BackgroundAlternativeBrush = SolidColorBrush.FromRGB32(red: 8, green: 8, blue: 8);

    /// <summary>
    ///     The default foreground brush.
    /// </summary>
    public static readonly Brush ForegroundBrush = new SolidColorBrush(ForegroundColor);

    /// <summary>
    ///     The default radius of borders and similar.
    /// </summary>
    public static readonly Radius Radius = Radius.Zero;

    /// <summary>
    ///     Creates a default style for a <see cref="Canvas" />.
    /// </summary>
    /// <param name="isTransparent">Whether the canvas should use the transparent background color.</param>
    /// <returns>The created canvas style.</returns>
    public static Style<Canvas> CreateCanvasStyle(Boolean isTransparent)
    {
        return Styling.Create<Canvas>($"{nameof(Defaults)}.{nameof(Canvas)}", s => s.Set(static c => c.Background, isTransparent ? TransparentBackgroundBrush : BackgroundBrush));
    }

    /// <summary>
    ///     The colors for styling controls.
    /// </summary>
    public static class Palette
    {
        /// <summary>
        ///     The white base color used by default for <see cref="Controls.Button{TContent}">buttons</see>.
        /// </summary>
        public static readonly ColorS White = ColorS.FromRGB32(red: 245, green: 245, blue: 245);

        /// <summary>
        ///     The red accent color, used for destructive actions.
        /// </summary>
        public static readonly ColorS Red = ColorS.FromRGB32(red: 200, green: 22, blue: 14);

        /// <summary>
        ///     The blue accent color.
        /// </summary>
        public static readonly ColorS Blue = ColorS.FromRGB32(red: 52, green: 110, blue: 190);

        /// <summary>
        ///     The green accent color.
        /// </summary>
        public static readonly ColorS Green = ColorS.FromRGB32(red: 40, green: 140, blue: 60);

        /// <summary>
        ///     The yellow accent color.
        /// </summary>
        public static readonly ColorS Yellow = ColorS.FromRGB32(red: 230, green: 180, blue: 30);
    }

    // todo: defaults that are used just once could be inlined

    /// <summary>
    ///     Default values for <see cref="Controls.Border" /> controls.
    /// </summary>
    public static class Border
    {
        /// <summary>
        ///     The default padding between a border and its child.
        /// </summary>
        public static readonly Thickness Padding = new(8.0f);
    }

    /// <summary>
    ///     Default values and styles for <see cref="Controls.Button{TContent}">buttons</see>.
    /// </summary>
    public static class Button
    {
        /// <summary>
        ///     The default border stroke style of a focused button.
        /// </summary>
        public const StrokeStyle FocusedStrokeStyle = StrokeStyle.Squared;

        /// <summary>
        ///     The default padding of a button.
        /// </summary>
        public static readonly Thickness Padding = new(left: 16.0f, top: 5.0f, right: 16.0f, bottom: 5.0f);

        /// <summary>
        ///     The default border width of a button.
        /// </summary>
        public static readonly Width BorderWidth = new(2.0f);

        /// <summary>
        ///     The default button state brushes, derived from <see cref="Palette.White" />.
        /// </summary>
        internal static readonly ButtonColors Colors = ButtonColors.Create(Palette.White);

        /// <summary>
        ///     A button style that colors button states with <see cref="Palette.Red" />, for destructive actions.
        /// </summary>
        public static readonly Style<IButton> Red = CreateStandardStyle(nameof(Red), Palette.Red);

        /// <summary>
        ///     A button style that colors button states with <see cref="Palette.Blue" />.
        /// </summary>
        public static readonly Style<IButton> Blue = CreateStandardStyle(nameof(Blue), Palette.Blue);

        /// <summary>
        ///     A button style that colors button states with <see cref="Palette.Green" />.
        /// </summary>
        public static readonly Style<IButton> Green = CreateStandardStyle(nameof(Green), Palette.Green);

        /// <summary>
        ///     A button style that colors button states with <see cref="Palette.Yellow" />.
        /// </summary>
        public static readonly Style<IButton> Yellow = CreateStandardStyle(nameof(Yellow), Palette.Yellow);

        /// <summary>
        ///     A button style with large text, a transparent background at rest, and a border only on keyboard focus, such as
        ///     for a main menu entry.
        /// </summary>
        public static readonly Style<Button<String>> Title = CreateTitleStyle();

        private static Style<Button<String>> CreateTitleStyle()
        {
            Thickness padding = new(left: 12.0f, top: 6.0f, right: 12.0f, bottom: 6.0f);

            Brush hoveredBackground = SolidColorBrush.FromRGBA32(red: 255, green: 255, blue: 255, alpha: 26);
            Brush pressedBackground = SolidColorBrush.FromRGBA32(red: 255, green: 255, blue: 255, alpha: 64);
            Brush hoveredForeground = SolidColorBrush.FromRGB32(red: 255, green: 255, blue: 255);
            Brush disabledForeground = new SolidColorBrush(ColorS.Mix(ForegroundColor, BackgroundColor, f: 0.75));

            ContentTemplate<String> template = ContentTemplate.Create<String>($"{nameof(Defaults)}.{nameof(Button)}.{nameof(Title)}",
                static content => new Controls.Text
                {
                    Content = content,
                    FontSize = 24.0f
                });

            return Styling.Create<Button<String>>($"{nameof(Defaults)}.{nameof(Button)}.{nameof(Title)}",
                s => s
                    .Set(static c => c.ContentTemplate, template)
                    .Set(static c => c.Padding, padding)
                    .Set(static c => c.Background, Brush.Transparent)
                    .Set(static c => c.Foreground, ForegroundBrush)
                    .Set(static c => c.BorderBrush, Brush.Transparent)
                    .Trigger(static c => c.IsHovered, static c => c.Background, hoveredBackground)
                    .Trigger(static c => c.IsPressed, static c => c.Background, pressedBackground)
                    .Trigger(static c => c.Enablement.Value.IsDisabled, static c => c.Background, Brush.Transparent)
                    .Trigger(static c => c.IsHovered || c.IsPressed, static c => c.Foreground, hoveredForeground)
                    .Trigger(static c => c.Enablement.Value.IsDisabled, static c => c.Foreground, disabledForeground)
                    .Trigger(static c => c.IsKeyboardFocused, static c => c.BorderBrush, ForegroundBrush)
                    .Trigger(static c => c.Enablement.Value.IsDisabled, static c => c.BorderBrush, Brush.Transparent));
        }

        private static Style<IButton> CreateStandardStyle(String name, ColorS color)
        {
            ButtonColors colors = ButtonColors.Create(color);

            return Styling.Create<IButton>($"{nameof(Defaults)}.{nameof(Button)}.{name}",
                s => s
                    .Set(static c => c.Background, colors.Background)
                    .Set(static c => c.Foreground, colors.Foreground)
                    .Set(static c => c.BorderBrush, Brush.Transparent)
                    .Trigger(static c => c.IsHovered, static c => c.Background, colors.HoveredBackground)
                    .Trigger(static c => c.IsKeyboardFocused, static c => c.Background, colors.FocusedBackground)
                    .Trigger(static c => c.IsPressed, static c => c.Background, colors.PressedBackground)
                    .Trigger(static c => c.Enablement.Value.IsDisabled, static c => c.Background, colors.DisabledBackground)
                    .Trigger(static c => c is {IsKeyboardFocused: true, IsPressed: false}, static c => c.Foreground, colors.FocusedForeground)
                    .Trigger(static c => c.Enablement.Value.IsDisabled, static c => c.Foreground, colors.DisabledForeground)
                    .Trigger(static c => c.IsKeyboardFocused, static c => c.BorderBrush, colors.FocusedBorder)
                    .Trigger(static c => c.Enablement.Value.IsDisabled, static c => c.BorderBrush, colors.DisabledBorder));
        }
    }

    /// <summary>
    ///     Default values for <see cref="Controls.Text" /> controls.
    /// </summary>
    public static class Text
    {
        /// <summary>
        ///     The default font size of a text.
        /// </summary>
        public const Single Size = 15.0f;

        /// <summary>
        ///     The default line height of a text.
        /// </summary>
        public const Single LineHeight = 1.2f;
    }
}
