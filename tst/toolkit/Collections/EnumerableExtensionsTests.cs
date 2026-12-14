// <copyright file="EnumerableExtensionsTests.cs" company="VoxelGame">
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

[TestSubject(typeof(EnumerableExtensions))]
public class EnumerableExtensionsTests
{
    [Fact]
    public void EnumerableExtensions_TryFindDuplicate_ShouldReturnFalseForEmptyItems()
    {
        Assert.False(Array.Empty<Int32>().TryFindDuplicate(out _));
    }

    [Fact]
    public void EnumerableExtensions_TryFindDuplicate_ShouldReturnFalseForUniqueItems()
    {
        Int32[] items = [1, 2, 3];

        Assert.False(items.TryFindDuplicate(out _));
    }

    [Fact]
    public void EnumerableExtensions_TryFindDuplicate_ShouldReturnFirstRepeatedItem()
    {
        Int32[] items = [1, 2, 3, 2, 1];

        Assert.True(items.TryFindDuplicate(out Int32 duplicate));
        Assert.Equal(expected: 2, duplicate);
    }
}
