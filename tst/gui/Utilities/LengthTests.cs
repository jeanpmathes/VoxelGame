// <copyright file="LengthTests.cs" company="VoxelGame">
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
using VoxelGame.GUI.Utilities;
using Xunit;

namespace VoxelGame.GUI.Tests.Utilities;

[TestSubject(typeof(Length))]
public class LengthTests
{
    [Theory]
    [InlineData(-1f)]
    [InlineData(Single.NaN)]
    [InlineData(Single.PositiveInfinity)]
    [InlineData(Single.NegativeInfinity)]
    public void Length_Absolute_ShouldThrowForInvalidValue(Single value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Length.Absolute(value));
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(Single.NaN)]
    [InlineData(Single.PositiveInfinity)]
    [InlineData(Single.NegativeInfinity)]
    public void Length_Percentage_ShouldThrowForInvalidPercent(Single percent)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Length.Percentage(percent));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(Single.NaN)]
    [InlineData(Single.PositiveInfinity)]
    [InlineData(Single.NegativeInfinity)]
    public void Length_Relative_ShouldThrowForInvalidWeight(Single weight)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Length.Relative(weight));
    }
}
