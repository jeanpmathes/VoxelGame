// <copyright file="PooledListTests.cs" company="VoxelGame">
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
using VoxelGame.Toolkit.Collections;
using Xunit;

namespace VoxelGame.Toolkit.Tests.Collections;

[TestSubject(typeof(PooledList<>))]
public class PooledListTests
{
    private static readonly Int32[] collection = [1, 2, 3];

    [Fact]
    public void PooledList_Add_ShouldAppendItemsInOrder()
    {
        using PooledList<Int32> list = PooledList<Int32>.Rent();

        list.Add(item: 1);
        list.Add(item: 2);
        list.Add(item: 3);

        Assert.Equal(expected: 1, list[index: 0]);
        Assert.Equal(expected: 2, list[index: 1]);
        Assert.Equal(expected: 3, list[index: 2]);

        Assert.Equal(expected: 3, list.Count);
    }

    [Fact]
    public void PooledList_AddRange_ShouldAppendItemsInOrder()
    {
        using PooledList<Int32> list = PooledList<Int32>.Rent();

        list.AddRange(collection);

        Assert.Equal(expected: 1, list[index: 0]);
        Assert.Equal(expected: 2, list[index: 1]);
        Assert.Equal(expected: 3, list[index: 2]);
    }

    [Fact]
    public void PooledList_Clear_ShouldRemoveAllItems()
    {
        using PooledList<Int32> list = PooledList<Int32>.Rent();

        list.AddRange(collection);
        list.Clear();

        Assert.Empty(list);
    }

    [Fact]
    public void PooledList_ShouldContainAddedItemsAndNotContainRemovedItems()
    {
        using PooledList<Int32> list = PooledList<Int32>.Rent();

        list.AddRange(collection);

        Assert.Contains(expected: 1, list);
        Assert.Contains(expected: 2, list);
        Assert.Contains(expected: 3, list);
        Assert.DoesNotContain(expected: 4, list);

        Int32 index = list.IndexOf(item: 2);
        list.RemoveAt(index);

        Assert.DoesNotContain(expected: 2, list);
        Assert.Equal(expected: 3, list[index: 1]);

        list.Remove(item: 3);

        Assert.DoesNotContain(expected: 3, list);
        Assert.Single(list);
    }

    [Fact]
    public void PooledList_Insert_ShouldShiftFollowingItems()
    {
        using PooledList<Int32> list = PooledList<Int32>.Rent();

        list.AddRange(collection);
        list.Insert(index: 1, item: 5);

        Assert.Equal([1, 5, 2, 3], list);
    }

    [Fact]
    public void PooledList_Rent_ShouldReturnEmptyListAfterADisposedOne()
    {
        PooledList<Int32> first = PooledList<Int32>.Rent();
        first.AddRange(collection);
        first.Dispose();

        using PooledList<Int32> second = PooledList<Int32>.Rent();

        Assert.Empty(second);
    }

    [Fact]
    public void PooledList_Rent_ShouldProvideRequestedCapacity()
    {
        using PooledList<Int32> list = PooledList<Int32>.Rent(capacity: 10);

        Assert.True(list.Capacity >= 10);
    }

    [Fact]
    public void PooledList_AddRange_ShouldGrowWhenAddingCollectionBeyondCapacity()
    {
        using PooledList<Int32> list = PooledList<Int32>.Rent();
        Int32[] items = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];

        list.AddRange((ICollection<Int32>) items);

        Assert.Equal(items, list);
    }

    [Fact]
    public void PooledList_AddRange_ShouldAppendItemsFromSpan()
    {
        using PooledList<Int32> list = PooledList<Int32>.Rent();
        ReadOnlySpan<Int32> items = [1, 2, 3, 4, 5];

        list.AddRange(items);

        Assert.Equal([1, 2, 3, 4, 5], list);
    }

    [Fact]
    public void PooledList_AddRange_ShouldAppendItemsFromOtherPooledList()
    {
        using PooledList<Int32> first = PooledList<Int32>.Rent();
        using PooledList<Int32> second = PooledList<Int32>.Rent();

        first.AddRange(collection: collection);
        second.Add(item: 4);
        second.Add(item: 5);

        first.AddRange(second);

        Assert.Equal([1, 2, 3, 4, 5], first);
    }

    [Fact]
    public void PooledList_EnsureCapacity_ShouldGrowToAtLeastMinimum()
    {
        using PooledList<Int32> list = PooledList<Int32>.Rent();

        list.EnsureCapacity(minimumCapacity: 32);

        Assert.True(list.Capacity >= 32);
    }

    [Fact]
    public void PooledList_CopyTo_ShouldCopyItemsAtOffset()
    {
        using PooledList<Int32> list = PooledList<Int32>.Rent();
        list.AddRange(collection: collection);

        Int32[] destination = new Int32[5];
        list.CopyTo(destination, arrayIndex: 1);

        Assert.Equal([0, 1, 2, 3, 0], destination);
    }

    [Fact]
    public void PooledList_Dispose_ShouldBeIdempotent()
    {
        PooledList<Int32> list = PooledList<Int32>.Rent();
        list.Add(item: 1);

        list.Dispose();
        list.Dispose();
    }

    [Fact]
    public void PooledList_Add_ShouldThrowWhenDisposed()
    {
        PooledList<Int32> list = PooledList<Int32>.Rent();
        list.Dispose();

        Assert.Throws<ObjectDisposedException>(() => list.Add(item: 1));
    }

    [Fact]
    public void PooledList_GetEnumerator_ShouldThrowWhenDisposed()
    {
        PooledList<Int32> list = PooledList<Int32>.Rent();
        list.Dispose();

        Assert.Throws<ObjectDisposedException>(() =>
        {
            using PooledList<Int32>.Enumerator enumerator = list.GetEnumerator();
        });
    }
}
