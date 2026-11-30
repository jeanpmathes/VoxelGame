// <copyright file="Command.cs" company="VoxelGame">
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
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.GUI.Commands;

/// <summary>
///     Utility class for commands.
/// </summary>
public static class Command
{
    /// <summary>
    ///     Gets a successful command execution. This can be used for commands that execute synchronously and always succeed.
    /// </summary>
    public static ICommandExecution Succeeded { get; } = new SucceededExecution();

    /// <summary>
    ///     Creates a command from an action. The command will always be executable and will return a successful execution when
    ///     executed.
    /// </summary>
    /// <param name="action">The action to execute when the command is executed.</param>
    /// <returns>A command that executes the given action.</returns>
    public static ICommand<Object> FromAction(Action action)
    {
        return new ActionCommand(action);
    }

    /// <summary>
    ///     Creates a command from an action with an argument. The command will always be executable and will return a
    ///     successful execution when executed.
    /// </summary>
    /// <param name="action">
    ///     The action to execute when the command is executed. The argument passed to the command will be
    ///     passed to the action.
    /// </param>
    /// <typeparam name="TArgument">The type of the argument passed to the command and the action.</typeparam>
    /// <returns>A command that executes the given action with an argument.</returns>
    public static ICommand<TArgument> FromAction<TArgument>(Action<TArgument> action)
    {
        return new ActionCommand<TArgument>(action);
    }

    private sealed class SucceededExecution : ICommandExecution
    {
        public Status Status => Status.Succeeded;

        public Single? Progress => null;

        public void Subscribe(PropertyID property, IObserver observer) {}

        public void Unsubscribe(PropertyID property, IObserver observer) {}

        public void Dispose()
        {
            // Nothing to dispose of.
        }
    }

    private sealed class ActionCommand(Action action) : ICommand<Object>
    {
        public Boolean CanExecute(Object argument)
        {
            return true;
        }

        public ICommandExecution Execute(Object argument)
        {
            action();

            return Succeeded;
        }
    }

    private sealed class ActionCommand<TArgument>(Action<TArgument> action) : ICommand<TArgument>
    {
        public Boolean CanExecute(TArgument argument)
        {
            return true;
        }

        public ICommandExecution Execute(TArgument argument)
        {
            action(argument);

            return Succeeded;
        }
    }
}
