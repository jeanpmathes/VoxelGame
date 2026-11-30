// <copyright file="ChildPresenter.cs" company="VoxelGame">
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
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls;
using VoxelGame.GUI.Controls.Internals;

namespace VoxelGame.GUI.Visuals;

/// <summary>
///     Presents a single child of the template owner, or nothing if the owner has no child.
///     This should be in templates of <see cref="SingleChildControl{TControl}" /> controls, and will visualize the child
///     control of the owner if it exists.
/// </summary>
public class ChildPresenter : Visual
{
    private Observation<Control>? visualizedChild;
    private Visual? childVisualization;

    /// <inheritdoc />
    public override void OnAttach()
    {
        Control? templateOwner = TemplateOwner;
        if (templateOwner == null) return;

        templateOwner.ChildAdded += OnTemplateOwnerChildAdded;
        templateOwner.ChildRemoved += OnTemplateOwnerChildRemoved;

        Boolean isReparenting = childVisualization != null;
        if (isReparenting) return;

        if (templateOwner.Children.Count == 0) return;

        Control child = templateOwner.Children[0];
        UpdateVisualization(child);
    }

    /// <inheritdoc />
    public override void OnDetach(Boolean isReparenting)
    {
        Control? templateOwner = TemplateOwner;
        if (templateOwner == null) return;

        templateOwner.ChildAdded -= OnTemplateOwnerChildAdded;
        templateOwner.ChildRemoved -= OnTemplateOwnerChildRemoved;

        if (isReparenting) return;

        RemoveVisualization();
    }

    private void OnTemplateOwnerChildAdded(Object? sender, ChildAddedEventArgs e)
    {
        if (sender is not Control templateOwner) return;
        if (templateOwner.Children.Count == 0) return;

        Control child = templateOwner.Children[0];
        UpdateVisualization(child);
    }

    private void OnTemplateOwnerChildRemoved(Object? sender, ChildRemovedEventArgs e)
    {
        if (sender is not Control templateOwner) return;

        if (templateOwner.Children.Count > 0)
        {
            Control child = templateOwner.Children[0];
            UpdateVisualization(child);
        }
        else
        {
            UpdateVisualization(null);
        }
    }

    private void UpdateVisualization(Control? child)
    {
        if (child == visualizedChild?.Target) return;

        RemoveVisualization();

        if (child == null) return;

        AddVisualization(child);
    }

    private void AddVisualization(Control child)
    {
        childVisualization = child.Visualize();
        AddChild(childVisualization);

        visualizedChild = child.Observe(static c => c.Visualization, OnVisualizedChildVisualizationChanged);
    }

    private void RemoveVisualization()
    {
        visualizedChild?.Dispose();
        visualizedChild = null;

        if (childVisualization == null) return;

        RemoveChild(childVisualization);
        childVisualization = null;
    }

    private void OnVisualizedChildVisualizationChanged(Visual? oldVisualization, Visual? newVisualization)
    {
        if (childVisualization != null)
            RemoveChild(childVisualization);

        childVisualization = newVisualization;

        if (childVisualization != null)
            AddChild(childVisualization);
    }
}
