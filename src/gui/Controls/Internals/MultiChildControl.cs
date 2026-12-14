// <copyright file="MultiChildControl.cs" company="VoxelGame">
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
using VoxelGame.Toolkit.Collections;
using VoxelGame.Toolkit.Observable;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.GUI.Controls.Internals;

/// <summary>
///     A control that can have multiple child controls.
/// </summary>
/// <typeparam name="TControl">The concrete type of the control.</typeparam>
public abstract class MultiChildControl<TControl> : Control<TControl> where TControl : MultiChildControl<TControl>
{
    private ObservableList<Control> localChildren = [];

    private Boolean isUpdatingChildren;

    /// <summary>
    ///     Creates a new instance of the <see cref="MultiChildControl{TControl}" /> class.
    /// </summary>
    protected MultiChildControl()
    {
        ChildAdded += OnChildAdded;
        ChildRemoved += OnChildRemoved;

        localChildren.CollectionChanged += OnLocalChildrenChanged;
    }

    /// <summary>
    ///     Gets or sets the child controls of this control. Setting this property will replace all existing child controls with
    ///     the new collection of child controls.
    ///     It is possible to pass a <see cref="ObservableList{Control}" /> to this property, in which case the
    ///     <see cref="Children" /> property will be directly bound to the provided <see cref="ObservableList{Control}" /> and any
    ///     changes to the collection will automatically update the child controls of this control.
    ///     However, not all operations on the <see cref="ObservableList{Control}" /> are supported. Only adding and removing items
    ///     from the collection is supported. Replacing, moving, or reordering items in the collection is not supported and
    ///     will throw a <see cref="NotSupportedException" />.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown when the assigned list contains a control more than once.</exception>
    public new IList<Control> Children
    {
        get => localChildren;

        set
        {
            if (ReferenceEquals(localChildren, value)) return;

            if (value.TryFindDuplicate(out Control? duplicate))
                throw Exceptions.ArgumentViolatesUniqueness(nameof(value), duplicate);

            localChildren.Clear();

            if (value is ObservableList<Control> newChildren)
            {
                localChildren.CollectionChanged -= OnLocalChildrenChanged;

                localChildren = newChildren;
                localChildren.CollectionChanged += OnLocalChildrenChanged;

                try
                {
                    isUpdatingChildren = true;

                    foreach (Control child in localChildren)
                    {
                        AddChild(child);
                    }
                }
                finally
                {
                    isUpdatingChildren = false;
                }
            }
            else
            {
                foreach (Control child in value)
                {
                    AddChild(child);
                }
            }
        }
    }

    private void OnChildAdded(Object? sender, ChildAddedEventArgs e)
    {
        if (isUpdatingChildren) return;

        try
        {
            isUpdatingChildren = true;

            localChildren.Insert(e.Index, e.Child);
        }
        finally
        {
            isUpdatingChildren = false;
        }
    }

    private void OnChildRemoved(Object? sender, ChildRemovedEventArgs e)
    {
        if (isUpdatingChildren) return;

        try
        {
            isUpdatingChildren = true;

            localChildren.RemoveAt(e.Index);
        }
        finally
        {
            isUpdatingChildren = false;
        }
    }

    private void OnLocalChildrenChanged(Object? sender, CollectionChangedEventArgs<Control> e)
    {
        if (isUpdatingChildren) return;

        try
        {
            isUpdatingChildren = true;

            switch (e.Action)
            {
                case CollectionChangeAction.Add:
                    Int32 index = e.NewIndex;

                    foreach (Control child in e.NewItems)
                    {
                        if (child.Parent == this)
                        {
                            localChildren.RemoveAt(index);
                            continue;
                        }

                        InsertChild(index, child);
                        index++;
                    }

                    break;

                case CollectionChangeAction.Remove:
                    foreach (Control child in e.OldItems)
                    {
                        RemoveChild(child);
                    }

                    break;

                case CollectionChangeAction.Replace:
                case CollectionChangeAction.Move:
                case CollectionChangeAction.Reorder:
                default:
                    throw Exceptions.NotSupported();
            }
        }
        finally
        {
            isUpdatingChildren = false;
        }
    }
}
