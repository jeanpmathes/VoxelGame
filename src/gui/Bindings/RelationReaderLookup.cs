// <copyright file="RelationReaderLookup.cs" company="VoxelGame">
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

using System.Collections.Generic;
using System.Runtime.InteropServices;
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     Maps each source property and <see cref="Relation" /> to the properties of a host type that depend on it.
///     Unlike a <see cref="Dependency" />, which tracks a specific source object, this lookup records the
///     <see cref="Relation" /> from the source host to the reading host so all instances of the type share it.
///     For example, <see cref="Relation.Parent" /> means the source host is the parent of the reading host, and
///     <see cref="Relation.Self" /> means both properties belong to the same host.
/// </summary>
internal sealed class RelationReaderLookup
{
    private readonly Dictionary<(PropertyID Source, Relation Relation), List<PropertyID>> readers = [];

    /// <summary>
    ///     Adds a source property that a reader reads, stored in reverse under the source property and relation.
    /// </summary>
    /// <param name="reader">The reader, which is a property of the owning type.</param>
    /// <param name="source">The source property, which the reader depends on.</param>
    /// <param name="relation">What the source host is to the reading host.</param>
    public void AddSource(PropertyID reader, PropertyID source, Relation relation)
    {
        ref List<PropertyID>? list = ref CollectionsMarshal.GetValueRefOrAddDefault(readers, (source, relation), out _);
        list ??= [];

        if (!list.Contains(reader))
            list.Add(reader);
    }

    /// <summary>
    ///     Gets the readers of a source property.
    /// </summary>
    /// <param name="source">The source property.</param>
    /// <param name="relation">What the source host is to the reading host.</param>
    /// <returns>The readers, which are properties of the owning type.</returns>
    public IReadOnlyList<PropertyID> GetReaders(PropertyID source, Relation relation)
    {
        return readers.TryGetValue((source, relation), out List<PropertyID>? list) ? list : [];
    }
}
