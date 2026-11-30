// <copyright file="InputForwardToBindingAdapterTests.cs" company="VoxelGame">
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
using NSubstitute;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Input;
using VoxelGame.GUI.Utilities;
using Xunit;

namespace VoxelGame.GUI.Tests.Input;

[TestSubject(typeof(InputForwardToBindingAdapter))]
public class InputForwardToBindingAdapterTests
{
    private readonly IInputReceiver receiver;
    private readonly InputForwardToBindingAdapter adapter;

    public InputForwardToBindingAdapterTests()
    {
        receiver = Substitute.For<IInputReceiver>();
        adapter = new InputForwardToBindingAdapter(Binding.Constant<IInputReceiver?>(receiver));
    }

    [Fact]
    public void InputForwardToBindingAdapter_ReceiveKeyEvent_ShouldForwardEventToReceiver()
    {
        receiver.ReceiveKeyEvent(Key.A, isDown: true, isRepeat: false, ModifierKeys.None).Returns(true);

        Boolean handled = adapter.ReceiveKeyEvent(Key.A, isDown: true, isRepeat: false, ModifierKeys.None);

        Assert.True(handled);
        receiver.Received().ReceiveKeyEvent(Key.A, isDown: true, isRepeat: false, ModifierKeys.None);
    }

    [Fact]
    public void InputForwardToBindingAdapter_ReceiveTextEvent_ShouldForwardEventToReceiver()
    {
        receiver.ReceiveTextEvent(text: "Hello").Returns(true);

        Boolean handled = adapter.ReceiveTextEvent(text: "Hello");

        Assert.True(handled);
        receiver.Received().ReceiveTextEvent(text: "Hello");
    }

    [Fact]
    public void InputForwardToBindingAdapter_ReceivePointerButtonEvent_ShouldForwardEventToReceiver()
    {
        receiver.ReceivePointerButtonEvent(new Point(X: 12, Y: 13), PointerButton.Left, isDown: true, ModifierKeys.None).Returns(true);

        Boolean handled = adapter.ReceivePointerButtonEvent(new Point(X: 12, Y: 13), PointerButton.Left, isDown: true, ModifierKeys.None);

        Assert.True(handled);
        receiver.Received().ReceivePointerButtonEvent(new Point(X: 12, Y: 13), PointerButton.Left, isDown: true, ModifierKeys.None);
    }

    [Fact]
    public void InputForwardToBindingAdapter_ReceivePointerMoveEvent_ShouldForwardEventToReceiver()
    {
        receiver.ReceivePointerMoveEvent(new Point(X: 14, Y: 15), deltaX: 1, deltaY: 2).Returns(true);

        Boolean handled = adapter.ReceivePointerMoveEvent(new Point(X: 14, Y: 15), deltaX: 1, deltaY: 2);

        Assert.True(handled);
        receiver.Received().ReceivePointerMoveEvent(new Point(X: 14, Y: 15), deltaX: 1, deltaY: 2);
    }

    [Fact]
    public void InputForwardToBindingAdapter_ReceiveScrollEvent_ShouldForwardEventToReceiver()
    {
        receiver.ReceiveScrollEvent(new Point(X: 16, Y: 17), deltaX: 3, deltaY: 4).Returns(true);

        Boolean handled = adapter.ReceiveScrollEvent(new Point(X: 16, Y: 17), deltaX: 3, deltaY: 4);

        Assert.True(handled);
        receiver.Received().ReceiveScrollEvent(new Point(X: 16, Y: 17), deltaX: 3, deltaY: 4);
    }
}
