// <copyright file="InstanceDataTable.cs" company="VoxelGame">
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
using VoxelGame.Toolkit.Collections;
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     The <see cref="PropertyInstanceData" /> of the properties of one host. Finding the data of a property takes
///     O(log n) for n properties with data.
/// </summary>
internal struct InstanceDataTable
{
    private GrowableBuffer<PropertyInstanceData> entries;

    /// <summary>
    ///     The data of all properties that have data.
    /// </summary>
    public readonly ReadOnlySpan<PropertyInstanceData> All => entries.AsSpan();

    /// <summary>
    ///     Finds the data of a property.
    /// </summary>
    /// <param name="id">The identifier of the property.</param>
    /// <returns>The data, or <see langword="null" /> if the property has none.</returns>
    public readonly PropertyInstanceData? Find(PropertyID id)
    {
        Int32 index = Search(id);

        return index >= 0 ? entries.AsSpan()[index] : null;
    }

    /// <summary>
    ///     Gets the data of a property, creating it if the property has none.
    /// </summary>
    /// <param name="host">The host of the property.</param>
    /// <param name="property">The property.</param>
    /// <typeparam name="T">The type of the property value.</typeparam>
    /// <returns>The data.</returns>
    public PropertyInstanceData<T> GetOrAdd<T>(PropertyHost host, Property<T> property)
    {
        Int32 index = Search(property.ID);

        if (index >= 0)
            return (PropertyInstanceData<T>) entries.AsSpan()[index];

        PropertyInstanceData<T> data = new(host, property);
        entries.Insert(~index, data);

        return data;
    }

    private readonly Int32 Search(PropertyID id)
    {
        return All.BinarySearch(new Key(id));
    }

    private readonly struct Key(PropertyID id) : IComparable<PropertyInstanceData>
    {
        public Int32 CompareTo(PropertyInstanceData? other)
        {
            return id.CompareTo(other!.ID);
        }
    }
}
