// <copyright file="MultiChildControlTests.cs" company="VoxelGame">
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
using VoxelGame.GUI.Controls.Internals;
using VoxelGame.GUI.Tests.Utilities;
using VoxelGame.Toolkit.Observable;
using Xunit;

namespace VoxelGame.GUI.Tests.Controls;

[TestSubject(typeof(MultiChildControl<>))]
public class MultiChildControlTests
{
    [Fact]
    public void MultiChildControl_Children_ShouldBeEmptyByDefault()
    {
        MockMultiChildControl control = new();

        Assert.Empty(control.Children);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldBeAbleToContainMultipleChildren()
    {
        MockMultiChildControl control = new();
        MockControl firstChild = new();
        MockControl secondChild = new();

        control.Children.Add(firstChild);
        control.Children.Add(secondChild);

        Assert.Equal(expected: 2, control.Children.Count);
        Assert.Contains(firstChild, control.Children);
        Assert.Contains(secondChild, control.Children);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldSetParentOfAddedChild()
    {
        MockMultiChildControl control = new();
        MockControl child = new();

        control.Children.Add(child);

        Assert.Equal(control, child.Parent);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldUnsetParentOfRemovedChild()
    {
        MockMultiChildControl control = new();
        MockControl child = new();

        control.Children.Add(child);
        control.Children.Remove(child);

        Assert.Null(child.Parent);
        Assert.Empty(control.Children);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldRaiseChildAddedEvent()
    {
        MockMultiChildControl control = new();
        MockControl child = new();

        EventObserver observer = new();
        control.ChildAdded += observer.OnEvent;

        control.Children.Add(child);

        Assert.Equal(expected: 1, observer.InvocationCount);
        Assert.Same(child, (observer.LastArgs as ChildAddedEventArgs)?.Child);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldRaiseChildRemovedEvent()
    {
        MockMultiChildControl control = new();
        MockControl child = new();

        EventObserver observer = new();
        control.ChildRemoved += observer.OnEvent;

        control.Children.Add(child);
        control.Children.Remove(child);

        Assert.Equal(expected: 1, observer.InvocationCount);
        Assert.Same(child, (observer.LastArgs as ChildRemovedEventArgs)?.Child);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldReportIndexOfInsertedChild()
    {
        MockMultiChildControl control = new();
        MockControl inserted = new();

        control.Children.Add(new MockControl());
        control.Children.Add(new MockControl());

        EventObserver observer = new();
        control.ChildAdded += observer.OnEvent;

        control.Children.Insert(index: 1, inserted);

        Assert.Equal(expected: 1, (observer.LastArgs as ChildAddedEventArgs)?.Index);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldReportIndexOfRemovedChild()
    {
        MockMultiChildControl control = new();
        MockControl removed = new();

        control.Children.Add(new MockControl());
        control.Children.Add(removed);
        control.Children.Add(new MockControl());

        EventObserver observer = new();
        control.ChildRemoved += observer.OnEvent;

        control.Children.Remove(removed);

        Assert.Equal(expected: 1, (observer.LastArgs as ChildRemovedEventArgs)?.Index);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldReplaceAllChildrenWhenAssigned()
    {
        MockMultiChildControl control = new();
        MockControl oldChild = new();
        MockControl newChild1 = new();
        MockControl newChild2 = new();

        control.Children.Add(oldChild);
        control.Children = [newChild1, newChild2];

        Assert.Equal(expected: 2, control.Children.Count);
        Assert.Contains(newChild1, control.Children);
        Assert.Contains(newChild2, control.Children);
        Assert.Null(oldChild.Parent);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldBindToAssignedObservableList()
    {
        MockMultiChildControl control = new();

        MockControl child1 = new();
        MockControl child2 = new();

        ObservableList<Control> boundChildren = [child1];

        control.Children = boundChildren;
        boundChildren.Add(child2);

        Assert.Equal(expected: 2, control.Children.Count);
        Assert.Contains(child1, control.Children);
        Assert.Contains(child2, control.Children);

        boundChildren.Remove(child1);

        Assert.Single(control.Children);
        Assert.Contains(child2, control.Children);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldIgnoreAssignmentOfCurrentList()
    {
        MockMultiChildControl control = new();
        MockControl child = new();
        control.Children.Add(child);

        EventObserver observer = new();
        control.ChildAdded += observer.OnEvent;

        IList<Control> sameList = control.Children;
        control.Children = sameList;

        Assert.Equal(expected: 0, observer.InvocationCount);
        Assert.Contains(child, control.Children);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldCopyAssignedNormalListWithoutBindingToIt()
    {
        MockMultiChildControl control = new();
        MockControl child1 = new();
        MockControl child2 = new();
        MockControl child3 = new();

        List<Control> normalList = [child1, child2];
        control.Children = normalList;
        normalList.Add(child3);

        Assert.Equal(expected: 2, control.Children.Count);
        Assert.Contains(child1, control.Children);
        Assert.Contains(child2, control.Children);
        Assert.DoesNotContain(child3, control.Children);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldReparentChildAddedToNewParent()
    {
        MockMultiChildControl parent1 = new();
        MockMultiChildControl parent2 = new();
        MockControl child = new();

        parent1.Children.Add(child);
        parent2.Children.Add(child);

        Assert.Empty(parent1.Children);
        Assert.Single(parent2.Children);
        Assert.Equal(parent2, child.Parent);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldNotHaveAnEffectWhenAddingChildToItsParent()
    {
        MockMultiChildControl control = new();
        MockControl child = new();

        control.Children.Add(child);

        EventObserver observer = new();
        control.ChildAdded += observer.OnEvent;

        control.Children.Add(child);

        Assert.Equal(control, child.Parent);
        Assert.Equal(expected: 0, observer.InvocationCount);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldKeepPositionOfInsertedChild()
    {
        MockMultiChildControl control = new();
        MockControl first = new();
        MockControl second = new();
        MockControl inserted = new();

        control.Children.Add(first);
        control.Children.Add(second);
        control.Children.Insert(index: 1, inserted);

        Control baseControl = control;

        Assert.Equal([first, inserted, second], baseControl.Children);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldKeepPositionOfChildInsertedIntoBoundList()
    {
        MockMultiChildControl control = new();
        MockControl first = new();
        MockControl second = new();
        MockControl inserted = new();

        ObservableList<Control> boundChildren = [first, second];
        control.Children = boundChildren;

        boundChildren.Insert(index: 0, inserted);

        Control baseControl = control;

        Assert.Equal([inserted, first, second], baseControl.Children);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldKeepOrderWhenAddingChildToItsParentAgain()
    {
        MockMultiChildControl control = new();
        MockControl first = new();
        MockControl second = new();

        control.Children.Add(first);
        control.Children.Add(second);
        control.Children.Add(first);

        Control baseControl = control;

        Assert.Equal([first, second], control.Children);
        Assert.Equal([first, second], baseControl.Children);
    }

    [Fact]
    public void MultiChildControl_Children_ShouldThrowWhenAssignedListContainsChildTwice()
    {
        MockMultiChildControl control = new();
        MockControl existing = new();
        MockControl duplicate = new();

        control.Children.Add(existing);

        ObservableList<Control> list = [duplicate, new MockControl(), duplicate];

        Assert.Throws<ArgumentException>(() => control.Children = list);
        Assert.Equal([existing], control.Children);
    }

    [Fact]
    public void MultiChildControl_ShouldThrowOnSortOfBoundList()
    {
        MockMultiChildControl control = new();
        ObservableList<Control> list = [new MockControl(), new MockControl()];
        control.Children = list;

        Assert.Throws<NotSupportedException>(() => list.Sort((_, _) => 0));
    }

    [Fact]
    public void MultiChildControl_ShouldThrowOnMoveInBoundList()
    {
        MockMultiChildControl control = new();
        ObservableList<Control> list = [new MockControl(), new MockControl()];
        control.Children = list;

        Assert.Throws<NotSupportedException>(() => list.Move(oldIndex: 0, newIndex: 1));
    }

    [Fact]
    public void MultiChildControl_ShouldThrowOnReplaceInBoundList()
    {
        MockMultiChildControl control = new();
        ObservableList<Control> list = [new MockControl(), new MockControl()];
        control.Children = list;

        Assert.Throws<NotSupportedException>(() => list[0] = new MockMultiChildControl());
    }
}
