// <copyright file="SizeTests.cs" company="VoxelGame">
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

[TestSubject(typeof(Size))]
public class SizeTests
{
    [Fact]
    public void Size_ClampComponents_ShouldConstrainAllComponents()
    {
        Size result = Size.ClampComponents(new Size(Width: 50, Height: 2), new Size(Width: 10, Height: 5), new Size(Width: 30, Height: 40));

        Assert.Equal(new Size(Width: 30, Height: 5), result);
    }

    [Fact]
    public void Size_MaxComponents_ShouldReturnComponentWiseMaximum()
    {
        Size result = Size.MaxComponents(new Size(Width: 10, Height: 50), new Size(Width: 20, Height: 40));

        Assert.Equal(new Size(Width: 20, Height: 50), result);
    }

    [Theory]
    [InlineData(Orientation.Horizontal, 10f)]
    [InlineData(Orientation.Vertical, 20f)]
    public void Size_Along_ShouldReturnComponentInOrientation(Orientation orientation, Single expected)
    {
        Size size = new(Width: 10, Height: 20);

        Assert.Equal(expected, size.Along(orientation));
    }

    [Theory]
    [InlineData(Orientation.Horizontal, 20f)]
    [InlineData(Orientation.Vertical, 10f)]
    public void Size_Across_ShouldReturnComponentPerpendicularToOrientation(Orientation orientation, Single expected)
    {
        Size size = new(Width: 10, Height: 20);

        Assert.Equal(expected, size.Across(orientation));
    }

    [Theory]
    [InlineData(Orientation.Horizontal, 10f, 20f)]
    [InlineData(Orientation.Vertical, 20f, 10f)]
    public void Size_Oriented_ShouldPlaceComponentsAlongAndAcrossOrientation(Orientation orientation, Single expectedWidth, Single expectedHeight)
    {
        Size size = Size.Oriented(orientation, along: 10, across: 20);

        Assert.Equal(new Size(expectedWidth, expectedHeight), size);
    }
}
