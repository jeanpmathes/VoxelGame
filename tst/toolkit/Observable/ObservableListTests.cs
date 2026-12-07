// <copyright file="ObservableListTests.cs" company="VoxelGame">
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
using JetBrains.Annotations;
using VoxelGame.Toolkit.Observable;
using Xunit;

namespace VoxelGame.Toolkit.Tests.Observable;

[TestSubject(typeof(ObservableList<>))]
public class ObservableListTests
{
    private readonly ObservableList<String> list = [];

    [Fact]
    public void ObservableList_Constructor_ShouldContainInitialItems()
    {
        // A collection expression would call Add for each item instead of the constructor under test.
        // ReSharper disable once UseCollectionExpression
        ObservableList<String> initialized = new(["a", "b"]);

        Assert.Equal(["a", "b"], initialized);
    }

    [Fact]
    public void ObservableList_Add_ShouldThrowWithoutChangingListWhileEvaluating()
    {
        using (Tracker.Begin())
            Assert.Throws<InvalidOperationException>(() => list.Add("a"));

        Assert.Empty(list);
    }

    [Fact]
    public void ObservableList_Remove_ShouldThrowWhileEvaluatingWhenItemIsNotInList()
    {
        using (Tracker.Begin())
            Assert.Throws<InvalidOperationException>(() => list.Remove("a"));
    }

    [Fact]
    public void ObservableList_Add_ShouldReportChangeOfUpdateAfterOwnChange()
    {
        List<Int32> indexes = [];
        list.CollectionChanged += (_, change) => indexes.Add(change.NewIndex);

        MockObserver observer = MockObserver.Observe(() => list.Count,
            () =>
            {
                if (list.Count == 1)
                    list.Add("b");
            });

        list.Add("a");

        Assert.Equal([0, 1], indexes);
        Assert.Equal(["a", "b"], list);
        Assert.Equal([(0, 1), (1, 2)], observer.Changes);
    }

    [Fact]
    public void ObservableList_Move_ShouldThrowWithoutChangingListWhenIndexIsOutOfRange()
    {
        list.Add("a");
        list.Add("b");

        Assert.Throws<ArgumentOutOfRangeException>(() => list.Move(oldIndex: 0, newIndex: 2));

        Assert.Equal(["a", "b"], list);
    }

    [Fact]
    public void ObservableList_Move_ShouldNotAffectExpressionReadingOnlyCount()
    {
        list.Add("a");
        list.Add("b");

        MockObserver observer = MockObserver.Observe(() => list.Count);

        list.Move(oldIndex: 0, newIndex: 1);

        Assert.Equal(expected: 0, observer.NotificationCount);
        Assert.Equal(["b", "a"], list);
    }

    [Fact]
    public void ObservableList_Move_ShouldAffectExpressionReadingItems()
    {
        list.Add("a");
        list.Add("b");

        MockObserver observer = MockObserver.Observe(() => list[0].Length);

        list.Move(oldIndex: 0, newIndex: 1);

        Assert.Equal(expected: 1, observer.NotificationCount);
    }

    [Fact]
    public void ObservableList_Add_ShouldAffectExpressionsReadingCountOrItems()
    {
        MockObserver countObserver = MockObserver.Observe(() => list.Count);
        MockObserver itemsObserver = MockObserver.Observe(() => list.IndexOf("a"));

        list.Add("a");

        Assert.Equal([(0, 1)], countObserver.Changes);
        Assert.Equal([(-1, 0)], itemsObserver.Changes);
    }

    [Fact]
    public void ObservableList_Add_ShouldUpdateExpressionReadingCountAndItemsOnce()
    {
        Int32 updates = 0;

        MockObserver.Observe(() => list.Count + list.IndexOf("a"), () => updates += 1);

        list.Add("a");

        Assert.Equal(expected: 1, updates);
    }

    [Fact]
    public void ObservableList_CollectionChanged_ShouldReportChangesInOrderInsideTransaction()
    {
        List<String> events = [];

        list.CollectionChanged += (_, args) => events.Add($"{args.Action.ToStringFast()}:{String.Join(",", args.NewItems)}{String.Join(",", args.OldItems)}");

        using (ObservableTransaction.Begin())
        {
            list.Add("a");
            list.Add("b");
            list.Remove("a");

            Assert.Equal(["Add:a", "Add:b", "Remove:a"], events);
        }
    }

