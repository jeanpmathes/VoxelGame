// <copyright file="GridTests.cs" company="VoxelGame">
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

[TestSubject(typeof(Grid))]
public class GridTests() : VisualTestBase<Grid>(() => new Grid())
{
    private static readonly Size availableSize = new(Width: 400, Height: 300);

    private readonly MockGrid grid = new() {Visibility = Visibility.Visible};

    [Fact]
    public void Grid_ShouldFillCellsRowByRow()
    {
        grid.Rows = new[] {Length.Auto, Length.Auto};
        grid.Columns = new[] {Length.Auto, Length.Auto};

        MockVisual first = AddChild();
        MockVisual second = AddChild();
        MockVisual third = AddChild();

        Layout();

        Assert.Equal(new Rectangle(X: 0, Y: 0, Width: 50, Height: 20), first.Bounds);
        Assert.Equal(new Rectangle(X: 50, Y: 0, Width: 50, Height: 20), second.Bounds);
        Assert.Equal(new Rectangle(X: 0, Y: 20, Width: 50, Height: 20), third.Bounds);
        Assert.Equal(new Size(Width: 100, Height: 40), grid.MeasuredSize);
    }

    [Fact]
    public void Grid_ShouldExcludeChildrenBeyondLastCellAndTheirDescendants()
    {
        grid.Rows = new[] {Length.Auto};
        grid.Columns = new[] {Length.Auto, Length.Auto};

        AddChild();
        AddChild();
        MockVisual third = AddChild();

        MockVisual descendant = new();
        third.AddChild(descendant);

        Layout();

        Assert.True(third.IsExcluded);
        Assert.True(descendant.IsExcluded);
        Assert.Equal(Rectangle.Empty, third.Bounds);

        grid.Columns = new[] {Length.Auto, Length.Auto, Length.Auto};
        Layout();

        Assert.False(third.IsExcluded);
        Assert.False(descendant.IsExcluded);
        Assert.Equal(new Rectangle(X: 100, Y: 0, Width: 50, Height: 20), third.Bounds);
    }

    [Fact]
    public void Grid_ShouldGiveAbsoluteAndPercentageSectionsTheirFixedSize()
    {
        grid.Rows = new[] {Length.Absolute(30)};
        grid.Columns = new[] {Length.Absolute(100), Length.Percentage(25)};

        MockVisual first = AddChild();
        MockVisual second = AddChild();

        Layout();

        Assert.Equal(new Rectangle(X: 0, Y: 0, Width: 100, Height: 30), first.Bounds);
        Assert.Equal(new Rectangle(X: 100, Y: 0, Width: 100, Height: 30), second.Bounds);
        Assert.Equal(new Size(Width: 100, Height: 30), first.LastAvailableSize);
    }

    [Fact]
    public void Grid_ShouldSizeAutoSectionsByLargestChild()
    {
        grid.Rows = new[] {Length.Auto, Length.Auto};
        grid.Columns = new[] {Length.Auto, Length.Auto};

        MockVisual first = AddChild(width: 50, height: 20);
        MockVisual second = AddChild(width: 30, height: 40);
        MockVisual third = AddChild(width: 70, height: 10);

        Layout();

        Assert.Equal(new Rectangle(X: 0, Y: 0, Width: 70, Height: 40), first.Bounds);
        Assert.Equal(new Rectangle(X: 70, Y: 0, Width: 30, Height: 40), second.Bounds);
        Assert.Equal(new Rectangle(X: 0, Y: 40, Width: 70, Height: 10), third.Bounds);
        Assert.Equal(new Size(Width: 100, Height: 50), grid.MeasuredSize);

        third.Visibility = Visibility.Collapsed;
        Layout();

        Assert.Equal(new Rectangle(X: 0, Y: 0, Width: 50, Height: 40), first.Bounds);
        Assert.Equal(new Rectangle(X: 50, Y: 0, Width: 30, Height: 40), second.Bounds);
        Assert.Equal(new Size(Width: 80, Height: 40), grid.MeasuredSize);
    }

    [Fact]
    public void Grid_ShouldShareLeftoverSpaceAmongRelativeSectionsByWeight()
    {
        grid.Rows = new[] {Length.Auto};
        grid.Columns = new[] {Length.Absolute(100), Length.Relative(1), Length.Relative(3)};

        MockVisual first = AddChild();
        MockVisual second = AddChild();
        MockVisual third = AddChild();

        Layout();

        Assert.Equal(new Rectangle(X: 0, Y: 0, Width: 100, Height: 20), first.Bounds);
        Assert.Equal(new Rectangle(X: 100, Y: 0, Width: 75, Height: 20), second.Bounds);
        Assert.Equal(new Rectangle(X: 175, Y: 0, Width: 225, Height: 20), third.Bounds);

        grid.Columns = new[] {Length.Absolute(500), Length.Relative(1), Length.Relative(3)};
        Layout();

        Assert.Equal(new Rectangle(X: 0, Y: 0, Width: 500, Height: 20), first.Bounds);
        Assert.Equal(expected: 0, second.Bounds.Width);
        Assert.Equal(expected: 0, third.Bounds.Width);
        Assert.Equal(new Size(Width: 500, Height: 20), grid.MeasuredSize);
    }

