// <copyright file="LinearLayoutTests.cs" company="VoxelGame">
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
using VoxelGame.GUI.Visuals;
using Xunit;

namespace VoxelGame.GUI.Tests.Visuals;

[TestSubject(typeof(LinearLayout))]
public class LinearLayoutTests() : VisualTestBase<LinearLayout>(() => new LinearLayout())
{
    private readonly MockLinearLayout layout = new() {Visibility = Visibility.Visible};

    [Fact]
    public void LinearLayout_Measure_ShouldUseMinimumSizeWithoutChildren()
    {
        layout.Measure(new Size(Width: 200f, Height: 200f));

        Assert.Equal(expected: 1f, layout.MeasuredSize.Width);
        Assert.Equal(expected: 1f, layout.MeasuredSize.Height);
    }

    [Fact]
    public void LinearLayout_Measure_ShouldFitSizeOfSingleChild()
    {
        layout.AddChild(new MockVisual {MinimumWidth = 50f, MinimumHeight = 30f});
        layout.Measure(new Size(Width: 200f, Height: 200f));

        Assert.Equal(expected: 50f, layout.MeasuredSize.Width);
        Assert.Equal(expected: 30f, layout.MeasuredSize.Height);
    }

    [Theory]
    [InlineData(Orientation.Horizontal)]
    [InlineData(Orientation.Vertical)]
    public void LinearLayout_Measure_ShouldSumChildrenAlongAndUseMaximumAcrossOrientation(Orientation orientation)
    {
        layout.Orientation = orientation;

        layout.AddChild(CreateChild(orientation, along: 40f, across: 20f));
        layout.AddChild(CreateChild(orientation, along: 60f, across: 50f));
        layout.AddChild(CreateChild(orientation, along: 30f, across: 10f));

        layout.Measure(new Size(Width: 500f, Height: 500f));

        Assert.Equal(Size.Oriented(orientation, along: 130f, across: 50f), layout.MeasuredSize);
    }

    [Fact]
    public void LinearLayout_Measure_ShouldIncludePadding()
    {
        layout.Padding = new Thickness(left: 10f, top: 5f, right: 10f, bottom: 5f);
        layout.AddChild(new MockVisual {MinimumWidth = 50f, MinimumHeight = 30f});

        layout.Measure(new Size(Width: 200f, Height: 200f));

        Assert.Equal(expected: 70f, layout.MeasuredSize.Width);
        Assert.Equal(expected: 40f, layout.MeasuredSize.Height);
    }

    [Theory]
    [InlineData(Orientation.Horizontal)]
    [InlineData(Orientation.Vertical)]
    public void LinearLayout_Arrange_ShouldPlaceChildrenInOrderAlongOrientation(Orientation orientation)
    {
        layout.Orientation = orientation;

        MockVisual child1 = CreateChild(orientation, along: 40f, across: 20f);
        MockVisual child2 = CreateChild(orientation, along: 60f, across: 30f);

        layout.AddChild(child1);
        layout.AddChild(child2);

        Size size = Size.Oriented(orientation, along: 200f, across: 100f);

        layout.Measure(size);
        layout.Arrange(new Rectangle(Point.Empty, size));

        Assert.Equal(new Rectangle(Point.Empty, Size.Oriented(orientation, along: 40f, across: 100f)), child1.Bounds);
        Assert.Equal(new Rectangle(Point.Empty + Size.Oriented(orientation, along: 40f, across: 0f), Size.Oriented(orientation, along: 60f, across: 100f)), child2.Bounds);
    }

    [Theory]
    [InlineData(Orientation.Horizontal)]
    [InlineData(Orientation.Vertical)]
    public void LinearLayout_Measure_ShouldAddSpacingBetweenChildren(Orientation orientation)
    {
        layout.Orientation = orientation;
        layout.Spacing = 10f;

        layout.AddChild(CreateChild(orientation, along: 40f, across: 20f));
        layout.AddChild(CreateChild(orientation, along: 60f, across: 50f));
        layout.AddChild(CreateChild(orientation, along: 30f, across: 10f));

        layout.Measure(new Size(Width: 500f, Height: 500f));

        Assert.Equal(Size.Oriented(orientation, along: 150f, across: 50f), layout.MeasuredSize);
    }

    [Fact]
    public void LinearLayout_Measure_ShouldNotAddSpacingForCollapsedChild()
    {
        layout.Spacing = 10f;

        layout.AddChild(new MockVisual {MinimumWidth = 40f, MinimumHeight = 20f});
        layout.AddChild(new MockVisual {MinimumWidth = 60f, MinimumHeight = 50f, Visibility = Visibility.Collapsed});
        layout.AddChild(new MockVisual {MinimumWidth = 30f, MinimumHeight = 10f});

        layout.Measure(new Size(Width: 500f, Height: 500f));

        Assert.Equal(expected: 80f, layout.MeasuredSize.Width);
    }

    [Theory]
    [InlineData(Orientation.Horizontal)]
    [InlineData(Orientation.Vertical)]
    public void LinearLayout_Arrange_ShouldSeparateChildrenBySpacing(Orientation orientation)
    {
        layout.Orientation = orientation;
        layout.Spacing = 10f;

        MockVisual child1 = CreateChild(orientation, along: 40f, across: 20f);
        MockVisual child2 = CreateChild(orientation, along: 60f, across: 30f);

        layout.AddChild(child1);
        layout.AddChild(child2);

        layout.Measure(new Size(Width: 200f, Height: 200f));
        layout.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 200f));

        Assert.Equal(Point.Empty + Size.Oriented(orientation, along: 50f, across: 0f), child2.Bounds.Location);
    }

    [Fact]
    public void LinearLayout_Arrange_ShouldNotAddSpacingForCollapsedChild()
    {
        layout.Spacing = 10f;

        MockVisual child1 = new() {MinimumWidth = 40f, MinimumHeight = 20f};
        MockVisual child2 = new() {MinimumWidth = 60f, MinimumHeight = 30f, Visibility = Visibility.Collapsed};
        MockVisual child3 = new() {MinimumWidth = 30f, MinimumHeight = 10f};

        layout.AddChild(child1);
        layout.AddChild(child2);
        layout.AddChild(child3);

        layout.Measure(new Size(Width: 200f, Height: 100f));
        layout.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 100f));

        Assert.Equal(expected: 50f, child3.Bounds.X);
    }

    [Fact]
    public void LinearLayout_Arrange_ShouldNotArrangeChildrenWhenInnerAreaIsEmpty()
    {
        layout.Padding = new Thickness(20f);

        MockVisual child = new();

        layout.AddChild(child);

        layout.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 30f, Height: 30f));

        Assert.Equal(Rectangle.Empty, child.Bounds);
    }

    private static MockVisual CreateChild(Orientation orientation, Single along, Single across)
    {
        Size size = Size.Oriented(orientation, along, across);

        return new MockVisual {MinimumWidth = size.Width, MinimumHeight = size.Height};
    }

    private class MockLinearLayout : LinearLayout
    {
        public new void AddChild(Visual child)
        {
            base.AddChild(child);
        }
    }
}
