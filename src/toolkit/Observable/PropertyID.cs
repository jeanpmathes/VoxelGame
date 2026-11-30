// <copyright file="PropertyID.cs" company="VoxelGame">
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

namespace VoxelGame.Toolkit.Observable;

/// <summary>
///     Identifies an observable property. Assigned by <see cref="PropertyRegistry" />.
/// </summary>
/// <param name="Owner">The one-based identifier of the type that registered the property, unique across all types.</param>
/// <param name="Index">The zero-based index of the property among the properties registered by its owner.</param>
public readonly record struct PropertyID(UInt32 Owner, UInt32 Index) : IComparable<PropertyID>
{
    /// <inheritdoc />
    public Int32 CompareTo(PropertyID other)
    {
        Int32 comparison = Owner.CompareTo(other.Owner);

        return comparison != 0 ? comparison : Index.CompareTo(other.Index);
    }

    /// <summary>
    ///     Describes the property by its owner type and name.
    /// </summary>
    /// <returns>The readable description.</returns>
    public override String ToString()
    {
        return PropertyRegistry.ToString(this);
    }
}
