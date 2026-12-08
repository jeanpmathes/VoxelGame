// <copyright file="DemoHarnessView.cs" company="VoxelGame">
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
using VoxelGame.GUI;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Commands;
using VoxelGame.GUI.Controls;
using VoxelGame.GUI.Utilities;

namespace VoxelGame.Presentation.Demo;

internal static class DemoHarnessView
{
    internal static Control Create(DemoHarness harness)
    {
        return new LinearLayout
        {
            Orientation = Orientation.Vertical,
            Margin = new Thickness(4.0f),

            Children =
            {
                new LinearLayout
                {
                    Orientation = Orientation.Horizontal,

                    Children =
                    {
                        new LinearLayout
                        {
                            Orientation = Orientation.Vertical,

                            Children =
                            {
                                new Text
                                {
                                    Content = Binding.Observe(harness, static h => $"Showcase: {h.CurrentShowcase?.Name}")
                                },
                                new Button<String>
                                {
                                    Content = "Next Showcase",
                                    Command = PropertyValue.From<ICommand<String>?>(Command.FromAction(harness.MoveToNextShowcase))
                                },
                                new Button<String>
                                {
                                    Content = "Previous Showcase",
                                    Command = PropertyValue.From<ICommand<String>?>(Command.FromAction(harness.MoveToPreviousShowcase))
                                }
                            }
                        },
                        new Border
                        {
                            VerticalAlignment = VerticalAlignment.Top,
                            Child = new ContentControl<Showcase>
                            {
                                Content = Binding.Observe(harness, static h => h.CurrentShowcase),

                                VerticalAlignment = VerticalAlignment.Stretch,
                                HorizontalAlignment = HorizontalAlignment.Stretch
                            }
                        }
                    }
                },
                new LinearLayout
                {
                    Orientation = Orientation.Vertical,

                    Children =
                    {
                        new Text
                        {
                            Content = Binding.Observe(harness, static h => $"FPS: {h.RenderFrequency:00.0}")
                        },
                        new Text
                        {
                            Content = Binding.Observe(harness, static h => $"UPS: {h.UpdateFrequency:00.0}")
                        }
                    }
                }
            }
        };
    }
}
