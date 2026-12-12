// <copyright file="ActionCommand.cs" company="VoxelGame">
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
///     A <see cref="ICommand{TArgument}">command</see> that runs an <see cref="Action" /> synchronously and ignores the
///     command argument. It is always executable and succeeds immediately.
/// </summary>
/// <param name="action">The action to run when the command is executed.</param>
public sealed class ActionCommand(Action action) : ICommand<Object>
{
    /// <inheritdoc />
    public Boolean CanExecute(Object argument)
    {
        return true;
    }

    /// <inheritdoc />
    public ICommandExecution Execute(Object argument)
    {
        action();

        return Command.Succeeded;
    }
}

/// <summary>
///     A <see cref="ICommand{TArgument}">command</see> that runs an <see cref="Action{T}" /> synchronously with the
///     command argument. It is always executable and succeeds immediately.
/// </summary>
/// <param name="action">The action to run when the command is executed.</param>
/// <typeparam name="TArgument">The type of the command argument.</typeparam>
public sealed class ActionCommand<TArgument>(Action<TArgument> action) : ICommand<TArgument>
{
    /// <inheritdoc />
    public Boolean CanExecute(TArgument argument)
    {
        return true;
    }

    /// <inheritdoc />
    public ICommandExecution Execute(TArgument argument)
    {
        action(argument);

        return Command.Succeeded;
    }
}
