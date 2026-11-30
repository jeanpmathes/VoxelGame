// <copyright file="SpanExtensionsTests.cs" company="VoxelGame">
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

[TestSubject(typeof(SpanExtensions))]
public class SpanExtensionsTests
{
    [Fact]
    public void SpanExtensions_LowerBound_ShouldReturnZeroForEmptySpan()
    {
        ReadOnlySpan<Int32> span = [];

        Assert.Equal(expected: 0, span.LowerBound(5));
    }

    [Fact]
    public void SpanExtensions_UpperBound_ShouldReturnZeroForEmptySpan()
    {
        ReadOnlySpan<Int32> span = [];

        Assert.Equal(expected: 0, span.UpperBound(5));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 4)]
    [InlineData(4, 4)]
    [InlineData(5, 5)]
    [InlineData(6, 6)]
    public void SpanExtensions_LowerBound_ShouldReturnFirstIndexGreaterOrEqual(Int32 target, Int32 expected)
    {
        ReadOnlySpan<Int32> span = [1, 2, 2, 2, 4, 5];

        Assert.Equal(expected, span.LowerBound(target));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 4)]
    [InlineData(3, 4)]
    [InlineData(4, 5)]
    [InlineData(5, 6)]
    [InlineData(6, 6)]
    public void SpanExtensions_UpperBound_ShouldReturnFirstIndexStrictlyGreater(Int32 target, Int32 expected)
    {
        ReadOnlySpan<Int32> span = [1, 2, 2, 2, 4, 5];

        Assert.Equal(expected, span.UpperBound(target));
    }

    [Fact]
    public void SpanExtensions_LowerAndUpperBound_ShouldWorkWithCustomComparable()
    {
        ReadOnlySpan<Entry> span = [new(Group: 1, "a"), new(Group: 2, "b"), new(Group: 2, "c"), new(Group: 4, "d")];

        Assert.Equal(expected: 1, span.LowerBound(new Key(2)));
        Assert.Equal(expected: 3, span.UpperBound(new Key(2)));
    }

    [UsedImplicitly]
    private readonly record struct Entry(Int32 Group, String Value);

    private readonly struct Key(Int32 group) : IComparable<Entry>
    {
        public Int32 CompareTo(Entry other)
        {
            return group.CompareTo(other.Group);
        }
    }
}
