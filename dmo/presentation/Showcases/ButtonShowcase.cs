// <copyright file="ButtonShowcase.cs" company="VoxelGame">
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
using VoxelGame.GUI;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Commands;
using VoxelGame.GUI.Controls;
using VoxelGame.GUI.Controls.Templates;
using VoxelGame.GUI.Themes;

namespace VoxelGame.Presentation.Demo.Showcases;

[Observable]
internal partial class ButtonShowcase : Showcase
{
    public partial Int32 Counter { get; private set; }

    public override String Name => "Buttons";

    public override ContentTemplate GetTemplate()
    {
        return ContentTemplate.Create<ButtonShowcase>(nameof(ButtonShowcase),
            showcase => new LinearLayout
            {
                Orientation = Orientation.Vertical,

                Children =
                {
                    new Button<String>
                    {
                        Margin = Defaults.Margin,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Content = "Click me!",
                        Command = PropertyValue.From<ICommand<String>?>(Command.FromAction(showcase.OnButtonClick))
                    },
                    new Text
                    {
                        Margin = Defaults.Margin,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Content = Binding.Observe(showcase, static s => $"Counter: {s.Counter}")
                    },
                    new Button<String>
                    {
                        Margin = Defaults.Margin,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Content = "You can't click me!"
                    }

                    // todo: also needs a showcase that shows buttons can contain any content
                }
            });
    }

    private void OnButtonClick()
    {
        Counter += 1;
    }
}
