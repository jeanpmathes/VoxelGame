// <copyright file="BorderShowcase.cs" company="VoxelGame">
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
using VoxelGame.GUI.Drawing;
using VoxelGame.GUI.Utilities;

namespace VoxelGame.Presentation.Demo.Showcases;

internal class BorderShowcase : Showcase
{
    public override String Name => "Border";

    public override ContentTemplate GetTemplate()
    {
        return ContentTemplate.Create<BorderShowcase>(nameof(BorderShowcase),
            _ => new LinearLayout
            {
                Children =
                {
                    new Border
                    {
                        Margin = Thickness.One,
                        Child = new Text {Content = "Normal"}
                    },
                    new Border
                    {
                        Margin = Thickness.One,
                        BorderRadius = Radius.Zero,
                        BorderWidth = new Width(20.0f),
                        Child = new Text {Content = "Sharp & Thick"}
                    },
                    new Border
                    {
                        Margin = Thickness.One,
                        BorderStrokeStyle = StrokeStyle.Dashed,
                        BorderWidth = new Width(5.0f),
                        Child = new Text {Content = "Dashed"}
                    },
                    new Border
                    {
                        Margin = Thickness.One,
                        BorderStrokeStyle = StrokeStyle.Squared,
                        BorderWidth = new Width(5.0f),
                        Child = new Text {Content = "Squared"}
                    },
                    new Border
                    {
                        Margin = Thickness.One,
                        BorderStrokeStyle = StrokeStyle.Dotted,
                        BorderWidth = new Width(5.0f),
                        Child = new Text {Content = "Dotted"}
                    }
                }
            });
    }
}
