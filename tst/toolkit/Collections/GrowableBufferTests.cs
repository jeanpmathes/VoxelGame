// <copyright file="GrowableBufferTests.cs" company="VoxelGame">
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
using JetBrains.Annotations;
using VoxelGame.Toolkit.Collections;
using Xunit;

namespace VoxelGame.Toolkit.Tests.Collections;

[TestSubject(typeof(GrowableBuffer<>))]
public class GrowableBufferTests
{
    [Fact]
    public void GrowableBuffer_Add_ShouldGrowWhenFull()
    {
        GrowableBuffer<Int32> buffer = default;

        for (Int32 item = 0; item < 100; item += 1)
            buffer.Add(item);

        Assert.Equal(expected: 100, buffer.Count);
        Assert.Equal(expected: 99, buffer.AsSpan()[99]);

        buffer.Release();
    }

    [Fact]
    public void GrowableBuffer_Insert_ShouldShiftLaterItems()
    {
        GrowableBuffer<Int32> buffer = default;

        buffer.Add(item: 1);
        buffer.Add(item: 3);
        buffer.Insert(index: 1, item: 2);

        Assert.Equal([1, 2, 3], buffer.AsSpan().ToArray());

        buffer.Release();
    }

    [Fact]
    public void GrowableBuffer_RemoveAt_ShouldShiftLaterItems()
    {
        GrowableBuffer<Int32> buffer = default;

        buffer.AddRange([1, 2, 3]);
        buffer.RemoveAt(index: 0);

        Assert.Equal([2, 3], buffer.AsSpan().ToArray());

        buffer.Release();
    }

    [Fact]
    public void GrowableBuffer_Clear_ShouldKeepCapacity()
    {
        GrowableBuffer<Int32> buffer = default;

        buffer.AddRange([1, 2, 3]);
        Int32 capacity = buffer.Capacity;

        buffer.Clear();

        Assert.Equal(expected: 0, buffer.Count);
        Assert.Equal(capacity, buffer.Capacity);

        buffer.Release();
    }

    [Fact]
    public void GrowableBuffer_AddRange_ShouldGrowAndIgnoreEmptySpan()
    {
        GrowableBuffer<Int32> buffer = default;

        buffer.AddRange([]);
        Assert.Equal(expected: 0, buffer.Count);
        Assert.Equal(expected: 0, buffer.Capacity);

        buffer.AddRange([1, 2, 3, 4, 5, 6]);

        Assert.Equal([1, 2, 3, 4, 5, 6], buffer.AsSpan().ToArray());

        buffer.Release();
    }

    [Fact]
    public void GrowableBuffer_EnsureCapacity_ShouldGrowAndKeepSufficientCapacity()
    {
        GrowableBuffer<Int32> buffer = default;

        buffer.EnsureCapacity(minimumCapacity: 16);
        Int32 capacity = buffer.Capacity;

        Assert.True(capacity >= 16);

        buffer.EnsureCapacity(minimumCapacity: 8);

        Assert.Equal(capacity, buffer.Capacity);

        buffer.Release();
    }

    [Fact]
    public void GrowableBuffer_Release_ShouldRemoveCapacity()
    {
        GrowableBuffer<Int32> buffer = default;

        buffer.Release();
        Assert.Equal(expected: 0, buffer.Count);
        Assert.Equal(expected: 0, buffer.Capacity);

        buffer.AddRange([1, 2, 3]);
        buffer.Release();

        Assert.Equal(expected: 0, buffer.Count);
        Assert.Equal(expected: 0, buffer.Capacity);

        buffer.Add(item: 42);

        Assert.Equal([42], buffer.AsSpan().ToArray());

        buffer.Release();
    }

    [Fact]
    public void GrowableBuffer_Equals_ShouldCompareBackingArrayAndCount()
    {
        GrowableBuffer<Int32> first = default;
        GrowableBuffer<Int32> second = default;

        Assert.True(first == second);
        Assert.False(first != second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());

        first.Add(item: 1);
        second.Add(item: 1);

        Assert.False(first == second);
        Assert.True(first != second);

        GrowableBuffer<Int32> copy = first;

        Assert.True(first == copy);
        Assert.True(first.Equals((Object) copy));
        Assert.Equal(first.GetHashCode(), copy.GetHashCode());

        first.Release();
        second.Release();
    }
}
