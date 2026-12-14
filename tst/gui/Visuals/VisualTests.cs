// <copyright file="VisualTests.cs" company="VoxelGame">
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
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls.Templates;
using VoxelGame.GUI.Tests.Controls;
using VoxelGame.GUI.Tests.Rendering;
using VoxelGame.GUI.Themes;
using VoxelGame.GUI.Utilities;
using VoxelGame.GUI.Visuals;
using Xunit;
using Canvas = VoxelGame.GUI.Controls.Canvas;

namespace VoxelGame.GUI.Tests.Visuals;

[TestSubject(typeof(Visual))]
public class VisualTests
{
    private readonly MockVisual visual = new();

    [Fact]
    public void Visual_Render_ShouldPopEachPushAfterItsChildren()
    {
        MockRenderer renderer = new();
        Canvas canvas = Canvas.Create(renderer, new Theme());

        canvas.SetRenderingSize(new Size(Width: 100f, Height: 100f));

        canvas.Child = new MockControl
        {
            Template = ControlTemplate.Create<MockControl>(static _ =>
            {
                MockVisual parent = new();

                parent.AddChild(new MockVisual {MinimumWidth = 10f, MinimumHeight = 10f});
                parent.AddChild(new MockVisual {MinimumWidth = 10f, MinimumHeight = 10f});

                return parent;
            })
        };

        canvas.Render();

        String calls = String.Concat(renderer.Calls.ConvertAll(static call => call == "Pop" ? ")" : "("));

        Assert.Equal("((((()()))))", calls);
    }

    [Fact]
    public void Visual_Parent_ShouldUpdateBindingWhenVisualIsMoved()
    {
        MockVisual first = new();
        MockVisual second = new();
        MockVisual child = new();
        first.AddChild(child);

        List<Visual?> parents = [];

        using IDisposable subscription = Binding.Observe(child, static c => c.Parent)
            .Subscribe(parents, static (list, _, newValue) => list.Add(newValue));

        second.AddChild(child);

        Assert.Equal([null, second], parents);
    }

