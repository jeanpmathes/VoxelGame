// <copyright file="ObservableState.cs" company="VoxelGame">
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

namespace VoxelGame.Toolkit.Observable;

/// <summary>
///     Tracks the <see cref="IObserver">observers</see> subscribed to an <see cref="IObservable" /> object's properties
///     and notifies them of changes.
///     To avoid allocating state for objects without subscriptions, store it in a nullable field and use
///     <see cref="Subscribe(ref ObservableState?, PropertyID, IObserver)" /> and
///     <see cref="Unsubscribe(ref ObservableState?, PropertyID, IObserver)" />. They allocate the state on the first
///     subscription and clear the field after the last subscription is removed.
/// </summary>
public sealed class ObservableState
{
    private SubscriptionTable subscriptions;

    /// <summary>
    ///     Gets the number of subscriptions across all properties.
    /// </summary>
    public Int32 Count => subscriptions.Count;

    /// <summary>
    ///     Subscribes an observer, creating the state if the observable object has none yet.
    /// </summary>
    /// <param name="state">The state field of the observable object.</param>
    /// <param name="property">The property to observe.</param>
    /// <param name="observer">The observer to subscribe.</param>
    public static void Subscribe(ref ObservableState? state, PropertyID property, IObserver observer)
    {
        state ??= new ObservableState();
        state.Subscribe(property, observer);
    }

    /// <summary>
    ///     Unsubscribes an observer, clearing the state field once no subscriptions remain.
    /// </summary>
    /// <param name="state">The state field of the observable object.</param>
    /// <param name="property">The observed property.</param>
    /// <param name="observer">The observer to unsubscribe.</param>
    public static void Unsubscribe(ref ObservableState? state, PropertyID property, IObserver observer)
    {
        if (state == null)
            return;

        state.Unsubscribe(property, observer);

        if (state.Count == 0)
            state = null;
    }

    /// <inheritdoc cref="IObservable.Subscribe" />
    public void Subscribe(PropertyID property, IObserver observer)
    {
        subscriptions.Add(property, observer);
    }

    /// <inheritdoc cref="IObservable.Unsubscribe" />
    public void Unsubscribe(PropertyID property, IObserver observer)
    {
        subscriptions.Remove(property, observer);
    }

    /// <summary>
    ///     Notifies the observers of a property that its value has changed. Call this after storing the new value.
    ///     Updates scheduled by observers run when the outermost <see cref="ObservableTransaction">transaction</see>
    ///     ends, or before this method returns if no enclosing transaction is active.
    /// </summary>
    /// <param name="source">The observable object that owns the property.</param>
    /// <param name="property">The property whose value has changed.</param>
    /// <exception cref="InvalidOperationException">
    ///     Thrown if called during an evaluation in <see cref="Tracker" />.
    /// </exception>
    public void Notify(IObservable source, PropertyID property)
    {
        Tracker.ThrowIfEvaluating();

        PooledList<IObserver>? observers = subscriptions.CopyObservers(property);

        if (observers == null)
            return;

        using ObservableTransaction.Scope transaction = ObservableTransaction.Begin();

        using (observers)
        {
            foreach (IObserver observer in observers)
                observer.OnChanged(source, property);
        }
    }
}
