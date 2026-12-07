// <copyright file="Renderer.cs" company="VoxelGame">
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
using System.Diagnostics;
using VoxelGame.Core.Utilities;
using VoxelGame.Core.Visuals.Colors;
using VoxelGame.Graphics.Core;
using VoxelGame.Graphics.Definition.UserInterface;
using VoxelGame.Graphics.Objects.UserInterface;
using VoxelGame.GUI.Drawing;
using VoxelGame.GUI.Rendering;
using VoxelGame.GUI.Texts;
using VoxelGame.GUI.Utilities;
using Brush = VoxelGame.GUI.Drawing.Brushes.Brush;

namespace VoxelGame.Presentation.New.Platform.Graphics;

/// <summary>
///     Implements rendering of the GUI for this specific platform, which uses DirectX and associated technologies.
/// </summary>
public sealed class Renderer : GUI.Rendering.Renderer, IDisposable
{
    private readonly VoxelGame.Graphics.Objects.UserInterface.Renderer renderer;
    private readonly CommandBuilder commands;

    private readonly BrushMap brushes;

    private readonly Stack<PushedCommands> pushes = new();

    /// <summary>
    ///     The number of pushes that recorded nothing because of an empty clipping rectangle. While it is above zero,
    ///     nothing is recorded.
    /// </summary>
    private Int32 suppressedPushes;

    /// <summary>
    ///     Creates a new instance of the <see cref="Renderer" /> class.
    /// </summary>
    /// <param name="client">The client providing access to the graphics API.</param>
    public Renderer(Client client)
    {
        renderer = client.CreateUserInterface(0);
        commands = new CommandBuilder();

        brushes = new BrushMap(this);
    }

    private Boolean IsCommandRecordingSuppressed => suppressedPushes > 0;

    /// <inheritdoc />
    public void Dispose()
    {
        brushes.Dispose();

        renderer.Dispose();
    }

    /// <inheritdoc />
    public override void Reset()
    {
        commands.Clear();

        pushes.Clear();
        suppressedPushes = 0;
    }

    /// <inheritdoc />
    public override void Submit()
    {
        Debug.Assert(pushes.Count == 0);
        Debug.Assert(suppressedPushes == 0);

        renderer.Submit(commands.Commands);
        commands.Clear();
    }

    /// <inheritdoc />
    public override RenderScope Push(Point offset, Rectangle clip, Single opacity)
    {
        if (IsCommandRecordingSuppressed)
        {
            suppressedPushes += 1;

            return new RenderScope(this);
        }

        clip = ApplyScale(clip);

        if (clip.Width <= 0.0f || clip.Height <= 0.0f)
        {
            suppressedPushes = 1;

            return new RenderScope(this);
        }

        Boolean hasOffset = offset != Point.Empty;
        Boolean hasOpacity = Single.IsFinite(opacity) && !MathTools.NearlyEqual(opacity, b: 1.0f);

        if (hasOffset)
            commands.PushOffset(ApplyScale(offset));

        commands.PushClip(clip);

        if (hasOpacity)
            commands.PushOpacity(Math.Clamp(opacity, min: 0.0f, max: 1.0f));

        pushes.Push(new PushedCommands(hasOffset, hasOpacity));

        return new RenderScope(this);
    }

    /// <inheritdoc />
    public override void Pop()
    {
        if (suppressedPushes > 0)
        {
            suppressedPushes -= 1;

            return;
        }

        PushedCommands pushed = pushes.Pop();

        if (pushed.HasOpacity)
            commands.PopOpacity();

        commands.PopClip();

        if (pushed.HasOffset)
            commands.PopOffset();
    }

    /// <inheritdoc />
    public override IFormattedText CreateFormattedText(String text, TextFormat format)
    {
        return new FormattedText(this, text, format);
    }

    /// <inheritdoc />
    public override void DrawFilledRectangle(Rectangle rectangle, Radius corners, Brush brush)
    {
        if (IsCommandRecordingSuppressed)
            return;

        rectangle = ApplyScale(rectangle);

        if (rectangle.Width <= 0.0f || rectangle.Height <= 0.0f)
            return;

        corners = ApplyScale(corners).FitInto(rectangle.Size);

        VoxelGame.Graphics.Objects.UserInterface.Brush? uiBrush = brushes.Get(brush, out ColorS? color);

        if (color != null)
            commands.DrawFilledRectangle(rectangle, corners, color.Value);
        else if (uiBrush != null)
            commands.DrawFilledRectangle(rectangle, corners, uiBrush);
    }

    /// <inheritdoc />
    public override void DrawLinedRectangle(Rectangle rectangle, Width width, Radius corners, StrokeStyle stroke, Brush brush)
    {
        if (IsCommandRecordingSuppressed)
            return;

        rectangle = ApplyScale(rectangle);

        if (rectangle.Width <= 0.0f || rectangle.Height <= 0.0f)
            return;

        width = ApplyScale(width);
        corners = ApplyScale(corners).FitInto(rectangle.Size);

        VoxelGame.Graphics.Objects.UserInterface.Brush? uiBrush = brushes.Get(brush, out ColorS? color);

        if (color != null)
            commands.DrawLinedRectangle(rectangle, width, corners, stroke, color.Value);
        else if (uiBrush != null)
            commands.DrawLinedRectangle(rectangle, width, corners, stroke, uiBrush);
    }

    internal VoxelGame.Graphics.Objects.UserInterface.Brush CreateSolidColorBrush(ColorS color)
    {
        return renderer.CreateSolidColorBrush(color);
    }

    internal static TextFormatDescription ConvertFormat(TextFormat format)
    {
        return new TextFormatDescription
        {
            FontFamily = format.Font.Family,
            Weight = format.Font.Weight.Value,
            Size = format.Font.Size,
            Style = format.Font.Style,
            Stretch = format.Font.Stretch,
            Wrapping = format.Wrapping,
            Alignment = format.Alignment,
            Trimming = format.Trimming,
            LineHeight = format.LineHeight
        };
    }

    internal Text CreateText(String content, TextFormat format)
    {
        return renderer.CreateText(content, ConvertFormat(format));
    }

    internal void DrawText(Text text, Point position, Brush brush)
    {
        if (IsCommandRecordingSuppressed)
            return;

        position = ApplyScale(position);

        VoxelGame.Graphics.Objects.UserInterface.Brush? uiBrush = brushes.Get(brush, out ColorS? color);

        if (color != null)
            commands.DrawText(text, position, color.Value);
        else if (uiBrush != null)
            commands.DrawText(text, position, uiBrush);
    }

    internal new Size ApplyScale(Size size)
    {
        return base.ApplyScale(size);
    }

    internal new Size ApplyInverseScale(Size size)
    {
        return base.ApplyInverseScale(size);
    }

    /// <summary>
    ///     Whether a push recorded an offset and an opacity. Every recorded push has a clipping rectangle.
    /// </summary>
    private readonly record struct PushedCommands(Boolean HasOffset, Boolean HasOpacity);
}
