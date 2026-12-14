// <copyright file="Length.cs" company="VoxelGame">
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
using VoxelGame.GUI.Controls.Bases;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.GUI.Utilities;

/// <summary>
///     A length of a layout section, such as a grid row or grid column.
///     It allows four kinds of lengths: auto-sized, absolute, percentage and relative.
/// </summary>
/// <seealso cref="GridBase{TControl}" />
public readonly record struct Length
{
    private readonly Kind kind;

    private Length(Kind kind, Single value)
    {
        this.kind = kind;

        Value = value;
    }

    /// <summary>
    ///     Whether this length is an auto-sized length.
    /// </summary>
    /// <seealso cref="Auto" />
    public Boolean IsAuto => kind == Kind.Auto;

    /// <summary>
    ///     Whether this length is an absolute length.
    /// </summary>
    /// <seealso cref="Absolute(Single)" />
    public Boolean IsAbsolute => kind == Kind.Absolute;

    /// <summary>
    ///     Whether this length is a percentage length.
    /// </summary>
    /// <seealso cref="Percentage(Single)" />
    public Boolean IsPercentage => kind == Kind.Percentage;

    /// <summary>
    ///     Whether this length is a relative length.
    /// </summary>
    /// <seealso cref="Relative(Single)" />
    public Boolean IsRelative => kind == Kind.Relative;

    /// <summary>
    ///     The value of the length. Its meaning depends on the kind of length.
    ///     As such, this can be the absolute size, the percentage or the relative weight.
    ///     For auto-sized lengths, this value is always 0.
    /// </summary>
    public Single Value { get; }

    /// <summary>
    ///     An auto-sized length. The size of the section will be determined by the content of the section.
    /// </summary>
    public static Length Auto { get; } = new(Kind.Auto, value: 0f);

    /// <summary>
    ///     Creates an absolute length. The size of the section will be exactly the given value.
    /// </summary>
    /// <param name="value">The absolute size of the section. This must not be negative.</param>
    /// <returns>A new <see cref="Length" /> instance.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="value" /> is negative or not finite.</exception>
    public static Length Absolute(Single value)
    {
        if (value < 0f || !Single.IsFinite(value))
            throw Exceptions.ArgumentOutOfRange(nameof(value), value);

        return new Length(Kind.Absolute, value);
    }

    /// <summary>
    ///     Creates a percentage length. The size of the section will be a percentage of the total available space.
    ///     If there is unlimited space, this is equivalent to using <see cref="Auto" />.
    /// </summary>
    /// <param name="percent">
    ///     The percentage of the available space to use for the section. This must not be negative. To set
    ///     50%, pass <c>50.0f</c>.
    /// </param>
    /// <returns>A new <see cref="Length" /> instance.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="percent" /> is negative or not finite.</exception>
    public static Length Percentage(Single percent)
    {
        if (percent < 0f || !Single.IsFinite(percent))
            throw Exceptions.ArgumentOutOfRange(nameof(percent), percent);

        return new Length(Kind.Percentage, percent);
    }

    /// <summary>
    ///     Creates a relative length. The size of the section will be a fraction of the remaining available space, relative to
    ///     other relative sections.
    ///     The remaining available space is the space available after all absolute, percentage and auto-sized sections have
    ///     been allocated their space.
    ///     This means other, non-relative sections are not compared to relative sections but reduce the available space for
    ///     relative sections.
    ///     If there is unlimited space, this is equivalent to using <see cref="Auto" />.
    /// </summary>
    /// <param name="weight">The weight of the section. This must be a positive value.</param>
    /// <returns>A new <see cref="Length" /> instance.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="weight" /> is not positive or not finite.</exception>
    public static Length Relative(Single weight)
    {
        if (weight <= 0f || !Single.IsFinite(weight))
            throw Exceptions.ArgumentOutOfRange(nameof(weight), weight);

        return new Length(Kind.Relative, weight);
    }

    /// <summary>
    ///     Gets the actual, fixed size of this length given the available space.
    ///     If the space is unlimited or the length is auto-sized or relative, this will return <see langword="null" />.
    /// </summary>
    /// <param name="availableSize">
    ///     A size, or <see langword="null" /> if this length is effectively auto-sized or otherwise
    ///     does not have a fixed size.
    /// </param>
    /// <returns></returns>
    public Single? GetFixedSize(Single availableSize)
    {
        return kind switch
        {
            Kind.Absolute => Value,
            Kind.Percentage when Single.IsFinite(availableSize) => Value * availableSize / 100f,
            _ => null
        };
    }

    private enum Kind
    {
        Auto,
        Absolute,
        Percentage,
        Relative
    }
}
