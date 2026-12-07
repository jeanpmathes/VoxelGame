// <copyright file="IRenderer.cs" company="VoxelGame">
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
using VoxelGame.GUI.Drawing;
using VoxelGame.GUI.Drawing.Brushes;
using VoxelGame.GUI.Texts;
using VoxelGame.GUI.Utilities;

namespace VoxelGame.GUI.Rendering;

/// <summary>
///     The interface expected from a renderer for the GUI.
///     Rendering operations are recorded by the renderer and used in each frame.
///     This means that if the user interface has not changed, it may not perform any calls to the renderer but expect the user interface to still be rendered.
///     All methods except <see cref="OnScale" /> are such rendering operations which are recorded.
/// </summary>
public interface IRenderer
{
    /// <summary>
    ///     Resets the renderer and its current content, allowing new content to be recorded.
    ///     Rendering operations must be performed between <see cref="Reset" /> and <see cref="Submit" />.
    /// </summary>
    public void Reset();

    /// <summary>
    ///     Ends the recording of content.
    ///     Rendering operations must be performed between <see cref="Reset" /> and <see cref="Submit" />.
    ///     Call <see cref="Reset" /> before recording further content.
    /// </summary>
    public void Submit();

    /// <summary>
    ///     Pushes an offset, a clipping rectangle, and an opacity. They apply to all operations until the returned scope is
    ///     disposed.
    /// </summary>
    /// <param name="offset">The offset, which is added to the current offset.</param>
    /// <param name="clip">
    ///     The clipping rectangle, which is intersected with the current one. It uses the coordinates after the offset.
    /// </param>
    /// <param name="opacity">The opacity, which is multiplied with the current opacity. It starts at <c>1.0f</c>.</param>
    /// <returns>The scope. Disposing it pops the push.</returns>
    public RenderScope Push(Point offset, Rectangle clip, Single opacity);

    /// <summary>
    ///     Pops the last push. Only <see cref="RenderScope" /> should call this.
    /// </summary>
    public void Pop();

    /// <summary>
    ///     Creates a formatted text object for the given text and formatting options.
    /// </summary>
    /// <param name="text">The text to format.</param>
    /// <param name="format">The formatting options such as font, wrapping, alignment, trimming, and line height.</param>
    /// <returns>The formatted text object.</returns>
    public IFormattedText CreateFormattedText(String text, TextFormat format);

    /// <summary>
    ///     Draws a filled rectangle.
    /// </summary>
    /// <param name="rectangle">The rectangle to draw.</param>
    /// <param name="corners">The radius of the corners to draw. A radius that does not fit into the rectangle is shrunk with <see cref="Radius.FitInto" />.</param>
    /// <param name="brush">The brush to use.</param>
    public void DrawFilledRectangle(Rectangle rectangle, Radius corners, Brush brush);

    /// <summary>
    ///     Draws a rectangle with non-rounded corners.
    /// </summary>
    /// <param name="rectangle">The rectangle to draw.</param>
    /// <param name="brush">The brush to use.</param>
    public void DrawFilledRectangle(Rectangle rectangle, Brush brush)
    {
        DrawFilledRectangle(rectangle, Radius.Zero, brush);
    }

    /// <summary>
    ///     Draws a rectangle outline with the specified line thickness.
    /// </summary>
    /// <param name="rectangle">The rectangle to draw.</param>
    /// <param name="width">The width of the line.</param>
    /// <param name="corners">The radius of the corners to draw. A radius that does not fit into the rectangle is shrunk with <see cref="Radius.FitInto" />.</param>
    /// <param name="stroke">The style of the line.</param>
    /// <param name="brush">The brush to use.</param>
    public void DrawLinedRectangle(Rectangle rectangle, Width width, Radius corners, StrokeStyle stroke, Brush brush);

    /// <summary>
    ///     Draws a solid rectangle line with a default border thickness of 1 unit and non-rounded corners.
    /// </summary>
    /// <param name="rectangle">The rectangle to draw.</param>
    /// <param name="brush">The brush to use.</param>
    public void DrawLinedRectangle(Rectangle rectangle, Brush brush)
    {
        DrawLinedRectangle(rectangle, Width.One, Radius.Zero, StrokeStyle.Solid, brush);
    }

    /// <summary>
    ///     Scales the rendered results by the specified factor.
    ///     This affects all further rendering operations and text measurements.
    ///     This is not a rendering operation and will not be recorded.
    /// </summary>
    /// <param name="newScale">The new scale factor.</param>
    public void OnScale(Single newScale);
}
