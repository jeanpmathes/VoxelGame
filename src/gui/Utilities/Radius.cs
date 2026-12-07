// <copyright file="Radius.cs" company="VoxelGame">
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

namespace VoxelGame.GUI.Utilities;

/// <summary>
///     A radius used to draw rounded corners for rectangles.
/// </summary>
public readonly record struct Radius(Single X, Single Y)
{
    /// <summary>
    ///     Create a new radius with uniform X and Y values.
    /// </summary>
    /// <param name="uniform">The uniform value to use for both X and Y.</param>
    public Radius(Single uniform) : this(uniform, uniform) {}

    /// <summary>
    ///     Get a uniformly zero radius, which corresponds to non-rounded corners.
    /// </summary>
    public static Radius Zero { get; } = new(0);

    /// <summary>
    ///     Gets an infinite radius that rounds the shorter sides of a rectangle into half circles when fitted with
    ///     <see cref="FitInto" />.
    /// </summary>
    public static Radius Pill { get; } = new(Single.PositiveInfinity);

    /// <summary>
    ///     Scales this radius down uniformly so that the corners fit inside a rectangle of the given size without
    ///     overlapping.
    ///     Turns <see cref="Pill" /> into half of the shorter side.
    ///     Returns this radius unchanged when it already fits.
    /// </summary>
    /// <param name="size">The size of the rectangle.</param>
    /// <returns>A radius that fits inside <paramref name="size" />.</returns>
    public Radius FitInto(Size size)
    {
        if (Single.IsPositiveInfinity(X) && Single.IsPositiveInfinity(Y))
            return new Radius(Math.Min(size.Width, size.Height) / 2.0f);

        Single x = Single.IsPositiveInfinity(X) ? size.Width / 2.0f : X;
        Single y = Single.IsPositiveInfinity(Y) ? size.Height / 2.0f : Y;

        Single scale = 1.0f;

        if (x * 2.0f > size.Width) scale = Math.Min(scale, size.Width / (x * 2.0f));
        if (y * 2.0f > size.Height) scale = Math.Min(scale, size.Height / (y * 2.0f));

        return new Radius(x * scale, y * scale);
    }

    /// <summary>
    ///     Convert the radius to a <see cref="Size" />.
    /// </summary>
    /// <returns>>A <see cref="Size" /> with the same X and Y values as the radius.</returns>
    public Size ToSize()
    {
        return new Size(X, Y);
    }

    /// <inheritdoc />
    public override String ToString()
    {
        return this == Zero
            ? "Radius.Zero"
            : $"Radius(X: {X}, Y: {Y})";
    }
}
