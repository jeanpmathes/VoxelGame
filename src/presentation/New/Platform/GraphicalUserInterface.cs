// <copyright file="GraphicalUserInterface.cs" company="VoxelGame">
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
using OpenTK.Mathematics;
using VoxelGame.Core.Utilities.Resources;
using VoxelGame.Graphics.Core;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls;
using VoxelGame.GUI.Input;
using VoxelGame.GUI.Themes;
using VoxelGame.GUI.Utilities;
using VoxelGame.Presentation.New.Platform.Graphics;
using VoxelGame.Presentation.New.Platform.Input;

namespace VoxelGame.Presentation.New.Platform;

/// <summary>
///     An active graphical user interface (GUI) that is rendered and processes input.
///     This class owns the UI trees and streamlines setup and usage.
/// </summary>
public sealed class GraphicalUserInterface : IResource
{
    private readonly Client client;
    private readonly Theme theme;
    private readonly ClientInputSource inputSource;

    private Renderer? renderer;
    private Canvas? canvas;

    private Control? content;
    private Boolean drawDebugOutlines;

    private GraphicalUserInterface(Client client, Theme theme)
    {
        this.client = client;
        this.theme = theme;

        inputSource = new ClientInputSource(client);
        client.FocusChanged += OnClientFocusChanged;
    }

    /// <summary>
    ///     The control displayed by the GUI.
    /// </summary>
    public Control? Content
    {
        get => content;
        set
        {
            content = value;
            canvas?.Child = value;
        }
    }

    /// <inheritdoc />
    public RID Identifier { get; } = RID.Named<GraphicalUserInterface>("Default");

    /// <inheritdoc />
    public ResourceType Type => ResourceTypes.GUI;

    /// <inheritdoc />
    public void Dispose()
    {
        inputSource.Dispose();
        client.FocusChanged -= OnClientFocusChanged;

        canvas?.Dispose();
        renderer?.Dispose();
    }

    /// <summary>
    ///     Creates a new graphical user interface.
    /// </summary>
    /// <param name="client">The client that will display this GUI.</param>
    /// <param name="theme">The theme the GUI will use.</param>
    /// <returns>The created graphical user interface.</returns>
    public static GraphicalUserInterface Create(Client client, Theme theme)
    {
        return new GraphicalUserInterface(client, theme);
    }

    /// <summary>
    ///     Loads the GUI, which must be done exactly once before using it.
    /// </summary>
    /// <param name="size">The initial screen size.</param>
    public void Load(Vector2i size)
    {
        renderer = new Renderer(client);

        Canvas root = Canvas.Create(renderer, theme);
        canvas = root;

        inputSource.AddReceiver(new InputScaleWithCanvasAdapter(root, new InputForwardToBindingAdapter(Binding.Observe<Canvas, IInputReceiver?>(root, static c => c.Input))));

        root.SetRenderingSize(new Size(size.X, size.Y));
        root.SetDebugOutlines(drawDebugOutlines);

        root.Child = content;
    }

    /// <summary>
    ///     Sets whether to draw debug outlines for controls.
    /// </summary>
    /// <param name="enabled"><see langword="true" /> to draw debug outlines; <see langword="false" /> to disable them.</param>
    public void SetDebugOutlines(Boolean enabled)
    {
        drawDebugOutlines = enabled;

        canvas?.SetDebugOutlines(enabled);
    }

    /// <summary>
    ///     Renders the GUI.
    /// </summary>
    public void Render()
    {
        canvas?.Render();
    }

    /// <summary>
    ///     Informs the GUI that the screen has been resized.
    /// </summary>
    /// <param name="size">The new size of the screen.</param>
    public void Resize(Vector2i size)
    {
        canvas?.SetRenderingSize(new Size(size.X, size.Y));
    }

    private void OnClientFocusChanged(Object? sender, FocusChangeEventArgs args)
    {
        if (!args.NewFocus)
            canvas?.Input?.HandlePointerFocusLost();
    }
}
