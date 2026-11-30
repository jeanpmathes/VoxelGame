// <copyright file="SpanExtensions.cs" company="VoxelGame">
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

namespace VoxelGame.Toolkit.Collections;

/// <summary>
///     Extension methods for <see cref="ReadOnlySpan{T}" />.
/// </summary>
public static class SpanExtensions
{
    /// <summary>
    ///     Finds the index of the first element in a sorted span that is greater than or equal to the value represented
    ///     by <paramref name="comparable" />.
    /// </summary>
    /// <param name="span">The sorted span to search.</param>
    /// <param name="comparable">The comparable value to search for.</param>
    /// <typeparam name="T">The type of elements in the span.</typeparam>
    /// <typeparam name="TComparable">The type used to compare against elements of the span.</typeparam>
    /// <returns>The index of the first element greater than or equal to the value, or the span length if none exists.</returns>
    public static Int32 LowerBound<T, TComparable>(this ReadOnlySpan<T> span, TComparable comparable)
        where TComparable : IComparable<T>
    {
        Int32 low = 0;
        Int32 high = span.Length;

        while (low < high)
        {
            Int32 middle = low + (high - low) / 2;

            if (comparable.CompareTo(span[middle]) > 0)
                low = middle + 1;
            else
                high = middle;
        }

        return low;
    }

    /// <summary>
    ///     Finds the index of the first element in a sorted span that is strictly greater than the value represented
    ///     by <paramref name="comparable" />.
    /// </summary>
    /// <param name="span">The sorted span to search.</param>
    /// <param name="comparable">The comparable value to search for.</param>
    /// <typeparam name="T">The type of elements in the span.</typeparam>
    /// <typeparam name="TComparable">The type used to compare against elements of the span.</typeparam>
    /// <returns>The index of the first element greater than the value, or the span length if none exists.</returns>
    public static Int32 UpperBound<T, TComparable>(this ReadOnlySpan<T> span, TComparable comparable)
        where TComparable : IComparable<T>
    {
        Int32 low = 0;
        Int32 high = span.Length;

        while (low < high)
        {
            Int32 middle = low + (high - low) / 2;

            if (comparable.CompareTo(span[middle]) >= 0)
                low = middle + 1;
            else
                high = middle;
        }

        return low;
    }
}
