// <copyright file="FocusTests.cs" company="VoxelGame">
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
using VoxelGame.GUI.Controls.Templates;
using VoxelGame.GUI.Input;
using VoxelGame.GUI.Tests.Controls;
using VoxelGame.GUI.Tests.Rendering;
using VoxelGame.GUI.Tests.Utilities;
using VoxelGame.GUI.Tests.Visuals;
using VoxelGame.GUI.Themes;
using VoxelGame.GUI.Utilities;
using Xunit;

namespace VoxelGame.GUI.Tests.Input;

[TestSubject(typeof(Focus))]
public sealed class FocusTests : IDisposable
{
    private readonly EventObserver observer = new();
    private readonly Focus focus;

    private readonly Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());

    public FocusTests()
    {
        focus = new Focus((_, _) => observer.OnAction());
    }

    public void Dispose()
    {
        canvas.Dispose();
    }

    [Fact]
    public void Focus_Set_ShouldReplaceFocusedVisual()
    {
        MockVisual first = new();
        MockVisual second = new();

        focus.Set(first);
        focus.Set(second);

        Assert.Same(second, focus.GetFocused());
        Assert.Equal(expected: 2, observer.InvocationCount);
    }

    [Fact]
    public void Focus_Unset_ShouldClearFocusedVisual()
    {
        MockVisual visual = new();

        focus.Set(visual);
        observer.Reset();

        focus.Unset(visual);

        Assert.Null(focus.GetFocused());
        Assert.Equal(expected: 1, observer.InvocationCount);
    }

    [Fact]
    public void Focus_Unset_ShouldNotClearWhenPassedVisualIsNotFocused()
    {
        MockVisual focused = new();
        MockVisual other = new();

        focus.Set(focused);
        observer.Reset();

        focus.Unset(other);

        Assert.Same(focused, focus.GetFocused());
        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void Focus_Clear_ShouldClearFocusedVisual()
    {
        MockVisual visual = new();

        focus.Set(visual);
        observer.Reset();

        focus.Clear();

        Assert.Null(focus.GetFocused());
        Assert.Equal(expected: 1, observer.InvocationCount);
    }

    [Fact]
    public void Focus_Set_ShouldFocusVisualizationOfFocusedControl()
    {
        MockControl control = new();
        canvas.Child = control;

        focus.Set(control);

        Assert.Same(control.Visualization, focus.GetFocused());
    }

    [Fact]
    public void Focus_Set_ShouldNotFocusHiddenControl()
    {
        MockControl control = new();
        canvas.Child = control;

        control.Visibility = Visibility.Hidden;

        focus.Set(control);

        Assert.Null(focus.GetFocused());
    }

    [Fact]
    public void Focus_Set_ShouldNotFocusDisabledControl()
    {
        MockControl control = new();
        canvas.Child = control;

        control.Enablement = Enablement.Disabled;

        focus.Set(control);

        Assert.Null(focus.GetFocused());
    }

    [Fact]
    public void Focus_Set_ShouldNotFocusHiddenVisual()
    {
        MockVisual visual = new()
        {
            Visibility = Visibility.Hidden
        };

        focus.Set(visual);

        Assert.Null(focus.GetFocused());
    }

    [Fact]
    public void Focus_Set_ShouldNotFocusDisabledVisual()
    {
        MockVisual visual = new()
        {
            Enablement = Enablement.Disabled
        };

        focus.Set(visual);

        Assert.Null(focus.GetFocused());
    }

    [Fact]
    public void Focus_Unset_ShouldClearFocusedControl()
    {
        MockControl control = new();
        canvas.Child = control;

        focus.Set(control);
        focus.Unset(control);

        Assert.Null(focus.GetFocused());
    }

    [Fact]
    public void Focus_Unset_ShouldNotClearWhenControlIsNotFocused()
    {
        MockControl focused = new();
        MockControl other = new();

        canvas.Child = focused;

        focus.Set(focused);
        focus.Unset(other);

        Assert.NotNull(focus.GetFocused());
        Assert.Same(focused.Visualization, focus.GetFocused());
    }

    [Fact]
    public void Focus_Clear_ShouldNotInvokeCallbackIfNothingIsFocused()
    {
        focus.Clear();

        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void Focus_ShouldInvokeCallbackWhenVisualizationOfFocusedControlChanges()
    {
        MockControl control = new();
        canvas.Child = control;

        focus.Set(control);
        observer.Reset();

        control.Template = ControlTemplate.Create<MockControl>(_ => new MockVisual());

        Assert.True(observer.InvocationCount >= 1);
        Assert.Same(control.Visualization, focus.GetFocused());
    }

    [Fact]
    public void Focus_ShouldBeClearedWhenControlIsHidden()
    {
        MockControl control = new();
        canvas.Child = control;

        focus.Set(control);

        Assert.NotNull(focus.GetFocused());

        control.Visibility = Visibility.Hidden;

        Assert.Null(focus.GetFocused());
    }

    [Fact]
    public void Focus_ShouldBeClearedWhenVisualIsHidden()
    {
        MockControl control = new();
        canvas.Child = control;

        focus.Set(control);

        Assert.NotNull(focus.GetFocused());

        control.Visualization!.Visibility = Visibility.Hidden;

        Assert.Null(focus.GetFocused());
    }

    [Fact]
    public void Focus_ShouldBeClearedWhenParentIsExcluded()
    {
        MockVisual parent = new();
        MockVisual child = new();
        parent.AddChild(child);

        focus.Set(child);
        parent.Exclude();

        Assert.Null(focus.GetFocused());

        focus.Set(child);

        Assert.Null(focus.GetFocused());

        parent.Arrange(new Rectangle(X: 0f, Y: 0f, Width: 10f, Height: 10f));
        focus.Set(child);

        Assert.Same(child, focus.GetFocused());
    }

    [Fact]
    public void Focus_ShouldBeClearedWhenControlIsDisabled()
    {
        MockControl control = new();
        canvas.Child = control;

        focus.Set(control);

        Assert.NotNull(focus.GetFocused());

        control.Enablement = Enablement.Disabled;

        Assert.Null(focus.GetFocused());
    }

    [Fact]
    public void Focus_ShouldBeClearedWhenVisualIsDisabled()
    {
        MockControl control = new();
        canvas.Child = control;

        focus.Set(control);

        Assert.NotNull(focus.GetFocused());

        control.Visualization!.Enablement = Enablement.Disabled;

        Assert.Null(focus.GetFocused());
    }
}
