// <copyright file="Focus.cs" company="VoxelGame">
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
using VoxelGame.GUI.Visuals;

namespace VoxelGame.GUI.Input;

/// <summary>
///     Class for managing focus. Focus is the state of an element being the target of input events, such as keyboard
///     events. Only one element can be focused at a time.
/// </summary>
public sealed class Focus
{
    private readonly Action<Visual?, Visual?> onFocusChanged;

    private Observation<Control>? focusedControl;
    private Observation<Visual>? focusedVisual;

    /// <summary>
    ///     Creates a new <see cref="Focus" /> instance with the specified callback for when the focus changes. The callback
    ///     will be invoked whenever the focused visual or control changes, including when it is cleared.
    /// </summary>
    /// <param name="onFocusChanged">Callback to invoke when the focus changes, either the control or visual.</param>
    public Focus(Action<Visual?, Visual?> onFocusChanged)
    {
        this.onFocusChanged = onFocusChanged;
    }

    /// <summary>
    ///     Sets the focused visual.
    /// </summary>
    /// <param name="visual">The visual to set as focused.</param>
    public void Set(Visual visual)
    {
        Visual? previousFocusedVisual = focusedVisual?.Target;

        ClearFocusedControl();
        SetFocusedVisual(visual);

        InvokeFocusChanged(previousFocusedVisual);
    }

    /// <summary>
    ///     Sets the focused control. This will focus the template anchor of the control.
    /// </summary>
    /// <param name="control">The control to set as focused.</param>
    public void Set(Control control)
    {
        Visual? previousFocusedVisual = focusedVisual?.Target;

        ClearFocusedControl();
        SetFocusedControl(control);

        InvokeFocusChanged(previousFocusedVisual);
    }

    /// <summary>
    ///     Clears the focused visual only if it is the given visual.
    /// </summary>
    /// <param name="visual">The visual to clear focus from if it is currently focused.</param>
    public void Unset(Visual visual)
    {
        if (focusedVisual?.Target != visual)
            return;

        Clear();

        // The callback is already invoked in clear.
    }

    /// <summary>
    ///     Clears the focused control only if it is the given control.
    /// </summary>
    /// <param name="control">The control to clear focus from if it is currently focused.</param>
    public void Unset(Control control)
    {
        if (focusedControl?.Target != control)
            return;

        Clear();

        // The callback is already invoked in clear.
    }

    /// <summary>
    ///     Clears the focused visual and control. This will unfocus any currently focused element.
    /// </summary>
    public void Clear()
    {
        Visual? previousFocusedVisual = focusedVisual?.Target;

        ClearFocusedControl();

        InvokeFocusChanged(previousFocusedVisual);
    }

    /// <summary>
    ///     Gets the currently focused visual.
    /// </summary>
    /// <returns>The currently focused visual, or <see langword="null" /> if no visual is focused.</returns>
    public Visual? GetFocused()
    {
        return focusedVisual?.Target;
    }

    private void SetFocusedControl(Control control)
    {
        focusedControl = control.Observe(static c => c.Visualization, OnVisualizationChanged);

        SetFocusedVisual(control.Visualization);
    }

    private void ClearFocusedControl()
    {
        focusedControl?.Dispose();
        focusedControl = null;

        ClearFocusedVisual();
    }

    private void SetFocusedVisual(Visual? visual)
    {
        if (visual == null)
            return;

        if (!CanFocus(visual))
        {
            ClearFocusedControl();
            return;
        }

        focusedVisual = visual.Observe(static v => CanFocus(v), OnCanFocusChanged);
    }

    private void ClearFocusedVisual()
    {
        focusedVisual?.Dispose();
        focusedVisual = null;
    }

    private void OnVisualizationChanged(Visual? oldVisualization, Visual? newVisualization)
    {
        Visual? previousFocusedVisual = focusedVisual?.Target;

        ClearFocusedVisual();
        SetFocusedVisual(newVisualization);

        InvokeFocusChanged(previousFocusedVisual);
    }

    private void OnCanFocusChanged(Boolean couldFocus, Boolean canFocus)
    {
        if (!canFocus)
            Clear();
    }

    private void InvokeFocusChanged(Visual? previousFocusedVisual)
    {
        Visual? newFocusedVisual = focusedVisual?.Target;

        if (previousFocusedVisual == newFocusedVisual)
            return;

        onFocusChanged(previousFocusedVisual, newFocusedVisual);
    }

    /// <summary>
    ///     Checks whether a visual can currently receive focus.
    ///     Note that this can change dynamically.
    /// </summary>
    /// <param name="visual">The visual to check.</param>
    /// <returns><see langword="true" /> if the visual can receive focus; otherwise, <see langword="false" />.</returns>
    public static Boolean CanFocus(Visual visual)
    {
        return visual.Enablement.Value.IsFocusable && visual.Visibility.Value.IsVisible && !visual.IsExcluded;
    }
}