    [Fact]
    public void Grid_ShouldPutSpacingOnlyBetweenSections()
    {
        grid.Rows = new[] {Length.Auto, Length.Auto};
        grid.Columns = new[] {Length.Absolute(50), Length.Relative(1), Length.Relative(1)};
        grid.RowSpacing = 8;
        grid.ColumnSpacing = 8;

        MockVisual first = AddChild();
        MockVisual second = AddChild();
        MockVisual third = AddChild();
        MockVisual fourth = AddChild();

        Layout();

        Assert.Equal(new Rectangle(X: 0, Y: 0, Width: 50, Height: 20), first.Bounds);
        Assert.Equal(new Rectangle(X: 58, Y: 0, Width: 167, Height: 20), second.Bounds);
        Assert.Equal(new Rectangle(X: 233, Y: 0, Width: 167, Height: 20), third.Bounds);
        Assert.Equal(new Rectangle(X: 0, Y: 28, Width: 50, Height: 20), fourth.Bounds);
        Assert.Equal(new Size(Width: 400, Height: 48), grid.MeasuredSize);
    }

    [Fact]
    public void Grid_ShouldPlaceCellsInsidePadding()
    {
        grid.Padding = new Thickness(10);
        grid.Rows = new[] {Length.Auto};
        grid.Columns = new[] {Length.Percentage(50), Length.Relative(1)};

        MockVisual first = AddChild();
        MockVisual second = AddChild();

        Layout();

        Assert.Equal(new Rectangle(X: 10, Y: 10, Width: 190, Height: 20), first.Bounds);
        Assert.Equal(new Rectangle(X: 200, Y: 10, Width: 190, Height: 20), second.Bounds);
        Assert.Equal(new Size(Width: 400, Height: 40), grid.MeasuredSize);
    }

    [Fact]
    public void Grid_ShouldMeasureToContentWithInfiniteAvailableSizeAndGiveExtraSizeToRelativeSections()
    {
        grid.Rows = new[] {Length.Auto};
        grid.Columns = new[] {Length.Absolute(50), Length.Percentage(50), Length.Relative(1)};

        MockVisual first = AddChild(width: 10);
        MockVisual second = AddChild(width: 50);
        MockVisual third = AddChild(width: 70);

        grid.Measure(new Size(Single.PositiveInfinity, availableSize.Height));

        Assert.Equal(new Size(Width: 170, Height: 20), grid.MeasuredSize);
        Assert.Equal(Single.PositiveInfinity, third.LastAvailableSize.Width);

        grid.Arrange(new Rectangle(Point.Empty, grid.MeasuredSize));

        Assert.Equal(new Rectangle(X: 50, Y: 0, Width: 50, Height: 20), second.Bounds);
        Assert.Equal(new Rectangle(X: 100, Y: 0, Width: 70, Height: 20), third.Bounds);

        grid.Arrange(new Rectangle(X: 0, Y: 0, Width: 250, Height: 20));

        Assert.Equal(new Rectangle(X: 0, Y: 0, Width: 50, Height: 20), first.Bounds);
        Assert.Equal(new Rectangle(X: 50, Y: 0, Width: 50, Height: 20), second.Bounds);
        Assert.Equal(new Rectangle(X: 100, Y: 0, Width: 150, Height: 20), third.Bounds);
    }

    [Fact]
    public void Grid_ShouldShrinkOnlyRelativeSectionsWhenArrangedSmallerThanMeasured()
    {
        grid.Rows = new[] {Length.Auto};
        grid.Columns = new[] {Length.Absolute(50), Length.Relative(1), Length.Relative(3)};

        MockVisual fixedChild = AddChild(width: 0);
        MockVisual smallChild = AddChild(width: 0);
        MockVisual largeChild = AddChild(width: 0);

        grid.Measure(new Size(Width: 210, Height: 100));
        grid.Arrange(new Rectangle(X: 0, Y: 0, Width: 110, Height: 20));

        Assert.Equal(new Rectangle(X: 0, Y: 0, Width: 50, Height: 20), fixedChild.Bounds);
        Assert.Equal(new Rectangle(X: 50, Y: 0, Width: 15, Height: 20), smallChild.Bounds);
        Assert.Equal(new Rectangle(X: 65, Y: 0, Width: 45, Height: 20), largeChild.Bounds);

        grid.Arrange(new Rectangle(X: 0, Y: 0, Width: 40, Height: 20));

        Assert.Equal(new Rectangle(X: 0, Y: 0, Width: 50, Height: 20), fixedChild.Bounds);
        Assert.Equal(expected: 0, smallChild.Bounds.Width);
        Assert.Equal(expected: 0, largeChild.Bounds.Width);
    }

    [Fact]
    public void Grid_ShouldMeasureChildrenInLeftoverRowsWithFinalCellSize()
    {
        grid.Rows = new[] {Length.Relative(1)};
        grid.Columns = new[] {Length.Auto, Length.Absolute(100)};

        MockVisual autoColumnChild = AddChild();
        MockVisual fixedColumnChild = AddChild();

        Layout();

        Assert.Equal(expected: 2, autoColumnChild.MeasureCalls);
        Assert.Equal(new Size(Width: 50, Height: 300), autoColumnChild.LastAvailableSize);

        Assert.Equal(expected: 1, fixedColumnChild.MeasureCalls);
        Assert.Equal(new Size(Width: 100, Height: 300), fixedColumnChild.LastAvailableSize);
    }

    private MockVisual AddChild(Single width = 50, Single height = 20)
    {
        MockVisual child = new() {MinimumWidth = width, MinimumHeight = height};

        grid.AddChild(child);

        return child;
    }

    private void Layout()
    {
        grid.Measure(availableSize);
        grid.Arrange(new Rectangle(Point.Empty, availableSize));
    }

    private class MockGrid : Grid
    {
        public new void AddChild(Visual child)
        {
            base.AddChild(child);
        }
    }
}
