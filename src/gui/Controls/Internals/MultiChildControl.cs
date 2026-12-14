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
using VoxelGame.Annotations.Attributes;
using VoxelGame.Toolkit.Collections;
using VoxelGame.Toolkit.Observable;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.GUI.Controls.Internals;

/// <summary>
///     A control that can have multiple child controls.
/// </summary>
/// <typeparam name="TControl">The concrete type of the control.</typeparam>
[Observable]
public abstract partial class MultiChildControl<TControl> : Control<TControl> where TControl : MultiChildControl<TControl>
{
    private Boolean isUpdatingChildren;

    /// <summary>
    ///     Creates a new instance of the <see cref="MultiChildControl{TControl}" /> class.
    /// </summary>
    protected MultiChildControl()
    {
        ChildAdded += OnChildAdded;
        ChildRemoved += OnChildRemoved;

        LocalChildren = [];
        LocalChildren.CollectionChanged += OnLocalChildrenCollectionChanged;
    }

    private partial ObservableList<Control> LocalChildren { get; set; }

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
        get => LocalChildren;

        set
        {
            if (ReferenceEquals(LocalChildren, value)) return;

            if (value.TryFindDuplicate(out Control? duplicate))
                throw Exceptions.ArgumentViolatesUniqueness(nameof(value), duplicate);

            LocalChildren.Clear();

            if (value is ObservableList<Control> newChildren)
            {
                LocalChildren.CollectionChanged -= OnLocalChildrenCollectionChanged;

                LocalChildren = newChildren;
                LocalChildren.CollectionChanged += OnLocalChildrenCollectionChanged;

                try
                {
                    isUpdatingChildren = true;

                    foreach (Control child in LocalChildren)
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

    private void OnChildAdded(Object? sender, ChildAddedEventArgs args)
    {
        if (isUpdatingChildren) return;

        try
        {
            isUpdatingChildren = true;

            LocalChildren.Insert(args.Index, args.Child);
        }
        finally
        {
            isUpdatingChildren = false;
        }
    }

    private void OnChildRemoved(Object? sender, ChildRemovedEventArgs args)
    {
        if (isUpdatingChildren) return;

        try
        {
            isUpdatingChildren = true;

            LocalChildren.RemoveAt(args.Index);
        }
        finally
        {
            isUpdatingChildren = false;
        }
    }

    private void OnLocalChildrenCollectionChanged(Object? sender, CollectionChangedEventArgs<Control> args)
    {
        if (isUpdatingChildren) return;

        try
        {
            isUpdatingChildren = true;

            switch (args.Action)
            {
                case CollectionChangeAction.Add:
                    Int32 insertIndex = args.NewIndex;

                    foreach (Control child in args.NewItems)
                    {
                        if (child.Parent == this)
                        {
                            LocalChildren.RemoveAt(insertIndex);
                            continue;
                        }

                        InsertChild(insertIndex, child);
                        insertIndex++;
                    }

                    break;

                case CollectionChangeAction.Remove:
                    for (Int32 removedCount = 0; removedCount < args.OldItems.Count; removedCount++)
                    {
                        RemoveChildAt(args.OldIndex);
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
