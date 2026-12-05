// <copyright file="SetRenderDebugMode.cs" company="VoxelGame">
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

namespace VoxelGame.Client.Console.Commands;

/// <summary>
///     Set varying debug modes to visualize internal aspects of the rendering process.
/// </summary>
public class SetRenderDebugMode : Command
{
    /// <inheritdoc />
    public override String Name => "set-render-debug-mode";

    /// <inheritdoc />
    public override String HelpText => "Sets render debug modes to visualize internal aspects of the rendering process.";

    /// <exclude />
    public void Invoke(String what, Boolean enable, Context context)
    {
        switch (what)
        {
            case "wireframe":
                context.Engine.Configuration.Wireframe.Set(enable);

                break;

            case "sampling":
                context.Engine.Configuration.SamplingDisplay.Set(enable);

                break;

            default:
                context.Output.WriteError($"Unknown render debug mode '{what}'.");

                break;
        }
    }
}
