// <copyright file="ICommand.cs" company="VoxelGame">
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

namespace VoxelGame.GUI.Commands;

/// <summary>
///     Interface for commands. Commands are used to bind actions to controls.
/// </summary>
/// <typeparam name="TArgument">The type of argument passed to the command when executed.</typeparam>
public interface ICommand<in TArgument>
{
    /// <summary>
    ///     Determines whether the command can be executed.
    /// </summary>
    /// <param name="argument">The argument to pass to the command.</param>
    /// <returns><see langword="true" /> if the command can be executed; otherwise, <see langword="false" />.</returns>
    public Boolean CanExecute(TArgument argument);

    /// <summary>
    ///     Executes the command.
    /// </summary>
    /// <param name="argument">The argument to pass to the command.</param>
    /// <returns>An execution handle representing the running or completed command.</returns>
    public ICommandExecution Execute(TArgument argument);
}
