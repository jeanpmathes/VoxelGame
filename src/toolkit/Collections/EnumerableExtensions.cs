// <copyright file="EnumerableExtensions.cs" company="VoxelGame">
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
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace VoxelGame.Toolkit.Collections;

/// <summary>
///     Extension methods for <see cref="IEnumerable{T}" />.
/// </summary>
public static class EnumerableExtensions
{
    /// <summary>
    ///     Tries to find the first duplicate element in a sequence using <see cref="EqualityComparer{T}.Default" />.
    /// </summary>
    /// <param name="items">The sequence to search.</param>
    /// <param name="duplicate">The first duplicate element, or the default value of <typeparamref name="T" /> if none exists.</param>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <returns><see langword="true" /> if the sequence contains a duplicate element; otherwise, <see langword="false" />.</returns>
    public static Boolean TryFindDuplicate<T>(this IEnumerable<T> items, [NotNullWhen(returnValue: true)] out T? duplicate) where T : notnull
    {
        HashSet<T> seen = [];

        foreach (T item in items)
        {
            if (seen.Add(item)) continue;

            duplicate = item;

            return true;
        }

        duplicate = default;

        return false;
    }
}
