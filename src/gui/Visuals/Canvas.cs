// <copyright file="Canvas.cs" company="VoxelGame">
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
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Input;
using VoxelGame.GUI.Utilities;

namespace VoxelGame.GUI.Visuals;

/// <summary>
///     The root visual for a user interface.
/// </summary>
/// <seealso cref="Controls.Canvas" />
[Observable]
public partial class Canvas : Visual
{
    /// <summary>
    ///     The input handler for this canvas, responsible for processing input events and determining which visual should
    ///     receive them.
    /// </summary>
    public partial InputRoot? Input { get; private set; }

    /// <summary>
    ///     Gets or sets the single child visual.
    /// </summary>
    public Visual? Child
    {
        get => Children.Count > 0 ? Children[0] : null;
        set => SetChild(value);
    }

    /// <inheritdoc />
    public override void OnAttach()
    {
        Input ??= new InputRoot(this);
    }

    /// <inheritdoc />
    public override void OnDetach(Boolean isReparenting)
    {
        if (isReparenting)
            return;

        Input?.Dispose();
        Input = null;
    }

    /// <inheritdoc />
    public override void OnBoundsChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        InvalidateMeasure();
    }

    /// <inheritdoc />
    public override void OnArrange(Rectangle finalRectangle)
    {
        base.OnArrange(finalRectangle);

        Input?.UpdateHover();
    }

    /// <inheritdoc />
    public override void Render(Rectangle clip)
    {
        if (IsTreeValid) return;

        Renderer.Reset();

        using (Renderer.Push(Point.Empty, Bounds, opacity: 1.0f))
        {
            base.Render(clip);
        }

        Renderer.Submit();
    }
}
