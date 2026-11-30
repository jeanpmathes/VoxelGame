// <copyright file="Relation.cs" company="VoxelGame">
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
///     How an object that a property reads is connected to the host of the property.
///     A dependency on an object with a relation is a relation dependency. The object only has the relation if the
///     reading evaluation reached it through the relation, such as by reading <see cref="Controls.Control.Parent" />.
///     It is the same for all hosts of a type, so the <see cref="HostTypeMetadata" /> stores it once, and no host
///     subscribes to it.
///     A dependency on any other object is an <see cref="ObservedValue{T}">observed dependency</see>.
///     Relations are only needed for performance. Treating every dependency as observed gives the same values, but
///     then every host would subscribe to the objects it reads.
/// </summary>
internal enum Relation
{
    /// <summary>
    ///     The host itself.
    /// </summary>
    Self,

    /// <summary>
    ///     The parent of the host in its hierarchy.
    /// </summary>
    Parent,

    /// <summary>
    ///     The control whose template created the host.
    /// </summary>
    TemplateOwner,

    /// <summary>
    ///     The visual that visualizes the host.
    /// </summary>
    Visualization
}
