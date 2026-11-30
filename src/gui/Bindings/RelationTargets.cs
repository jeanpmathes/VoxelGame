// <copyright file="RelationTargets.cs" company="VoxelGame">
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
using VoxelGame.Toolkit.Observable;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     The objects that one evaluation reached through the <see cref="Relation" /> values of its host. The host itself is
///     always reached, and so are the <see cref="PropertyHost.AddFixedRelationTargets">fixed relations</see>. Another
///     object is only reached if the evaluation read the property that holds its relation, such as
///     <see cref="Controls.Control.Parent" />.
/// </summary>
internal struct RelationTargets
{
    private readonly IObservable host;

    private IObservable? parent;
    private IObservable? templateOwner;
    private IObservable? visualization;

    /// <summary>
    ///     Creates the targets of an evaluation on a host.
    /// </summary>
    /// <param name="host">The host.</param>
    public RelationTargets(IObservable host)
    {
        this.host = host;
    }

    /// <summary>
    ///     Adds an object that the evaluation reached through a relation.
    /// </summary>
    /// <param name="relation">The relation.</param>
    /// <param name="target">The object.</param>
    public void Add(Relation relation, IObservable target)
    {
        switch (relation)
        {
            case Relation.Self:
                break;

            case Relation.Parent:
                parent = target;

                break;

            case Relation.TemplateOwner:
                templateOwner = target;

                break;

            case Relation.Visualization:
                visualization = target;

                break;

            default:
                throw Exceptions.UnsupportedEnumValue(relation);
        }
    }

    /// <summary>
    ///     Gets the relation through which the evaluation reached an object.
    /// </summary>
    /// <param name="source">The object.</param>
    /// <param name="relation">The relation.</param>
    /// <returns><see langword="true" /> if the evaluation reached the object through a relation.</returns>
    public readonly Boolean TryGetRelationOf(IObservable source, out Relation relation)
    {
        Relation? found = source switch
        {
            _ when ReferenceEquals(source, host) => Relation.Self,
            _ when ReferenceEquals(source, parent) => Relation.Parent,
            _ when ReferenceEquals(source, templateOwner) => Relation.TemplateOwner,
            _ when ReferenceEquals(source, visualization) => Relation.Visualization,
            _ => null
        };

        relation = found.GetValueOrDefault();

        return found.HasValue;
    }
}
