// <copyright file="ControlTests.cs" company="VoxelGame">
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
using VoxelGame.GUI.Styles;
using VoxelGame.GUI.Tests.Bindings;
using VoxelGame.GUI.Tests.Input;
using VoxelGame.GUI.Tests.Rendering;
using VoxelGame.GUI.Tests.Utilities;
using VoxelGame.GUI.Tests.Visuals;
using VoxelGame.GUI.Themes;
using VoxelGame.GUI.Utilities;
using Xunit;

namespace VoxelGame.GUI.Tests.Controls;

[TestSubject(typeof(Control))]
public class ControlTests
{
    [Fact]
    public void Control_ShouldApplyContextStyleWhenVisualized()
    {
        ThemeBuilder builder = new();
        builder.AddStyle<Border>("", s => s.Set(static c => c.MinimumWidth, value: 25f));

        using Canvas canvas = Canvas.Create(new MockRenderer(), builder.BuildTheme());
        Border border = new();

        canvas.Child = border;

        Assert.Equal(expected: 25f, border.MinimumWidth.Value);
    }

    [Fact]
    public void Control_Style_ShouldApplyLocalStyleAfterContextStyle()
    {
        ThemeBuilder builder = new();
        builder.AddStyle<Border>("", s => s.Set(static c => c.MinimumWidth, value: 50f));

        using Canvas canvas = Canvas.Create(new MockRenderer(), builder.BuildTheme());

        Border border = new()
        {
            Style = Styling.Create<Border>("", s => s.Set(static c => c.MinimumWidth, value: 10f))
        };

        canvas.Child = border;

        Assert.Equal(expected: 10f, border.MinimumWidth.Value);
    }

    [Fact]
    public void Control_Style_ShouldPreferSetterOfLocalStyleOverTriggerOfContextStyle()
    {
        ThemeBuilder builder = new();
        builder.AddStyle<Border>("", s => s.Trigger(static _ => true, static c => c.MinimumWidth, value: 50f));

        using Canvas canvas = Canvas.Create(new MockRenderer(), builder.BuildTheme());

        Border border = new()
        {
            Style = Styling.Create<Border>("", s => s.Set(static c => c.MinimumWidth, value: 10f))
        };

        canvas.Child = border;

        Assert.Equal(expected: 10f, border.MinimumWidth.Value);
    }

    [Fact]
    public void Control_ShouldGiveStyleOfDerivedTypePrecedenceOverStyleOfBaseType()
    {
        ThemeBuilder builder = new();
        builder.AddStyle<Border>("", s => s.Set(static c => c.MinimumWidth, value: 50f));
        builder.AddStyle<Control>("", s => s.Set(static c => c.MinimumWidth, value: 25f));

        using Canvas canvas = Canvas.Create(new MockRenderer(), builder.BuildTheme());
        Border border = new();

        canvas.Child = border;

        Assert.Equal(expected: 50f, border.MinimumWidth.Value);
    }

    [Fact]
    public void Control_ShouldApplyStyleOfNewContextWhenMovedToOtherCanvas()
    {
        ThemeBuilder firstBuilder = new();
        firstBuilder.AddStyle<Border>("", s => s.Set(static c => c.MinimumWidth, value: 25f));

        ThemeBuilder secondBuilder = new();
        secondBuilder.AddStyle<Border>("", s => s.Set(static c => c.MinimumWidth, value: 50f));

        using Canvas first = Canvas.Create(new MockRenderer(), firstBuilder.BuildTheme());
        using Canvas second = Canvas.Create(new MockRenderer(), secondBuilder.BuildTheme());

        Border border = new();

        first.Child = border;
        first.Child = null;
        second.Child = border;

        Assert.Equal(expected: 50f, border.MinimumWidth.Value);
    }

    [Fact]
    public void Control_Style_ShouldCallChangeHandlerWhenStyleIsReplaced()
    {
        Style<MockPropertyControl> first = Styling.Create<MockPropertyControl>("first", static s => s.Set(static c => c.Number, value: 1));
        Style<MockPropertyControl> second = Styling.Create<MockPropertyControl>("second", static s => s.Set(static c => c.Number, value: 2));

        using Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());
        MockPropertyControl control = new() {Style = first};

        canvas.Child = control;

        control.Style = second;

