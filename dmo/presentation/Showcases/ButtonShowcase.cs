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

namespace VoxelGame.Presentation.Demo.Showcases;

[Observable]
internal partial class ButtonShowcase : Showcase
{
    public override String Name => "Buttons";

    public partial CounterModel Counter { get; private init; } = new();

    public override ContentTemplate GetTemplate()
    {
        return ContentTemplate.Create<ButtonShowcase>(nameof(ButtonShowcase),
            showcase => new LinearLayout
            {
                Orientation = Orientation.Vertical,

                Children =
                {
                    new Button<CounterModel>
                    {
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Content = Binding.Observe(showcase, static s => s.Counter),
                        ContentTemplate = ContentTemplate.Create<CounterModel>(nameof(CounterModel),
                            counter => new LinearLayout
                            {
                                Orientation = Orientation.Vertical,

                                Children =
                                {
                                    new Text
                                    {
                                        Content = "Click me!"
                                    },
                                    new Text
                                    {
                                        Content = Binding.Observe(counter, static c => $"Counter: {c.Value}")
                                    }
                                }
                            }),
                        Command = Command.FromAction<CounterModel>(static counter => counter.Increment())
                    },
                    new Text
                    {
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Content = Binding.Observe(showcase, static s => $"Counter: {s.Counter.Value}")
                    },
                    new Button<String>
                    {
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Content = "You can't click me!"
                    }
                }
            });
    }

    [Observable]
    public partial class CounterModel
    {
        public partial Int32 Value { get; private set; }

        public void Increment()
        {
            Value += 1;
        }
    }
}
