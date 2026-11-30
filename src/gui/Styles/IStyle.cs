// <copyright file="IStyle.cs" company="VoxelGame">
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
using System.Diagnostics.CodeAnalysis;
using VoxelGame.Core.Utilities.Resources;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls;
using VoxelGame.Toolkit.Collections;
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.GUI.Styles;

/// <summary>
///     A style that provides property values for controls of type <typeparamref name="T" />.
/// </summary>
/// <typeparam name="T">The type of the styled controls.</typeparam>
public interface IStyle<in T> : IResource where T : IControl
{
    /// <summary>
    ///     Adds the properties this style can provide values for to a list.
    /// </summary>
    /// <param name="element">The styled control.</param>
    /// <param name="properties">The list the properties are added to.</param>
    void CollectStyledProperties(T element, PooledList<PropertyID> properties);

    /// <summary>
    ///     Gets the value this style provides for a property of a control, if it provides one.
    ///     Reads of observable state are tracked like the reads of a default value.
    /// </summary>
    /// <typeparam name="TValue">The type of the property value.</typeparam>
    /// <param name="element">The styled control.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The provided value.</param>
    /// <returns><see langword="true" /> if this style provides a value for the property.</returns>
    Boolean TryGetValue<TValue>(T element, Property<TValue> property, [MaybeNullWhen(false)] out TValue value);
}
