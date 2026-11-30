// <copyright file="ProviderExtensions.cs" company="VoxelGame">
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

using Microsoft.CodeAnalysis;

namespace VoxelGame.SourceGenerators.Utilities;

/// <summary>
///     Extension methods for the value providers of incremental generators.
/// </summary>
public static class ProviderExtensions
{
    /// <summary>
    ///     Filters out the values that are <see langword="null" />.
    /// </summary>
    /// <param name="provider">The provider of nullable values.</param>
    /// <typeparam name="T">The type of the values.</typeparam>
    /// <returns>A provider of the values that are not <see langword="null" />.</returns>
    public static IncrementalValuesProvider<T> WhereNotNull<T>(this IncrementalValuesProvider<T?> provider) where T : struct
    {
        return provider
            .Where(static value => value.HasValue)
            .Select(static (value, _) => value.GetValueOrDefault());
    }
}
