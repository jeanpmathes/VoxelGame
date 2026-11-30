// <copyright file="BorderTests.cs" company="VoxelGame">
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

using JetBrains.Annotations;
using VoxelGame.GUI.Controls.Templates;
using VoxelGame.GUI.Drawing.Brushes;
using VoxelGame.GUI.Tests.Controls;
using VoxelGame.GUI.Themes;
using VoxelGame.GUI.Utilities;
using VoxelGame.GUI.Visuals;
using Xunit;

namespace VoxelGame.GUI.Tests.Visuals;

[TestSubject(typeof(Border))]
public class BorderTests() : VisualTestBase<Border>(() => new Border())
{
    [Fact]
    public void Border_Measure_NoChild_ShouldIncludeBorderWidth()
    {
        Border border = new() {BorderWidth = new Width(5f)};

        border.Measure(new Size(Width: 200f, Height: 200f));

        Assert.Equal(expected: 10f, border.MeasuredSize.Width);
        Assert.Equal(expected: 10f, border.MeasuredSize.Height);
    }

    [Fact]
    public void Border_Measure_WithChild_ShouldIncludeChildBorderWidthAndPadding()
    {
        MockVisual child = new() {MinimumWidth = 40f, MinimumHeight = 20f};

        Border border = new()
        {
            BorderWidth = new Width(5f),
            Padding = new Thickness(left: 2f, top: 3f, right: 4f, bottom: 5f),
            Child = child
        };

        border.Measure(new Size(Width: 200f, Height: 200f));

        Assert.Equal(expected: 56f, border.MeasuredSize.Width);
        Assert.Equal(expected: 38f, border.MeasuredSize.Height);
    }

    [Fact]
    public void Border_Arrange_ShouldInsetChildByBorderWidthAndPadding()
    {
        MockVisual child = new();

        Border border = new()
        {
            BorderWidth = new Width(5f),
            Padding = new Thickness(left: 2f, top: 3f, right: 4f, bottom: 5f),
            Child = child
        };

        border.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 100f, Height: 80f));

        Assert.Equal(new Rectangle(X: 7f, Y: 8f, Width: 84f, Height: 62f), child.Bounds);
    }

    [Fact]
    public void Border_Arrange_ShouldNotArrangeChildWhenInnerAreaIsEmpty()
    {
        MockVisual child = new();

        Border border = new()
        {
            BorderWidth = new Width(20f),
            Child = child
        };

        border.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 30f, Height: 30f));

        Assert.Equal(expected: 0, child.ArrangeCalls);
    }

    [Fact]
    public void Border_BorderWidth_ShouldInvalidateMeasureWhenChanged()
    {
        Border border = new() {BorderWidth = new Width(2f)};
        Size available = new(Width: 200f, Height: 200f);

        border.Measure(available);
        Assert.Equal(new Size(Width: 4f, Height: 4f), border.MeasuredSize);

        border.BorderWidth = new Width(6f);

        border.Measure(available);
        Assert.Equal(new Size(Width: 12f, Height: 12f), border.MeasuredSize);
    }

    [Fact]
    public void Border_BorderBrush_ShouldFallBackToDefaultForegroundWhenUnattached()
    {
        Border border = new();

        Assert.Equal(Defaults.ForegroundBrush, border.BorderBrush.Value);
    }

    [Fact]
    public void Border_BorderBrush_ShouldFollowTemplateOwnerForeground()
    {
        Border border = new();

        MockControl control = new()
        {
            Foreground = Brush.Black,
            Template = ControlTemplate.Create<MockControl>(_ => border)
        };

        canvas.Child = control;

        Assert.Equal(Brush.Black, border.BorderBrush.Value);

        control.Foreground = Brush.White;

        Assert.Equal(Brush.White, border.BorderBrush.Value);
    }
}