    [Fact]
    public void Visual_Arrange_ShouldUpdateBoundsWhenAvailableSizeChanges()
    {
        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 100f, Height: 100f));
        visual.Arrange(new Rectangle(X: 20f, Y: 30f, Width: 40f, Height: 50f));

        Assert.Equal(expected: 20f, visual.Bounds.X);
        Assert.Equal(expected: 30f, visual.Bounds.Y);
    }

    [Fact]
    public void Visual_Measure_ShouldClampToMinimumSize()
    {
        visual.MinimumWidth = 50f;
        visual.MinimumHeight = 30f;

        visual.Measure(new Size(Width: 200f, Height: 200f));

        Assert.Equal(expected: 50f, visual.MeasuredSize.Width);
        Assert.Equal(expected: 30f, visual.MeasuredSize.Height);
    }

    [Fact]
    public void Visual_Arrange_ShouldTakeMaximumSizeOverChildMinimumSize()
    {
        visual.MaximumWidth = 50f;
        visual.MaximumHeight = 40f;

        MockVisual child = new() {MinimumWidth = 100f, MinimumHeight = 100f};

        visual.SetChild(child);

        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 200f));

        Assert.Equal(expected: 50f, visual.Bounds.Width);
        Assert.Equal(expected: 40f, visual.Bounds.Height);
    }

    [Fact]
    public void Visual_Measure_ShouldIncludeMargin()
    {
        visual.Margin = new Thickness(left: 5f, top: 10f, right: 15f, bottom: 20f);

        visual.Measure(new Size(Width: 200f, Height: 200f));

        Assert.Equal(expected: 21f, visual.MeasuredSize.Width);
        Assert.Equal(expected: 31f, visual.MeasuredSize.Height);
    }

    [Fact]
    public void Visual_Arrange_ShouldOffsetBoundsByMargin()
    {
        visual.Margin = new Thickness(left: 5f, top: 10f, right: 15f, bottom: 20f);

        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 200f));

        Assert.Equal(expected: 5f, visual.Bounds.X);
        Assert.Equal(expected: 10f, visual.Bounds.Y);
    }

    [Fact]
    public void Visual_Arrange_ShouldNotIncludeSizeOfMargin()
    {
        visual.Margin = new Thickness(left: 5f, top: 10f, right: 15f, bottom: 20f);

        visual.Measure(new Size(Width: 200f, Height: 200f));
        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 200f));

        Assert.Equal(expected: 180f, visual.Bounds.Width);
        Assert.Equal(expected: 170f, visual.Bounds.Height);
    }

    [Fact]
    public void Visual_Measure_ShouldIncludePadding()
    {
        visual.Padding = new Thickness(left: 5f, top: 10f, right: 15f, bottom: 20f);
        visual.SetChild(new MockVisual());

        visual.Measure(new Size(Width: 200f, Height: 200f));

        Assert.Equal(expected: 21f, visual.MeasuredSize.Width);
        Assert.Equal(expected: 31f, visual.MeasuredSize.Height);
    }

    [Fact]
    public void Visual_Measure_ShouldSizeHiddenVisualsAsNormal()
    {
        visual.Visibility = Visibility.Hidden;

        visual.Measure(new Size(Width: 200f, Height: 200f));

        Assert.Equal(expected: 1f, visual.MeasuredSize.Width);
        Assert.Equal(expected: 1f, visual.MeasuredSize.Height);
    }

    [Fact]
    public void Visual_Measure_ShouldSizeCollapsedVisualsAsEmpty()
    {
        visual.Visibility = Visibility.Collapsed;

        visual.Measure(new Size(Width: 200f, Height: 200f));

        Assert.Equal(expected: 0f, visual.MeasuredSize.Width);
        Assert.Equal(expected: 0f, visual.MeasuredSize.Height);
    }

    [Fact]
    public void Visual_Arrange_ShouldSetBoundsOfCollapsedVisualToEmpty()
    {
        visual.Visibility = Visibility.Collapsed;

        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 200f));

        Assert.Equal(expected: 0f, visual.Bounds.Width);
        Assert.Equal(expected: 0f, visual.Bounds.Height);
    }

    [Fact]
    public void Visual_Arrange_HorizontalStretch_ShouldFillAvailableWidth()
    {
        visual.HorizontalAlignment = HorizontalAlignment.Stretch;

        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 200f));

        Assert.Equal(expected: 0f, visual.Bounds.X);
        Assert.Equal(expected: 200f, visual.Bounds.Width);
    }

    [Fact]
    public void Visual_Arrange_Left_ShouldAlignToLeft()
    {
        visual.HorizontalAlignment = HorizontalAlignment.Left;

        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 200f));

        Assert.Equal(expected: 0f, visual.Bounds.X);
        Assert.Equal(expected: 1f, visual.Bounds.Width);
    }

    [Fact]
    public void Visual_Arrange_HorizontalCenter_ShouldCenterInAvailableSpace()
    {
        visual.HorizontalAlignment = HorizontalAlignment.Center;

        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 200f));

        Assert.Equal(expected: 99.5f, visual.Bounds.X);
        Assert.Equal(expected: 1f, visual.Bounds.Width);
    }

    [Fact]
    public void Visual_Arrange_Right_ShouldAlignToRight()
    {
        visual.HorizontalAlignment = HorizontalAlignment.Right;

        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 200f));

        Assert.Equal(expected: 199f, visual.Bounds.X);
        Assert.Equal(expected: 1f, visual.Bounds.Width);
    }

    [Fact]
    public void Visual_Arrange_ShouldCenterWithinMargins()
    {
        visual.HorizontalAlignment = HorizontalAlignment.Center;
        visual.Margin = new Thickness(left: 10f, top: 0f, right: 20f, bottom: 0f);

        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 200f));

        Assert.Equal(expected: 94.5f, visual.Bounds.X);
        Assert.Equal(expected: 1f, visual.Bounds.Width);
    }

    [Fact]
    public void Visual_Arrange_VerticalStretch_ShouldFillAvailableHeight()
    {
        visual.VerticalAlignment = VerticalAlignment.Stretch;

        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 200f));

        Assert.Equal(expected: 0f, visual.Bounds.Y);
        Assert.Equal(expected: 200f, visual.Bounds.Height);
    }

    [Fact]
    public void Visual_Arrange_Top_ShouldAlignToTop()
    {
        visual.VerticalAlignment = VerticalAlignment.Top;

        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 200f));

        Assert.Equal(expected: 0f, visual.Bounds.Y);
        Assert.Equal(expected: 1f, visual.Bounds.Height);
    }

    [Fact]
    public void Visual_Arrange_VerticalCenter_ShouldCenterInAvailableSpace()
    {
        visual.VerticalAlignment = VerticalAlignment.Center;

        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 200f));

        Assert.Equal(expected: 99.5f, visual.Bounds.Y);
        Assert.Equal(expected: 1f, visual.Bounds.Height);
    }

    [Fact]
    public void Visual_Arrange_Bottom_ShouldAlignToBottom()
    {
        visual.VerticalAlignment = VerticalAlignment.Bottom;

        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 200f));

        Assert.Equal(expected: 199f, visual.Bounds.Y);
        Assert.Equal(expected: 1f, visual.Bounds.Height);
    }

    [Fact]
    public void Visual_Arrange_ShouldCenterOnBothAxesWhenRequested()
    {
        visual.HorizontalAlignment = HorizontalAlignment.Center;
        visual.VerticalAlignment = VerticalAlignment.Center;
        visual.MinimumWidth = 40f;
        visual.MinimumHeight = 20f;

        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 100f));

        Assert.Equal(expected: 80f, visual.Bounds.X);
        Assert.Equal(expected: 40f, visual.Bounds.Y);
        Assert.Equal(expected: 40f, visual.Bounds.Width);
        Assert.Equal(expected: 20f, visual.Bounds.Height);
    }

    [Fact]
    public void Visual_Arrange_ShouldPositionAtBottomRightWhenRequested()
    {
        visual.HorizontalAlignment = HorizontalAlignment.Right;
        visual.VerticalAlignment = VerticalAlignment.Bottom;
        visual.MinimumWidth = 40f;
        visual.MinimumHeight = 20f;

        visual.Measure(new Size(Width: 200f, Height: 100f));
        visual.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 200f, Height: 100f));

        Assert.Equal(expected: 160f, visual.Bounds.X);
        Assert.Equal(expected: 80f, visual.Bounds.Y);
        Assert.Equal(expected: 40f, visual.Bounds.Width);
        Assert.Equal(expected: 20f, visual.Bounds.Height);
    }

    [Fact]
    public void Visual_LocalPointToRoot_ShouldAddOffset()
    {
        MockVisual child = new() {Margin = new Thickness(uniform: 5f)};
        visual.SetChild(child);

        visual.Arrange(new Rectangle(X: 10f, Y: 20f, Width: 200f, Height: 200f));

        Point rootPoint = child.LocalPointToRoot(new Point(X: 0f, Y: 0f));

        Assert.Equal(expected: 15f, rootPoint.X);
        Assert.Equal(expected: 25f, rootPoint.Y);
    }

    [Fact]
    public void Visual_RootPointToLocal_ShouldSubtractOffset()
    {
        MockVisual child = new() {Margin = new Thickness(uniform: 5f)};
        visual.SetChild(child);

        visual.Arrange(new Rectangle(X: 10f, Y: 20f, Width: 200f, Height: 200f));

        Point localPoint = child.RootPointToLocal(new Point(X: 15f, Y: 25f));

        Assert.Equal(expected: 0f, localPoint.X);
        Assert.Equal(expected: 0f, localPoint.Y);
    }

    [Fact]
    public void Visual_GetChildAfter_ShouldReturnNullWhenPassedVisualIsNotAChild()
    {
        visual.CreateWideChildHierarchy(width: 3);

        MockVisual other = new();

        Assert.Null(visual.GetChildAfter(other));
    }

    [Fact]
    public void Visual_InsertChild_ShouldPlaceChildAtIndex()
    {
        MockVisual first = new();
        MockVisual second = new();
        MockVisual inserted = new();

        visual.AddChild(first);
        visual.AddChild(second);
        visual.InsertChild(index: 1, inserted);

        Assert.Equal([first, inserted, second], visual.Children);
        Assert.Same(visual, inserted.Parent);
    }

    [Fact]
    public void Visual_InsertChild_ShouldKeepChildInPreviousParentWhenIndexIsOutOfRange()
    {
        MockVisual previousParent = new();
        MockVisual child = new();

        previousParent.AddChild(child);

        Assert.Throws<ArgumentOutOfRangeException>(() => visual.InsertChild(index: 5, child));
        Assert.Same(previousParent, child.Parent);
        Assert.Contains(child, previousParent.Children);
    }

    [Fact]
    public void Visual_ReplaceChild_ShouldPlaceNewChildAtPositionOfOldChild()
    {
        MockVisual first = new();
        MockVisual old = new();
        MockVisual last = new();
        MockVisual replacement = new();

        visual.AddChild(first);
        visual.AddChild(old);
        visual.AddChild(last);
        visual.ReplaceChild(old, replacement);

        Assert.Equal([first, replacement, last], visual.Children);
        Assert.Same(visual, replacement.Parent);
        Assert.Null(old.Parent);
    }

    [Fact]
    public void Visual_GetChildAfter_ShouldReturnNullIfThereIsOnlyOneChild()
    {
        MockVisual child = new();
        visual.AddChild(child);

        Assert.Null(visual.GetChildAfter(child));
    }

    [Fact]
    public void Visual_GetChildAfter_ShouldReturnNextChild()
    {
        MockVisual first = new();
        MockVisual second = new();

        visual.AddChild(first);
        visual.AddChild(second);

        Assert.Same(second, visual.GetChildAfter(first));
    }

    [Fact]
    public void Visual_GetChildBefore_ShouldReturnNullWhenPassedVisualIsNotAChild()
    {
        visual.CreateWideChildHierarchy(width: 3);

        MockVisual other = new();

        Assert.Null(visual.GetChildBefore(other));
    }

    [Fact]
    public void Visual_GetChildBefore_ShouldReturnNullIfThereIsOnlyOneChild()
    {
        MockVisual child = new();
        visual.AddChild(child);

        Assert.Null(visual.GetChildBefore(child));
    }

    [Fact]
    public void Visual_GetChildBefore_ShouldReturnPreviousChild()
    {
        MockVisual first = new();
        MockVisual second = new();

        visual.AddChild(first);
        visual.AddChild(second);

        Assert.Same(first, visual.GetChildBefore(second));
    }
}
