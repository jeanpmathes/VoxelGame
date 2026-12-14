// <copyright file="ChildrenPresenter.cs" company="VoxelGame">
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
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls;
using VoxelGame.GUI.Controls.Internals;

namespace VoxelGame.GUI.Visuals;

/// <summary>
///     Presents the children of the template owner, or nothing if the owner has no children.
///     This should be in templates of <see cref="MultiChildControl{TControl}" /> controls, and will visualize the child
///     controls of the owner.
///     As this does not define any layout behavior, using this class on its own is not sensible, instead a subclass should
///     be used.
/// </summary>
public abstract class ChildrenPresenter : Visual
{
    private readonly Dictionary<Control, VisualizedChild> visualizedChildren = [];

    /// <inheritdoc />
    public override void OnAttach()
    {
        Control? templateOwner = TemplateOwner;
        if (templateOwner == null) return;

        templateOwner.ChildAdded += OnTemplateOwnerChildAdded;
        templateOwner.ChildRemoved += OnTemplateOwnerChildRemoved;

        Boolean isReparenting = visualizedChildren.Count > 0;
        if (isReparenting) return;

        for (Int32 index = 0; index < templateOwner.Children.Count; index++)
        {
            AddVisualization(templateOwner.Children[index], index);
        }
    }

    /// <inheritdoc />
    public override void OnDetach(Boolean isReparenting)
    {
        Control? templateOwner = TemplateOwner;
        if (templateOwner == null) return;

        templateOwner.ChildAdded -= OnTemplateOwnerChildAdded;
        templateOwner.ChildRemoved -= OnTemplateOwnerChildRemoved;

        if (isReparenting) return;

        foreach (VisualizedChild visualizedChild in visualizedChildren.Values)
        {
            visualizedChild.VisualizationObservation.Dispose();
            RemoveChild(visualizedChild.Visual);
        }

        visualizedChildren.Clear();
    }

    private void OnTemplateOwnerChildAdded(Object? sender, ChildAddedEventArgs e)
    {
        AddVisualization(e.Child, e.Index);
    }

    private void OnTemplateOwnerChildRemoved(Object? sender, ChildRemovedEventArgs e)
    {
        RemoveVisualization(e.Child);
    }

    private void AddVisualization(Control child, Int32 index)
    {
        if (visualizedChildren.ContainsKey(child)) return;

        Visual childVisualization = child.Visualize();
        InsertChild(index, childVisualization);

        IDisposable visualizationObservation = child.Observe(static c => c.Visualization, (_, newVisualization) => OnVisualizedChildVisualizationChanged(child, newVisualization));
        visualizedChildren[child] = new VisualizedChild(childVisualization, visualizationObservation);
    }

    private void RemoveVisualization(Control child)
    {
        if (!visualizedChildren.Remove(child, out VisualizedChild visualizedChild)) return;

        visualizedChild.VisualizationObservation.Dispose();
        RemoveChild(visualizedChild.Visual);
    }

    private void OnVisualizedChildVisualizationChanged(Control child, Visual? newVisualization)
    {
        if (newVisualization == null) return;

        if (!visualizedChildren.TryGetValue(child, out VisualizedChild visualizedChild)) return;

        ReplaceChild(visualizedChild.Visual, newVisualization);
        visualizedChildren[child] = visualizedChild with {Visual = newVisualization};
    }

    private readonly record struct VisualizedChild(Visual Visual, IDisposable VisualizationObservation);
}
