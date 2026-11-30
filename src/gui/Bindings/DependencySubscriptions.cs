// <copyright file="DependencySubscriptions.cs" company="VoxelGame">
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

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     The subscriptions of an observer to the dependencies of an observable expression.
/// </summary>
internal struct DependencySubscriptions
{
    private Dependency[]? dependencies;

    /// <summary>
    ///     Updates the subscriptions of the observer. It subscribes to the new dependencies and unsubscribes from any
    ///     dependencies that are no longer present.
    /// </summary>
    /// <param name="newDependencies">The new dependencies of the observed expression.</param>
    /// <param name="observer">The observer.</param>
    public void Update(ReadOnlySpan<Dependency> newDependencies, IObserver observer)
    {
        Dependency[] current = dependencies ?? [];

        if (current.AsSpan().SequenceEqual(newDependencies))
            return;

        foreach (Dependency dependency in current)
        {
            if (newDependencies.IndexOf(dependency) < 0)
                dependency.Source.Unsubscribe(dependency.Property, observer);
        }

        foreach (Dependency dependency in newDependencies)
        {
            if (Array.IndexOf(current, dependency) < 0)
                dependency.Source.Subscribe(dependency.Property, observer);
        }

        dependencies = newDependencies.IsEmpty ? null : [.. newDependencies];
    }

    /// <summary>
    ///     Unsubscribes the observer from all dependencies.
    /// </summary>
    /// <param name="observer">The observer.</param>
    public void Clear(IObserver observer)
    {
        if (dependencies == null)
            return;

        foreach (Dependency dependency in dependencies)
            dependency.Source.Unsubscribe(dependency.Property, observer);

        dependencies = null;
    }
}
