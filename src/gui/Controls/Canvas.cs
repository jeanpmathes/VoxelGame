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
using VoxelGame.GUI.Controls.Internals;
using VoxelGame.GUI.Controls.Templates;
using VoxelGame.GUI.Input;
using VoxelGame.GUI.Rendering;
using VoxelGame.GUI.Themes;
using VoxelGame.GUI.Utilities;
using VoxelGame.GUI.Visuals;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.GUI.Controls;

/// <summary>
///     The property interface of <see cref="Canvas" />.
/// </summary>
[GeneratePropertyInterface(typeof(Canvas))]
public partial interface ICanvas : IControl;

/// <summary>
///     The root control for a user interface.
/// </summary>
/// <seealso cref="Visuals.Canvas" />
public sealed class Canvas : SingleChildControl<Canvas>, ICanvas, IDisposable
{
    private readonly IRenderer onlyRenderer;

    private Size viewportSize = Size.Empty;

    #region PROPERTIES

    static Canvas()
    {
        BackgroundProperty.Override<Canvas>(Defaults.BackgroundBrush);
    }

    #endregion PROPERTIES

    private Canvas(IRenderer renderer, Theme theme)
    {
        onlyRenderer = renderer;

        Context = new Context(theme, this);
    }

    /// <summary>
    ///     The input handler for this canvas, or <see langword="null" /> if the canvas is not visualized.
    /// </summary>
    public InputRoot? Input => (Visualization as Visuals.Canvas)?.Input;

    /// <summary>
    ///     Gets the current scale of the canvas.
    ///     Use <see cref="SetScale" /> to change the scale.
    /// </summary>
    public Single Scale { get; private set; } = 1.0f;

    /// <inheritdoc />
    public void Dispose()
    {
        if (Child != null)
            RemoveChild(Child);
    }

    /// <summary>
    ///     Creates a new canvas with the given renderer and theme.
    /// </summary>
    /// <param name="renderer">
    ///     The only renderer that will be used for rendering this canvas.
    ///     Will not be disposed by the canvas.
    /// </param>
    /// <param name="theme">
    ///     The theme to create the canvas context with.
    /// </param>
    /// <returns>A new canvas instance.</returns>
    public static Canvas Create(IRenderer renderer, Theme theme)
    {
        Canvas canvas = new(renderer, theme);

        canvas.SetAsRoot(renderer);
        canvas.Visualize();

        return canvas;
    }

    /// <summary>
    ///     Sets the scale of the canvas.
    /// </summary>
    /// <param name="newScale">The scale factor, which must be greater than zero.</param>
    public void SetScale(Single newScale)
    {
        if (newScale <= 0)
            throw Exceptions.ArgumentOutOfRange(nameof(newScale), newScale);

        Scale = newScale;

        onlyRenderer.OnScale(newScale);

        UpdateSize();

        Visualization?.InvalidateRender();
    }

    /// <summary>
    ///     Sets the size of the rendering viewport.
    /// </summary>
    /// <param name="newSize">The size of the viewport.</param>
    public void SetRenderingSize(Size newSize)
    {
        viewportSize = newSize;

        UpdateSize();
    }

    /// <summary>
    ///     Sets whether to draw debug outlines for controls.
    /// </summary>
    /// <param name="enabled"><see langword="true" /> to draw debug outlines; <see langword="false" /> to disable them.</param>
    public void SetDebugOutlines(Boolean enabled)
    {
        Visualization?.DrawDebugOutlines = enabled;
    }

    private void UpdateSize()
    {
        Visualization?.SetSize(viewportSize / Scale);
    }

    /// <summary>
    ///     Renders the canvas.
    /// </summary>
    public void Render()
    {
        Visual? visual = Visualization;
        visual?.Render(visual.Bounds);
    }

    /// <inheritdoc />
    protected override ControlTemplate<Canvas> CreateDefaultTemplate()
    {
        return ControlTemplate.Create<Canvas>(static _ => new Visuals.Canvas
        {
            Child = new ChildPresenter()
        });
    }
}
