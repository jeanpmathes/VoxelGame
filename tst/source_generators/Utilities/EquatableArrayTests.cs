// <copyright file="EquatableArrayTests.cs" company="VoxelGame">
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
using VoxelGame.SourceGenerators.Utilities;
using Xunit;

namespace VoxelGame.SourceGenerators.Tests.Utilities;

[TestSubject(typeof(EquatableArray<>))]
public class EquatableArrayTests
{
    [Fact]
    public void EquatableArray_Equals_ShouldBeTrueWhenElementsAreEqual()
    {
        EquatableArray<String> first = ["a", "b"];
        EquatableArray<String> second = ["a", "b"];

        Assert.True(first == second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void EquatableArray_Equals_ShouldBeFalseWhenOrderDiffers()
    {
        EquatableArray<String> first = ["a", "b"];
        EquatableArray<String> second = ["b", "a"];

        Assert.True(first != second);
    }

    [Fact]
    public void EquatableArray_Equals_ShouldTreatDefaultAsEmpty()
    {
        EquatableArray<String> empty = [];

        Assert.True(default == empty);
        Assert.Empty(default(EquatableArray<String>));
    }
}
