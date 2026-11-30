// <copyright file="InputRootTests.cs" company="VoxelGame">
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
using VoxelGame.GUI.Controls;
using VoxelGame.GUI.Input;
using VoxelGame.GUI.Tests.Controls;
using VoxelGame.GUI.Tests.Rendering;
using VoxelGame.GUI.Tests.Utilities;
using VoxelGame.GUI.Tests.Visuals;
using VoxelGame.GUI.Themes;
using VoxelGame.GUI.Utilities;
using Xunit;

namespace VoxelGame.GUI.Tests.Input;

[TestSubject(typeof(InputRoot))]
public sealed class InputRootTests : IDisposable
{
    private readonly Canvas canvas;
    private readonly MockVisual visual;

    private readonly EventObserver observer = new();

    public InputRootTests()
    {
        canvas = Canvas.Create(new MockRenderer(), new Theme());

        MockControl control = new();
        canvas.Child = control;

        canvas.SetRenderingSize(new Size(Width: 500, Height: 500));

        visual = (control.Visualization as MockVisual)!;
    }

    public void Dispose()
    {
        canvas.Dispose();
    }

    [Fact]
    public void InputRoot_ShouldDeliverPressToVisualWhoseBoundsContainPosition()
    {
        visual.OnInputHandler = observer.OnAction;

        canvas.Press(new Point(X: 100f, Y: 100f));

        Assert.IsType<PointerButtonEvent>(observer.LastArgs);
    }

