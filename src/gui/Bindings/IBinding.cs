// <copyright file="IBinding.cs" company="VoxelGame">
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

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     The read-only interface of a <see cref="Binding{T}" />. Unlike <see cref="Binding{T}" />, it is covariant in
///     <typeparamref name="T" />. For example, a parameter of type <c>IBinding&lt;Control&gt;</c> accepts a
///     <c>Binding&lt;Button&gt;</c>.
/// </summary>
/// <typeparam name="T">The type of the value.</typeparam>
public interface IBinding<out T>
{
    /// <summary>
    ///     Gets the current value.
    /// </summary>
    /// <returns>The current value.</returns>
    T GetValue();
}
