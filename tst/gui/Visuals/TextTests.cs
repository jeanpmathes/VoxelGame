// <copyright file="TextTests.cs" company="VoxelGame">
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

using JetBrains.Annotations;
using VoxelGame.GUI.Controls.Templates;
using VoxelGame.GUI.Tests.Controls;
using VoxelGame.GUI.Tests.Rendering;
using VoxelGame.GUI.Themes;
using VoxelGame.GUI.Visuals;
using Xunit;
using Canvas = VoxelGame.GUI.Controls.Canvas;

namespace VoxelGame.GUI.Tests.Visuals;

[TestSubject(typeof(Text))]
public class TextTests : VisualTestBase<Text>
{
    private readonly MockRenderer renderer = new();
    private new readonly Canvas canvas;

    public TextTests() : base(() => new Text())
    {
        canvas = Canvas.Create(renderer, new Theme());
    }

    [Fact]
    public void Text_ShouldCreateFormattedTextWhenAttached()
    {
        canvas.Child = new GUI.Controls.Text();

        Assert.NotNull(renderer.LastCreatedText);
        Assert.False(renderer.LastCreatedText.IsDisposed);
    }

    [Fact]
    public void Text_ShouldDisposeFormattedTextWhenDetached()
    {
        canvas.Child = new GUI.Controls.Text();

        MockFormattedText formattedText = renderer.LastCreatedText!;

        canvas.Child = null;

        Assert.True(formattedText.IsDisposed);
    }

    [Fact]
    public void Text_Content_ShouldUpdateContentWithoutDisposingOnContentChange()
    {
        GUI.Controls.Text control = new();
        canvas.Child = control;

        control.Content = "Initial";

        MockFormattedText first = renderer.LastCreatedText!;
        Assert.Equal("Initial", first.Content);

        control.Content = "Updated";

        Assert.False(first.IsDisposed);
        Assert.Same(first, renderer.LastCreatedText);
        Assert.Equal("Updated", first.Content);
    }

    [Fact]
    public void Text_ShouldUpdateKeptFormattedTextWhenContentChangedWhileDetached()
    {
        Text text = new() {Content = "Initial"};
        MockVisual host = new();
        host.AddChildVisual(text);

        canvas.Child = new MockControl {Template = ControlTemplate.Create<MockControl>(_ => host)};

        MockFormattedText formattedText = renderer.LastCreatedText!;

        MockVisual detachedParent = new();
        detachedParent.AddChildVisual(text);

        text.Content = "Updated";

        host.AddChildVisual(text);

        Assert.Same(formattedText, renderer.LastCreatedText);
        Assert.False(formattedText.IsDisposed);
        Assert.Equal("Updated", formattedText.Content);
    }
}
