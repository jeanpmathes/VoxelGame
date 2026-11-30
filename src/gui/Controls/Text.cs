// <copyright file="Text.cs" company="VoxelGame">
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

using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls.Bases;
using VoxelGame.GUI.Controls.Templates;

namespace VoxelGame.GUI.Controls;

/// <summary>
///     The property interface of <see cref="Text" />.
/// </summary>
[GeneratePropertyInterface(typeof(Text))]
public partial interface IText : IControl;

/// <summary>
///     Displays read-only text content.
/// </summary>
/// <seealso cref="Visuals.Text" />
public sealed class Text : TextBase<Text>, IText
{
    /// <inheritdoc />
    protected override ControlTemplate<Text> CreateDefaultTemplate()
    {
        return ControlTemplate.Create<Text>(static control => new Visuals.Text
        {
            FontFamily = Binding.Observe(control, static c => c.FontFamily.Value),
            FontSize = Binding.Observe(control, static c => c.FontSize.Value),
            FontStyle = Binding.Observe(control, static c => c.FontStyle.Value),
            FontWeight = Binding.Observe(control, static c => c.FontWeight.Value),
            FontStretch = Binding.Observe(control, static c => c.FontStretch.Value),

            Wrapping = Binding.Observe(control, static c => c.TextWrapping.Value),
            Alignment = Binding.Observe(control, static c => c.TextAlignment.Value),
            Trimming = Binding.Observe(control, static c => c.TextTrimming.Value),
            LineHeight = Binding.Observe(control, static c => c.LineHeight.Value),

            Content = Binding.Observe(control, static c => c.Content.Value)
        });
    }
}
