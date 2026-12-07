// <copyright file="ObservableList.cs" company="VoxelGame">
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
using System.Collections;
using System.Collections.Generic;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.Toolkit.Observable;

/// <summary>
///     A list that observable expressions can depend on. When an expression reads only <see cref="Count" />, its
///     observers are not notified of changes that leave the count unchanged.
/// </summary>
/// <typeparam name="TItem">The type of the items.</typeparam>
public sealed class ObservableList<TItem> : IList<TItem>, IReadOnlyList<TItem>, IObservable
{
    private static readonly PropertyID countProperty = PropertyRegistry.Register<ObservableList<TItem>>(nameof(Count));
    private static readonly PropertyID itemsProperty = PropertyRegistry.RegisterIndexer<ObservableList<TItem>>();

    private readonly List<TItem> items = [];

    private ObservableState? observableState;

    /// <summary>
    ///     Creates an empty list.
    /// </summary>
    public ObservableList() {}

    /// <summary>
    ///     Creates a list containing the given initial items.
    /// </summary>
    /// <param name="initialItems">The initial items.</param>
    public ObservableList(IEnumerable<TItem> initialItems)
    {
        items.AddRange(initialItems);
    }

    /// <inheritdoc cref="ICollection{TItem}.Count" />
    public Int32 Count
    {
        get
        {
            Tracker.Track(this, countProperty);

            return items.Count;
        }
    }

    /// <inheritdoc cref="ICollection{TItem}.IsReadOnly" />
    public Boolean IsReadOnly => false;

    /// <inheritdoc cref="IList{TItem}.this" />
    public TItem this[Int32 index]
    {
        get
        {
            Tracker.Track(this, itemsProperty);

            return items[index];
        }
        set
        {
            Tracker.ThrowIfEvaluating();

            TItem oldItem = items[index];

            if (EqualityComparer<TItem>.Default.Equals(oldItem, value))
                return;

            items[index] = value;

            NotifyChange(isCountChanged: false, CollectionChangedEventArgs<TItem>.Replaced([value], [oldItem], index));
        }
    }

    /// <inheritdoc cref="ICollection{TItem}.Add" />
    public void Add(TItem item)
    {
        Tracker.ThrowIfEvaluating();

        items.Add(item);
        Int32 index = items.Count - 1;

        NotifyChange(isCountChanged: true, CollectionChangedEventArgs<TItem>.Added([item], index));
    }

    /// <inheritdoc cref="ICollection{TItem}.Clear" />
    public void Clear()
    {
        Tracker.ThrowIfEvaluating();

        if (items.Count == 0)
            return;

        TItem[] oldItems = CollectionChanged != null ? [.. items] : [];
        items.Clear();

        NotifyChange(isCountChanged: true, CollectionChangedEventArgs<TItem>.Removed(oldItems, oldIndex: 0));
    }

    /// <inheritdoc cref="ICollection{TItem}.Contains" />
    public Boolean Contains(TItem item)
    {
        Tracker.Track(this, itemsProperty);

        return items.Contains(item);
    }

    /// <inheritdoc cref="ICollection{TItem}.CopyTo" />
    public void CopyTo(TItem[] array, Int32 arrayIndex)
    {
        Tracker.Track(this, itemsProperty);
        items.CopyTo(array, arrayIndex);
    }

    /// <inheritdoc cref="ICollection{TItem}.Remove" />
    public Boolean Remove(TItem item)
    {
        Tracker.ThrowIfEvaluating();

        Int32 index = items.IndexOf(item);

        if (index == -1)
            return false;

        RemoveAt(index);

        return true;
    }

    /// <inheritdoc cref="IList{TItem}.IndexOf" />
    public Int32 IndexOf(TItem item)
    {
        Tracker.Track(this, itemsProperty);

        return items.IndexOf(item);
    }

    /// <inheritdoc cref="IList{TItem}.Insert" />
    public void Insert(Int32 index, TItem item)
    {
        Tracker.ThrowIfEvaluating();

        items.Insert(index, item);

        NotifyChange(isCountChanged: true, CollectionChangedEventArgs<TItem>.Added([item], index));
    }

    /// <inheritdoc cref="IList{TItem}.RemoveAt" />
    public void RemoveAt(Int32 index)
    {
        Tracker.ThrowIfEvaluating();

        TItem item = items[index];
        items.RemoveAt(index);

        NotifyChange(isCountChanged: true, CollectionChangedEventArgs<TItem>.Removed([item], index));
    }

    /// <inheritdoc />
    IEnumerator<TItem> IEnumerable<TItem>.GetEnumerator()
    {
        return GetEnumerator();
    }

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    /// <inheritdoc cref="IEnumerable{TItem}.GetEnumerator" />
    public List<TItem>.Enumerator GetEnumerator()
    {
        Tracker.Track(this, itemsProperty);

        return items.GetEnumerator();
    }

    /// <summary>
    ///     Occurs when items are added, removed, replaced, moved, or reordered in the list. Raised immediately inside
    ///     the change transaction, before deferred observer updates run.
    /// </summary>
    public event EventHandler<CollectionChangedEventArgs<TItem>>? CollectionChanged;

    /// <summary>
    ///     Moves an item from an old index to a new index.
    /// </summary>
    /// <param name="oldIndex">The index of the item to move.</param>
    /// <param name="newIndex">The destination index.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if either index is out of range.</exception>
    public void Move(Int32 oldIndex, Int32 newIndex)
    {
        Tracker.ThrowIfEvaluating();

        if (oldIndex < 0 || oldIndex >= items.Count)
            throw Exceptions.ArgumentOutOfRange(nameof(oldIndex), oldIndex);

        if (newIndex < 0 || newIndex >= items.Count)
            throw Exceptions.ArgumentOutOfRange(nameof(newIndex), newIndex);

        if (oldIndex == newIndex)
            return;

        TItem item = items[oldIndex];
        items.RemoveAt(oldIndex);
        items.Insert(newIndex, item);

        NotifyChange(isCountChanged: false, CollectionChangedEventArgs<TItem>.Moved([item], oldIndex, newIndex));
    }

    /// <summary>
    ///     Sorts the items in the list using the specified comparison.
    /// </summary>
    /// <param name="comparison">The comparison function to sort with.</param>
    public void Sort(Comparison<TItem> comparison)
    {
        Tracker.ThrowIfEvaluating();

        if (items.Count <= 1)
            return;

        items.Sort(comparison);

        NotifyChange(isCountChanged: false, CollectionChangedEventArgs<TItem>.Reordered());
    }

    #region OBSERVABLE

    /// <inheritdoc />
    public void Subscribe(PropertyID property, IObserver observer)
    {
        ObservableState.Subscribe(ref observableState, property, observer);
    }

    /// <inheritdoc />
    public void Unsubscribe(PropertyID property, IObserver observer)
    {
        ObservableState.Unsubscribe(ref observableState, property, observer);
    }

    /// <summary>
    ///     Notifies observers and raises <see cref="CollectionChanged" /> in one transaction. Deferred updates scheduled
    ///     by the change run after the event, so any change made by an update is reported after this one.
    /// </summary>
    private void NotifyChange(Boolean isCountChanged, CollectionChangedEventArgs<TItem> change)
    {
        using ObservableTransaction.Scope transaction = ObservableTransaction.Begin();

        if (isCountChanged)
            observableState?.Notify(this, countProperty);

        observableState?.Notify(this, itemsProperty);

        CollectionChanged?.Invoke(this, change);
    }

    #endregion OBSERVABLE
}
