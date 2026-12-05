// <copyright file="HostPropertyComparer.cs" company="VoxelGame">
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
using System.Runtime.CompilerServices;
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     Compares pairs of a <see cref="PropertyHost">host</see> and a <see cref="PropertyID">property</see> by the
///     reference of the host, so that a host that overrides equality is still told apart from other hosts.
/// </summary>
internal sealed class HostPropertyComparer : IEqualityComparer<(PropertyHost Host, PropertyID Property)>
{
    private HostPropertyComparer() {}

    /// <summary>
    ///     The shared instance of the comparer.
    /// </summary>
    public static HostPropertyComparer Shared { get; } = new();

    /// <inheritdoc />
    public Boolean Equals((PropertyHost Host, PropertyID Property) first, (PropertyHost Host, PropertyID Property) second)
    {
        return ReferenceEquals(first.Host, second.Host) && first.Property == second.Property;
    }

    /// <inheritdoc />
    public Int32 GetHashCode((PropertyHost Host, PropertyID Property) entry)
    {
        return HashCode.Combine(RuntimeHelpers.GetHashCode(entry.Host), entry.Property);
    }
}
