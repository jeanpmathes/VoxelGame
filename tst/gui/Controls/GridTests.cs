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
using VoxelGame.GUI.Controls;
using VoxelGame.GUI.Tests.Rendering;
using VoxelGame.GUI.Themes;
using VoxelGame.GUI.Utilities;
using Xunit;

namespace VoxelGame.GUI.Tests.Controls;

[TestSubject(typeof(Grid))]
public sealed class GridTests() : ControlTestBase<Grid>(() => new Grid()), IDisposable
{
    private readonly Canvas canvas = CreateCanvas();

    public void Dispose()
    {
        canvas.Dispose();
    }

    [Fact]
    public void Grid_ShouldAddAutoSectionsOnUndefinedAxisForAllChildren()
    {
        Control[] children = [CreateChild(), CreateChild(), CreateChild(), CreateChild(), CreateChild()];

        Grid grid = new() {ColumnCount = 2, RowSpacing = 0, ColumnSpacing = 0, Children = children};

        Show(grid);

        Assert.Equal(new Rectangle(X: 0, Y: 40, Width: 50, Height: 20), BoundsOf(children[4]));
        Assert.Equal(new Size(Width: 100, Height: 60), grid.Visualization!.MeasuredSize);

        grid.ColumnCount = (Int32?) null;
        grid.RowCount = 2;
        canvas.Render();

        Assert.Equal(new Rectangle(X: 100, Y: 0, Width: 50, Height: 20), BoundsOf(children[2]));
        Assert.Equal(new Rectangle(X: 0, Y: 20, Width: 50, Height: 20), BoundsOf(children[3]));
        Assert.Equal(new Size(Width: 150, Height: 40), grid.Visualization!.MeasuredSize);
    }

    [Fact]
    public void Grid_ShouldIgnoreCountWhenSectionsAreGiven()
    {
        MockControl first = CreateChild();
        MockControl second = CreateChild();

        Grid grid = new()
        {
            Columns = {new Column {Width = Length.Absolute(100)}},
            ColumnCount = 3,
            RowSpacing = 0,
            ColumnSpacing = 0,
            Children = [first, second]
        };

        Show(grid);

        Assert.Equal(new Rectangle(X: 0, Y: 0, Width: 100, Height: 20), BoundsOf(first));
        Assert.Equal(new Rectangle(X: 0, Y: 20, Width: 100, Height: 20), BoundsOf(second));
    }

    [Fact]
    public void Grid_ShouldExcludeAllChildrenWhenNoAxisIsDefined()
    {
        MockControl child = CreateChild();

        Grid grid = new() {RowSpacing = 0, ColumnSpacing = 0, Children = [child]};

        Show(grid);

        Assert.True(child.Visualization!.IsExcluded);

        grid.ColumnCount = 1;
        canvas.Render();

        Assert.False(child.Visualization!.IsExcluded);
        Assert.Equal(new Rectangle(X: 0, Y: 0, Width: 50, Height: 20), BoundsOf(child));
    }

    [Fact]
    public void Grid_ShouldUpdateLayoutWhenDefinitionChanges()
    {
        MockControl first = CreateChild(width: 30);
        MockControl second = CreateChild(width: 30);

        Column column = new() {Width = Length.Absolute(100)};

        Grid grid = new() {Columns = {column}, RowSpacing = 0, ColumnSpacing = 0, Children = [first, second]};

        Show(grid);

        Assert.Equal(new Rectangle(X: 0, Y: 20, Width: 100, Height: 20), BoundsOf(second));

        column.Width = Length.Absolute(60);
        grid.Columns.Add(new Column {Width = Length.Absolute(40)});
        canvas.Render();

        Assert.Equal(new Rectangle(X: 0, Y: 0, Width: 60, Height: 20), BoundsOf(first));
        Assert.Equal(new Rectangle(X: 60, Y: 0, Width: 40, Height: 20), BoundsOf(second));

        grid.ColumnSpacing = 10;
        canvas.Render();

        Assert.Equal(new Rectangle(X: 70, Y: 0, Width: 40, Height: 20), BoundsOf(second));

        grid.Children.Remove(first);
        canvas.Render();

        Assert.Equal(new Rectangle(X: 0, Y: 0, Width: 60, Height: 20), BoundsOf(second));
    }

    private static Canvas CreateCanvas()
    {
        Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());

        canvas.SetRenderingSize(new Size(Width: 400, Height: 300));

        return canvas;
    }

    private void Show(Control control)
    {
        canvas.Child = control;
        canvas.Render();
    }

    private static MockControl CreateChild(Single width = 50, Single height = 20)
    {
        return new MockControl {MinimumWidth = width, MinimumHeight = height};
    }

    private static Rectangle BoundsOf(Control control)
    {
        return control.Visualization!.Bounds;
    }
}
