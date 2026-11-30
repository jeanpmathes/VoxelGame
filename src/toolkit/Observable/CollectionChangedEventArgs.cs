// <copyright file="CollectionChangedEventArgs.cs" company="VoxelGame">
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

namespace VoxelGame.Toolkit.Observable;

/// <summary>
///     The kind of change made to a collection.
/// </summary>
public enum CollectionChangeAction
{
    /// <summary>
    ///     One or more items were added to the collection.
    /// </summary>
    Add,

    /// <summary>
    ///     One or more items were removed from the collection.
    /// </summary>
    Remove,

    /// <summary>
    ///     One or more items in the collection were replaced with new items.
    /// </summary>
    Replace,

    /// <summary>
    ///     One or more items in the collection were moved from one index to another.
    /// </summary>
    Move,

    /// <summary>
    ///     The order of items in the collection changed, for example by sorting.
    /// </summary>
    Reorder
}

/// <summary>
///     Event arguments describing a change to an observable collection.
/// </summary>
/// <typeparam name="TItem">The type of items in the collection.</typeparam>
public sealed class CollectionChangedEventArgs<TItem> : EventArgs
{
    private CollectionChangedEventArgs() {}

    /// <summary>
    ///     Gets the kind of change that occurred.
    /// </summary>
    public CollectionChangeAction Action { get; private init; }

    /// <summary>
    ///     Gets the items that were added, replaced old items, or were moved.
    /// </summary>
    public IReadOnlyList<TItem> NewItems { get; private init; } = [];

    /// <summary>
    ///     Gets the items that were removed, were replaced, or were moved.
    /// </summary>
    public IReadOnlyList<TItem> OldItems { get; private init; } = [];

    /// <summary>
    ///     Gets the new index of the affected items, or <c>-1</c> if not applicable.
    /// </summary>
    public Int32 NewIndex { get; private init; } = -1;

    /// <summary>
    ///     Gets the old index of the affected items, or <c>-1</c> if not applicable.
    /// </summary>
    public Int32 OldIndex { get; private init; } = -1;

    /// <summary>
    ///     Creates event arguments for a <see cref="CollectionChangeAction.Add" /> action.
    /// </summary>
    /// <param name="newItems">The added items.</param>
    /// <param name="newIndex">The index of the first added item.</param>
    /// <returns>The event arguments.</returns>
    public static CollectionChangedEventArgs<TItem> Added(IReadOnlyList<TItem> newItems, Int32 newIndex)
    {
        return new CollectionChangedEventArgs<TItem>
        {
            Action = CollectionChangeAction.Add,
            NewItems = newItems,
            OldItems = [],
            NewIndex = newIndex,
            OldIndex = -1
        };
    }

    /// <summary>
    ///     Creates event arguments for a <see cref="CollectionChangeAction.Remove" /> action.
    /// </summary>
    /// <param name="oldItems">The removed items.</param>
    /// <param name="oldIndex">The index the first removed item had.</param>
    /// <returns>The event arguments.</returns>
    public static CollectionChangedEventArgs<TItem> Removed(IReadOnlyList<TItem> oldItems, Int32 oldIndex)
    {
        return new CollectionChangedEventArgs<TItem>
        {
            Action = CollectionChangeAction.Remove,
            NewItems = [],
            OldItems = oldItems,
            NewIndex = -1,
            OldIndex = oldIndex
        };
    }

    /// <summary>
    ///     Creates event arguments for a <see cref="CollectionChangeAction.Replace" /> action.
    /// </summary>
    /// <param name="newItems">The items that replaced the old items.</param>
    /// <param name="oldItems">The replaced items.</param>
    /// <param name="index">The index of the first replaced item.</param>
    /// <returns>The event arguments.</returns>
    public static CollectionChangedEventArgs<TItem> Replaced(IReadOnlyList<TItem> newItems, IReadOnlyList<TItem> oldItems, Int32 index)
    {
        return new CollectionChangedEventArgs<TItem>
        {
            Action = CollectionChangeAction.Replace,
            NewItems = newItems,
            OldItems = oldItems,
            NewIndex = index,
            OldIndex = index
        };
    }

    /// <summary>
    ///     Creates event arguments for a <see cref="CollectionChangeAction.Move" /> action.
    /// </summary>
    /// <param name="items">The moved items.</param>
    /// <param name="oldIndex">The index the first moved item had before the move.</param>
    /// <param name="newIndex">The index of the first moved item after the move.</param>
    /// <returns>The event arguments.</returns>
    public static CollectionChangedEventArgs<TItem> Moved(IReadOnlyList<TItem> items, Int32 oldIndex, Int32 newIndex)
    {
        return new CollectionChangedEventArgs<TItem>
        {
            Action = CollectionChangeAction.Move,
            NewItems = items,
            OldItems = items,
            NewIndex = newIndex,
            OldIndex = oldIndex
        };
    }

    /// <summary>
    ///     Creates event arguments for a <see cref="CollectionChangeAction.Reorder" /> action.
    /// </summary>
    /// <returns>The event arguments.</returns>
    public static CollectionChangedEventArgs<TItem> Reordered()
    {
        return new CollectionChangedEventArgs<TItem>
        {
            Action = CollectionChangeAction.Reorder,
            NewItems = [],
            OldItems = [],
            NewIndex = -1,
            OldIndex = -1
        };
    }
}
