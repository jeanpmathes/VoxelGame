// <copyright file="GridShowcase.cs" company="VoxelGame">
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
using VoxelGame.GUI.Controls;
using VoxelGame.GUI.Controls.Templates;
using VoxelGame.GUI.Utilities;

namespace VoxelGame.Presentation.Demo.Showcases;

internal class GridShowcase : Showcase
{
    public override String Name => "Grid";

    public override ContentTemplate GetTemplate()
    {
        return ContentTemplate.Create<GridShowcase>(nameof(GridShowcase),
            _ => new Grid
            {
                Columns =
                {
                    new Column {Width = Length.Relative(2)},
                    new Column {Width = Length.Auto},
                    new Column {Width = Length.Absolute(140)},
                    new Column {Width = Length.Relative(8)}
                },
                Rows =
                {
                    new Row {Height = Length.Relative(2)},
                    new Row {Height = Length.Auto},
                    new Row {Height = Length.Absolute(140)},
                    new Row {Height = Length.Relative(8)}
                },
                Children =
                {
                    CreateCell("C: 2/10, R: 2/10"),
                    CreateCell("C: Auto, R: 2/10"),
                    CreateCell("C: 140, R: 2/10"),
                    CreateCell("C: 8/10, R: 2/10"),
                    CreateCell("C: 2/10, R: Auto"),
                    CreateCell("C: Auto, R: Auto"),
                    CreateCell("C: 140, R: Auto"),
                    CreateCell("C: 8/10, R: Auto"),
                    CreateCell("C: 2/10, R: 140"),
                    CreateCell("C: Auto, R: 140"),
                    CreateCell("C: 140, R: 140"),
                    CreateCell("C: 8/10, R: 140"),
                    CreateCell("C: 2/10, R: 8/10"),
                    CreateCell("C: Auto, R: 8/10"),
                    CreateCell("C: 140, R: 8/10"),
                    CreateCell("C: 8/10, R: 8/10")
                }
            });
    }

    private static Border CreateCell(String content)
    {
        return new Border
        {
            Child = new Text {Content = content}
        };
    }
}