        Assert.Equal(expected: 2, control.Number.Value);
        Assert.Equal([(1, 2)], control.NumberChanges);
    }

    [Fact]
    public void Control_Style_ShouldCallChangeHandlerWhenReplacedStyleWasOnlyStyleOfProperty()
    {
        Style<MockPropertyControl> first = Styling.Create<MockPropertyControl>("first", static s => s.Set(static c => c.Number, value: 1));
        Style<MockPropertyControl> second = Styling.Create<MockPropertyControl>("second", static s => s.Set(static c => c.Clamped, value: 1));

        using Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());
        MockPropertyControl control = new() {Style = first};

        canvas.Child = control;

        control.Style = second;

        Assert.Equal(expected: 0, control.Number.Value);
        Assert.Equal([(1, 0)], control.NumberChanges);
    }

    [Fact]
    public void Control_ShouldApplyInterfaceStyleToEachClosedTypeOfGenericControl()
    {
        ThemeBuilder builder = new();
        builder.AddStyle<IButton>("", s => s.Set(static c => c.BorderWidth, new Width(3f)));

        using Canvas canvas = Canvas.Create(new MockRenderer(), builder.BuildTheme());

        Button<String> first = new();
        Button<Object> second = new();

        canvas.Child = first;

        Assert.Equal(new Width(3f), first.BorderWidth.Value);

        canvas.Child = second;

        Assert.Equal(new Width(3f), second.BorderWidth.Value);
    }

    [Fact]
    public void Control_Template_ShouldUpdateVisualizationWhenChanged()
    {
        using Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());

        MockControl control = new();

        EventObserver listener1 = new();
        EventObserver listener2 = new();

        control.Template = ControlTemplate.Create<MockControl>(_ =>
        {
            listener1.OnAction();
            return new MockVisual();
        });

        canvas.Child = control;

        control.Template = ControlTemplate.Create<MockControl>(_ =>
        {
            listener2.OnAction();
            return new MockVisual();
        });

        Assert.Equal(expected: 1, listener1.InvocationCount);
        Assert.Equal(expected: 1, listener2.InvocationCount);
    }

    [Fact]
    public void Control_Visibility_ShouldNotBeHigherThanParentVisibility()
    {
        using Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());

        MockControl child = new();
        canvas.Child = child;

        canvas.Visibility = Visibility.Hidden;

        Assert.Equal(Visibility.Hidden, child.Visibility.Value);
    }

    [Fact]
    public void Control_IsHovered_ShouldBeTrueWhenPointerIsOverControl()
    {
        using Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());

        MockControl control = new();
        canvas.Child = control;
        canvas.SetRenderingSize(new Size(Width: 500, Height: 500));

        canvas.MovePointerTo(control);

        Assert.True(control.IsHovered);

        canvas.MovePointerTo(new Point(X: -10f, Y: -10f));

        Assert.False(control.IsHovered);
    }

    [Fact]
    public void Control_IsHovered_ShouldBeTrueWhenCreatedUnderPointer()
    {
        using Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());
        canvas.SetRenderingSize(new Size(Width: 500, Height: 500));

        canvas.MovePointerTo(new Point(X: 100f, Y: 100f));

        MockControl control = new();
        canvas.Child = control;

        canvas.Render();

        Assert.True(control.IsHovered);
    }

    [Fact]
    public void Control_IsHovered_ShouldBeTrueWhenDisabledControlIsUnderPointer()
    {
        using Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());

        MockControl control = new() {Enablement = Enablement.Disabled};
        canvas.Child = control;
        canvas.SetRenderingSize(new Size(Width: 500, Height: 500));

        canvas.MovePointerTo(control);

        Assert.True(control.IsHovered);
    }

    [Fact]
    public void Control_IsHovered_ShouldBeTrueWhenEnabledUnderPointer()
    {
        using Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());

        MockControl control = new() {Enablement = Enablement.Disabled};
        canvas.Child = control;
        canvas.SetRenderingSize(new Size(Width: 500, Height: 500));

        canvas.MovePointerTo(control);

        control.Enablement = Enablement.Enabled;
        canvas.Render();

        Assert.True(control.IsHovered);
    }

    [Fact]
    public void Control_Enablement_ShouldUpdateWhenValueReadByConstraintChanges()
    {
        using Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());
        MockConstrainedControl control = new();
        canvas.Child = control;

        Assert.Equal(Enablement.Enabled, control.Enablement.Value);

        control.IsBlocked = true;

        Assert.Equal(Enablement.Disabled, control.Enablement.Value);

        control.IsBlocked = false;

        Assert.Equal(Enablement.Enabled, control.Enablement.Value);
    }

    [Fact]
    public void Control_Enablement_ShouldApplyConstraintWhenLocalValueIsSet()
    {
        using Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());
        MockConstrainedControl control = new() {IsBlocked = true};
        canvas.Child = control;

        control.Enablement = Enablement.Enabled;

        Assert.Equal(Enablement.Disabled, control.Enablement.Value);
    }

    [Fact]
    public void Control_Enablement_ShouldNotBeMoreEnabledThanParent()
    {
        using Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());
        MockSingleChildControl parent = new();
        MockControl child = new();
        parent.Child = child;
        canvas.Child = parent;

        parent.Enablement = Enablement.Disabled;
        child.Enablement = Enablement.Enabled;

        Assert.Equal(Enablement.Disabled, child.Enablement.Value);
    }

    [Fact]
    public void Control_Template_ShouldShareDefaultTemplateBetweenControlsOfSameType()
    {
        MockControl first = new();
        MockControl second = new();

        Assert.Same(first.Template.Value, second.Template.Value);
    }
}
