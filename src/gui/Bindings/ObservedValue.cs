// <copyright file="ObservedValue.cs" company="VoxelGame">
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
///     The value of a property with observed dependencies, kept together with the subscriptions to these dependencies.
///     An observed dependency is a <see cref="Dependency" /> on an <see cref="IObservable" /> object that has no
///     <see cref="Relation" /> to the host. Each host subscribes to its observed dependencies while it is active.
///     A change of a dependency marks the value as outdated. The value can only be kept while subscribed, because
///     otherwise nothing would mark it as outdated, so stopping observation also discards the value.
/// </summary>
/// <typeparam name="T">The type of the value.</typeparam>
internal struct ObservedValue<T>
{
    private T value;

    private Boolean isObserving;
    private Boolean isOutdated;

    private DependencySubscriptions subscriptions;

    /// <summary>
    ///     Whether a value is kept and none of its observed dependencies changed since.
    /// </summary>
    public readonly Boolean IsCurrent => isObserving && !isOutdated;

    /// <summary>
    ///     Gets the value, if it is current.
    /// </summary>
    /// <param name="current">The value.</param>
    /// <returns><see langword="true" /> if the value is current.</returns>
    public readonly Boolean TryGetValue(out T current)
    {
        current = IsCurrent ? value : default!;

        return IsCurrent;
    }

    /// <summary>
    ///     Keeps a value and subscribes to its observed dependencies, unsubscribing from those it no longer has.
    /// </summary>
    /// <param name="newValue">The value.</param>
    /// <param name="observedDependencies">The observed dependencies of the value.</param>
    /// <param name="observer">The observer to subscribe.</param>
    public void Observe(T newValue, ReadOnlySpan<Dependency> observedDependencies, IObserver observer)
    {
        value = newValue;

        isObserving = true;
        isOutdated = false;

        subscriptions.Update(observedDependencies, observer);
    }

    /// <summary>
    ///     Unsubscribes from the observed dependencies and discards the value.
    /// </summary>
    /// <param name="observer">The subscribed observer.</param>
    public void StopObserving(IObserver observer)
    {
        if (!isObserving)
            return;

        isObserving = false;
        isOutdated = false;
        value = default!;

        subscriptions.Clear(observer);
    }

    /// <summary>
    ///     Marks the value as outdated, so that the next read computes it again.
    /// </summary>
    public void MarkOutdated()
    {
        if (isObserving)
            isOutdated = true;
    }
}