    [Fact]
    public void InputRoot_ShouldNotDeliverPressToHiddenVisual()
    {
        visual.OnInputHandler = observer.OnAction;
        visual.Visibility = Visibility.Hidden;

        canvas.Press(new Point(X: 100f, Y: 100f));

        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void InputRoot_ShouldNotDeliverPressToDisabledVisual()
    {
        visual.OnInputHandler = observer.OnAction;
        visual.Enablement = Enablement.Disabled;

        canvas.Press(new Point(X: 100f, Y: 100f));

        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void InputRoot_ReceivePointerButtonEvent_ShouldNotDeliverPressOutOfBounds()
    {
        visual.OnInputHandler = observer.OnAction;

        Boolean handled = canvas.Input!.ReceivePointerButtonEvent(new Point(X: -10f, Y: -10f),
            PointerButton.Left,
            isDown: true,
            ModifierKeys.None);

        Assert.False(handled);
        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void InputRoot_ShouldFirstTunnelThenBubbleInputEvents()
    {
        List<String> order = [];

        visual.OnInputPreviewHandler = _ => order.Add("tunnel");
        visual.OnInputHandler = _ => order.Add("bubble");

        canvas.Context.KeyboardFocus.Set(visual);
        canvas.EnterText("Hello World.");

        Assert.Equal(["tunnel", "bubble"], order);
    }

    [Fact]
    public void InputRoot_ShouldFirstTunnelThenBubbleInputEventsInDeepHierarchy()
    {
        List<String> order = [];

        visual.OnInputPreviewHandler = _ => order.Add("tunnel0");
        visual.OnInputHandler = _ => order.Add("bubble0");

        visual.CreateDeepChildHierarchy(depth: 3,
            (child, depth) =>
            {
                child.OnInputPreviewHandler = _ => order.Add($"tunnel{depth + 1}");
                child.OnInputHandler = _ => order.Add($"bubble{depth + 1}");
            });

        canvas.Press(new Point(X: 100f, Y: 100f));

        Assert.Equal(["tunnel0", "tunnel1", "tunnel2", "tunnel3", "bubble3", "bubble2", "bubble1", "bubble0"], order);
    }

    [Fact]
    public void InputRoot_ShouldNotBubbleInputEventsIfTheyAreHandled()
    {
        visual.OnInputPreviewHandler = e => e.Handled = true;
        visual.OnInputHandler = observer.OnAction;

        canvas.Render();

        Boolean handled = canvas.Input!.ReceivePointerButtonEvent(new Point(X: 100f, Y: 100f),
            PointerButton.Left,
            isDown: true,
            ModifierKeys.None);

        Assert.True(handled);
        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void InputRoot_ShouldDeliverPointerMoveToVisualWhoseBoundsContainPosition()
    {
        visual.OnInputHandler = observer.OnAction;

        canvas.MovePointerTo(new Point(X: 100f, Y: 100f));

        Assert.IsType<PointerMoveEvent>(observer.LastArgs);
    }

    [Fact]
    public void InputRoot_ShouldNotDeliverPointerMoveToHiddenVisual()
    {
        visual.OnInputHandler = observer.OnAction;
        visual.Visibility = Visibility.Hidden;

        canvas.MovePointerTo(new Point(X: 100f, Y: 100f));

        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void InputRoot_ShouldNotDeliverPointerMoveToDisabledVisual()
    {
        visual.OnInputHandler = observer.OnAction;
        visual.Enablement = Enablement.Disabled;

        canvas.MovePointerTo(new Point(X: 100f, Y: 100f));

        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void InputRoot_ReceivePointerMoveEvent_ShouldNotDeliverEventOutOfBounds()
    {
        visual.OnInputHandler = observer.OnAction;

        Boolean handled = canvas.Input!.ReceivePointerMoveEvent(new Point(X: -10f, Y: -10f), deltaX: 0, deltaY: 0);

        Assert.False(handled);
        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void InputRoot_ShouldDeliverReleaseToVisualWhoseBoundsContainPosition()
    {
        visual.OnInputHandler = observer.OnAction;

        canvas.Release(new Point(X: 100f, Y: 100f));

        Assert.IsType<PointerButtonEvent>(observer.LastArgs);
    }

    [Fact]
    public void InputRoot_ShouldNotDeliverReleaseToHiddenVisual()
    {
        visual.OnInputHandler = observer.OnAction;
        visual.Visibility = Visibility.Hidden;

        canvas.Release(new Point(X: 100f, Y: 100f));

        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void InputRoot_ShouldNotDeliverReleaseToDisabledVisual()
    {
        visual.OnInputHandler = observer.OnAction;
        visual.Enablement = Enablement.Disabled;

        canvas.Release(new Point(X: 100f, Y: 100f));

        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void InputRoot_ReceivePointerButtonEvent_ShouldNotDeliverReleaseOutOfBounds()
    {
        visual.OnInputHandler = observer.OnAction;

        Boolean handled = canvas.Input!.ReceivePointerButtonEvent(new Point(X: -10f, Y: -10f),
            PointerButton.Left,
            isDown: false,
            ModifierKeys.None);

        Assert.False(handled);
        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void InputRoot_ShouldDeliverScrollToVisualWhoseBoundsContainPosition()
    {
        visual.OnInputHandler = observer.OnAction;

        canvas.Scroll(new Point(X: 100f, Y: 100f), deltaX: 1.0f, deltaY: 1.0f);

        Assert.IsType<ScrollEvent>(observer.LastArgs);
    }

    [Fact]
    public void InputRoot_ShouldNotDeliverKeyWhenNoVisualHasKeyboardFocus()
    {
        visual.OnInputHandler = observer.OnAction;

        canvas.PressKey(Key.A);

        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void InputRoot_ShouldNotDeliverTextWhenNoVisualHasKeyboardFocus()
    {
        visual.OnInputHandler = observer.OnAction;

        canvas.EnterText("hello");

        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void InputRoot_HandlePointerFocusLost_ShouldClearPointerFocusAndKeepKeyboardFocus()
    {
        InputRoot input = canvas.Input!;

        input.KeyboardFocus.Set(visual);
        input.PointerFocus.Set(visual);

        input.HandlePointerFocusLost();

        Assert.Same(visual, input.KeyboardFocus.GetFocused());
        Assert.Null(input.PointerFocus.GetFocused());
        Assert.True(visual.IsKeyboardFocused);
        Assert.False(visual.IsPointerFocused);
    }

    [Fact]
    public void InputRoot_ReceiveKeyEvent_ShouldNotThrowOnTabWhenNoVisualIsNavigable()
    {
        Boolean handled = canvas.Input!.ReceiveKeyEvent(Key.Tab, isDown: true, isRepeat: false, ModifierKeys.None);

        Assert.False(handled);
        Assert.NotNull(canvas.Input);
        Assert.Null(canvas.Input?.KeyboardFocus.GetFocused());
    }

    [Fact]
    public void InputRoot_ShouldNotThrowOnShiftTabWhenNoVisualIsNavigable()
    {
        canvas.PressKey(Key.Tab, ModifierKeys.Shift);

        Assert.NotNull(canvas.Input);
        Assert.Null(canvas.Input?.KeyboardFocus.GetFocused());
    }

    [Fact]
    public void InputRoot_ReceiveKeyEvent_ShouldFocusSingleNavigableVisualOnTab()
    {
        visual.IsNavigable = true;

        Boolean handled = canvas.Input!.ReceiveKeyEvent(Key.Tab, isDown: true, isRepeat: false, ModifierKeys.None);

        Assert.True(handled);
        Assert.Same(visual, canvas.Input?.KeyboardFocus.GetFocused());
    }

    [Fact]
    public void InputRoot_ShouldMoveFocusForwardOnTabAndBackwardOnShiftTab()
    {
        // ┌──────┐               
        // │0     │               
        // └┬────┬┘               
        // ┌▽──┐┌▽─────────────┐  
        // │1.1││1.2           │  
        // └┬──┘└────────┬────┬┘  
        // ┌▽──────────┐┌▽──┐┌▽──┐
        // │2          ││4.1││4.2│
        // └┬────┬────┬┘└───┘└───┘
        // ┌▽──┐┌▽──┐┌▽──┐        
        // │3.1││3.2││3.3│        
        // └───┘└───┘└───┘        

        MockVisual visual0 = CreateVisual(nameof(visual0));
        visual.AddChildVisual(visual0);

        MockVisual visual1P1 = CreateVisual(nameof(visual1P1));
        visual0.AddChildVisual(visual1P1);

        MockVisual visual1P2 = CreateVisual(nameof(visual1P2));
        visual0.AddChildVisual(visual1P2);

        MockVisual visual2 = CreateVisual(nameof(visual2));
        visual.AddChildVisual(visual2);

        MockVisual visual3P1 = CreateVisual(nameof(visual3P1));
        visual2.AddChildVisual(visual3P1);

        MockVisual visual3P2 = CreateVisual(nameof(visual3P2));
        visual2.AddChildVisual(visual3P2);

        MockVisual visual3P3 = CreateVisual(nameof(visual3P3));
        visual2.AddChildVisual(visual3P3);

        MockVisual visual4P1 = CreateVisual(nameof(visual4P1));
        visual.AddChildVisual(visual4P1);

        MockVisual visual4P2 = CreateVisual(nameof(visual4P2));
        visual.AddChildVisual(visual4P2);

        List<MockVisual> expectedOrder = [visual0, visual1P1, visual1P2, visual2, visual3P1, visual3P2, visual3P3, visual4P1, visual4P2, visual0];

        foreach (MockVisual expectedFocused in expectedOrder)
        {
            canvas.PressKey(Key.Tab);

            Assert.Same(expectedFocused, canvas.Input?.KeyboardFocus.GetFocused());
            Assert.True(expectedFocused.IsKeyboardFocused);

            AssertNotKeyboardFocused(except: expectedFocused);
        }

        expectedOrder.Reverse();
        expectedOrder.RemoveAt(0);
        expectedOrder.Add(visual4P2);

        canvas.Input?.KeyboardFocus.Clear();

        foreach (MockVisual expectedFocused in expectedOrder)
        {
            canvas.PressKey(Key.Tab, ModifierKeys.Shift);

            Assert.Same(expectedFocused, canvas.Input?.KeyboardFocus.GetFocused());
            Assert.True(expectedFocused.IsKeyboardFocused);

            AssertNotKeyboardFocused(except: expectedFocused);
        }

        MockVisual CreateVisual(String tag)
        {
            return new MockVisual(tag) {IsNavigable = true};
        }

        void AssertNotKeyboardFocused(MockVisual except)
        {
            foreach (MockVisual navigableVisual in expectedOrder)
            {
                if (navigableVisual != except)
                    Assert.False(navigableVisual.IsKeyboardFocused);
            }
        }
    }

    [Fact]
    public void InputRoot_ShouldSkipCollapsedVisualsOnTabAndShiftTab()
    {
        List<MockVisual> children = [];

        visual.CreateWideChildHierarchy(width: 3,
            (child, index) =>
            {
                child.IsNavigable = true;

                if (index == 1)
                    child.Visibility = Visibility.Collapsed;

                children.Add(child);
            });

        canvas.PressKey(Key.Tab);
        canvas.PressKey(Key.Tab);

        Assert.Same(children[2], canvas.Input?.KeyboardFocus.GetFocused());

        canvas.PressKey(Key.Tab, ModifierKeys.Shift);

        Assert.Same(children[0], canvas.Input?.KeyboardFocus.GetFocused());
    }

    [Fact]
    public void InputRoot_ShouldSkipDisabledVisualsOnTabAndShiftTab()
    {
        List<MockVisual> children = [];

        visual.CreateWideChildHierarchy(width: 3,
            (child, index) =>
            {
                child.IsNavigable = true;

                if (index == 1)
                    child.Enablement = Enablement.Disabled;

                children.Add(child);
            });

        canvas.PressKey(Key.Tab);
        canvas.PressKey(Key.Tab);

        Assert.Same(children[2], canvas.Input?.KeyboardFocus.GetFocused());

        canvas.PressKey(Key.Tab, ModifierKeys.Shift);

        Assert.Same(children[0], canvas.Input?.KeyboardFocus.GetFocused());
    }
}
