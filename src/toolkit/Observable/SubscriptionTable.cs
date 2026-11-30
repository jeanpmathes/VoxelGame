// <copyright file="SubscriptionTable.cs" company="VoxelGame">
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
///     Stores observer subscriptions for the properties of one observable object. Looking up the observers of a
///     property takes O(log n) for n subscriptions while preserving subscription order per property.
/// </summary>
internal struct SubscriptionTable
{
    private GrowableBuffer<Entry> entries;

    /// <summary>
    ///     Gets the number of subscriptions across all properties.
    /// </summary>
    public readonly Int32 Count => entries.Count;

    /// <summary>
    ///     Adds a subscription of an observer to a property, after existing subscriptions to that property.
    ///     Subscribing an already-subscribed observer adds another subscription.
    /// </summary>
    /// <param name="property">The observed property.</param>
    /// <param name="observer">The observer.</param>
    public void Add(PropertyID property, IObserver observer)
    {
        entries.Insert(FindEnd(property), new Entry(property, observer));
    }

    /// <summary>
    ///     Removes the most recent subscription of the observer to the property, if one exists.
    ///     Releases the backing array when the last subscription is removed.
    /// </summary>
    /// <param name="property">The observed property.</param>
    /// <param name="observer">The observer.</param>
    public void Remove(PropertyID property, IObserver observer)
    {
        Int32 start = FindStart(property);
        Int32 end = FindEnd(property);

        ReadOnlySpan<Entry> all = entries.AsSpan();

        for (Int32 index = end - 1; index >= start; index--)
        {
            if (!ReferenceEquals(all[index].Observer, observer))
                continue;

            entries.RemoveAt(index);

            if (entries.Count == 0)
                entries.Release();

            return;
        }
    }

    /// <summary>
    ///     Copies the observers of a property in subscription order so later subscription changes do not affect
    ///     iteration.
    /// </summary>
    /// <param name="property">The property.</param>
    /// <returns>A pooled list of observers that the caller must dispose, or <see langword="null" /> if there are none.</returns>
    public readonly PooledList<IObserver>? CopyObservers(PropertyID property)
    {
        Int32 start = FindStart(property);
        Int32 end = FindEnd(property);

        if (start == end)
            return null;

        ReadOnlySpan<Entry> all = entries.AsSpan();
        PooledList<IObserver> observers = PooledList<IObserver>.Rent(end - start);

        for (Int32 index = start; index < end; index++)
            observers.Add(all[index].Observer);

        return observers;
    }

    /// <summary>
    ///     Finds the index of the first entry for a property, or the insertion index if none exists.
    /// </summary>
    private readonly Int32 FindStart(PropertyID property)
    {
        ReadOnlySpan<Entry> all = entries.AsSpan();

        return all.LowerBound(new Key(property));
    }

    /// <summary>
    ///     Finds the index immediately after the last entry for a property.
    /// </summary>
    private readonly Int32 FindEnd(PropertyID property)
    {
        ReadOnlySpan<Entry> all = entries.AsSpan();

        return all.UpperBound(new Key(property));
    }

    private readonly record struct Entry(PropertyID Property, IObserver Observer);

    private readonly struct Key(PropertyID property) : IComparable<Entry>
    {
        public Int32 CompareTo(Entry other)
        {
            return property.CompareTo(other.Property);
        }
    }
}
