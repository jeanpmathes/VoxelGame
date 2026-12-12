// <copyright file="Display.cs" company="VoxelGame">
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
using VoxelGame.GUI.Controls.Bases;
using VoxelGame.GUI.Controls.Templates;
using VoxelGame.GUI.Visuals;

namespace VoxelGame.GUI.Controls;

/// <summary>
///     The property interface of <see cref="Display{TContent}" />.
/// </summary>
[GeneratePropertyInterface(typeof(Display<>))]
public interface IDisplay : IControl;

/// <summary>
///     A <see cref="Display{TContent}" /> displays content using a content template.
///     The content template is either set directly via the <see cref="ContentTemplate" /> property,
///     or retrieved from the context if no local template is set.
/// </summary>
/// <typeparam name="TContent">The type of the content.</typeparam>
public sealed class Display<TContent> : DisplayBase<TContent, Display<TContent>>, IDisplay where TContent : class
{
    /// <inheritdoc />
    protected override ControlTemplate<Display<TContent>> CreateDefaultTemplate()
    {
        return ControlTemplate.Create<Display<TContent>>(static _ => new ChildPresenter());
    }
}