    [Fact]
    public void ObservableList_Indexer_ShouldReportReplaceAndIgnoreSameValue()
    {
        list.Add("a");

        List<CollectionChangedEventArgs<String>> events = [];
        list.CollectionChanged += (_, args) => events.Add(args);

        MockObserver countObserver = MockObserver.Observe(() => list.Count);
        MockObserver itemsObserver = MockObserver.Observe(() => list[0].Length);

        list[0] = "a";

        Assert.Empty(events);
        Assert.Equal(expected: 0, countObserver.NotificationCount);
        Assert.Equal(expected: 0, itemsObserver.NotificationCount);

        list[0] = "bb";

        CollectionChangedEventArgs<String> change = Assert.Single(events);
        Assert.Equal(CollectionChangeAction.Replace, change.Action);
        Assert.Equal(["a"], change.OldItems);
        Assert.Equal(["bb"], change.NewItems);
        Assert.Equal(expected: 0, countObserver.NotificationCount);
        Assert.Equal(expected: 1, itemsObserver.NotificationCount);
    }

    [Fact]
    public void ObservableList_Insert_ShouldInsertItemAndReportAdd()
    {
        list.Add("a");
        list.Add("c");

        CollectionChangedEventArgs<String>? change = null;
        list.CollectionChanged += (_, args) => change = args;

        list.Insert(index: 1, "b");

        Assert.Equal(["a", "b", "c"], list);
        Assert.NotNull(change);
        Assert.Equal(CollectionChangeAction.Add, change.Action);
        Assert.Equal(expected: 1, change.NewIndex);
        Assert.Equal(["b"], change.NewItems);
    }

    [Fact]
    public void ObservableList_RemoveAt_ShouldRemoveItemAndReportRemove()
    {
        list.Add("a");
        list.Add("b");

        CollectionChangedEventArgs<String>? change = null;
        list.CollectionChanged += (_, args) => change = args;

        list.RemoveAt(index: 0);

        Assert.Equal(["b"], list);
        Assert.NotNull(change);
        Assert.Equal(CollectionChangeAction.Remove, change.Action);
        Assert.Equal(expected: 0, change.OldIndex);
        Assert.Equal(["a"], change.OldItems);
    }

    [Fact]
    public void ObservableList_Move_ShouldDoNothingWhenIndicesAreEqual()
    {
        list.Add("a");
        list.Add("b");

        Boolean raised = false;
        list.CollectionChanged += (_, _) => raised = true;

        MockObserver itemsObserver = MockObserver.Observe(() => list[0].Length);

        list.Move(oldIndex: 1, newIndex: 1);

        Assert.False(raised);
        Assert.Equal(expected: 0, itemsObserver.NotificationCount);
        Assert.Equal(["a", "b"], list);
    }

    [Fact]
    public void ObservableList_Clear_ShouldIgnoreEmptyListAndRemoveAllItems()
    {
        List<CollectionChangedEventArgs<String>> events = [];
        list.CollectionChanged += (_, args) => events.Add(args);

        list.Clear();
        Assert.Empty(events);

        list.Add("a");
        events.Clear();

        MockObserver countObserver = MockObserver.Observe(() => list.Count);
        MockObserver itemsObserver = MockObserver.Observe(() => list.IndexOf("a"));

        list.Clear();

        Assert.Empty(list);
        CollectionChangedEventArgs<String> change = Assert.Single(events);
        Assert.Equal(CollectionChangeAction.Remove, change.Action);
        Assert.Equal(expected: 0, change.OldIndex);
        Assert.Equal(["a"], change.OldItems);
        Assert.Equal(expected: 1, countObserver.NotificationCount);
        Assert.Equal(expected: 1, itemsObserver.NotificationCount);
    }

    [Fact]
    public void ObservableList_Sort_ShouldIgnoreListsWithAtMostOneItem()
    {
        Boolean raised = false;
        list.CollectionChanged += (_, _) => raised = true;

        list.Sort(StringComparer.Ordinal.Compare);
        Assert.False(raised);

        list.Add("a");
        raised = false;

        list.Sort(StringComparer.Ordinal.Compare);
        Assert.False(raised);
    }

    [Fact]
    public void ObservableList_Sort_ShouldSortAndReorderWithoutAffectingCount()
    {
        list.Add("c");
        list.Add("a");
        list.Add("b");

        CollectionChangedEventArgs<String>? change = null;
        list.CollectionChanged += (_, args) => change = args;

        MockObserver countObserver = MockObserver.Observe(() => list.Count);
        MockObserver itemsObserver = MockObserver.Observe(() => list[0].Length);

        list.Sort(StringComparer.Ordinal.Compare);

        Assert.Equal(["a", "b", "c"], list);
        Assert.NotNull(change);
        Assert.Equal(CollectionChangeAction.Reorder, change.Action);
        Assert.Equal(expected: 0, countObserver.NotificationCount);
        Assert.Equal(expected: 1, itemsObserver.NotificationCount);
    }
}
