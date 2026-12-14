// <copyright file="Grid.cs" company="VoxelGame">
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
///     The property interface of <see cref="Grid" />.
/// </summary>
[GeneratePropertyInterface(typeof(Grid))]
public partial interface IGrid : IControl;

/// <summary>
///     A grid arranges its children according to defined rows and columns.
/// </summary>
/// <seealso cref="Visuals.Grid" />
public sealed class Grid : GridBase<Grid>, IGrid
{
    /// <inheritdoc />
    protected override ControlTemplate<Grid> CreateDefaultTemplate()
    {
        return ControlTemplate.Create<Grid>(static control => new Visuals.Grid
        {
            Rows = Binding.Observe(control, static c => c.CalculateRowLengths()),
            Columns = Binding.Observe(control, static c => c.CalculateColumnLengths()),
            RowSpacing = Binding.Observe(control, static c => c.RowSpacing.Value),
            ColumnSpacing = Binding.Observe(control, static c => c.ColumnSpacing.Value)
        });
    }
}
