// <copyright file="ButtonColors.cs" company="VoxelGame">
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
using VoxelGame.GUI.Drawing.Brushes;

namespace VoxelGame.GUI.Themes;

/// <summary>
///     The brushes of all button states, derived from a single color.
/// </summary>
/// <param name="Background">The background brush of a button at rest.</param>
/// <param name="Foreground">The foreground brush of a button at rest.</param>
/// <param name="HoveredBackground">The background brush of a button when hovered.</param>
/// <param name="PressedBackground">The background brush of a button when pressed.</param>
/// <param name="FocusedBackground">The background brush of a focused button.</param>
/// <param name="FocusedForeground">The foreground brush of a focused button.</param>
/// <param name="FocusedBorder">The border brush of a focused button.</param>
/// <param name="DisabledBackground">The background brush of a disabled button.</param>
/// <param name="DisabledForeground">The foreground brush of a disabled button.</param>
/// <param name="DisabledBorder">The border brush of a disabled button.</param>
internal sealed record ButtonColors(
    Brush Background,
    Brush Foreground,
    Brush HoveredBackground,
    Brush PressedBackground,
    Brush FocusedBackground,
    Brush FocusedForeground,
    Brush FocusedBorder,
    Brush DisabledBackground,
    Brush DisabledForeground,
    Brush DisabledBorder)
{
    private static readonly Brush disabledForeground = new SolidColorBrush(ColorS.Mix(Defaults.ForegroundColor, Defaults.BackgroundColor, f: 0.6));

    /// <summary>
    ///     Creates the brushes of all button states for a color.
    /// </summary>
    /// <param name="color">The color of the button at rest.</param>
    /// <returns>The derived brushes of all button states.</returns>
    public static ButtonColors Create(ColorS color)
    {
        Brush rest = new SolidColorBrush(color);
        Brush text = new SolidColorBrush(color.Luminance > 0.6f ? Defaults.BackgroundColor : Defaults.ForegroundColor);

        return new ButtonColors(
            rest,
            text,
            new SolidColorBrush(GetHovered(color)),
            new SolidColorBrush(ColorS.Mix(color, ColorS.Black, f: 0.25)),
            text,
            rest,
            rest,
            new SolidColorBrush(ColorS.Mix(color, Defaults.BackgroundColor, f: 0.85)),
            disabledForeground,
            new SolidColorBrush(ColorS.Mix(color, Defaults.BackgroundColor, f: 0.55)));
    }

    private static ColorS GetHovered(ColorS color)
    {
        ColorS brightened = Brighten(color, factor: 1.25f);

        // Very light colors can hardly get brighter, so they get darker instead to show the hover.
        return brightened.Luminance - color.Luminance > 0.05f ? brightened : ColorS.Mix(color, ColorS.Black, f: 0.12);
    }

    private static ColorS Brighten(ColorS color, Single factor)
    {
        return new ColorS(MathF.Min(color.R * factor, y: 1.0f), MathF.Min(color.G * factor, y: 1.0f), MathF.Min(color.B * factor, y: 1.0f), color.A);
    }
}
