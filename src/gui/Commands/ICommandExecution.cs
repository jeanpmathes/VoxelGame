// <copyright file="ICommandExecution.cs" company="VoxelGame">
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
///     Represents the execution of a command.
/// </summary>
public interface ICommandExecution : IObservable, IDisposable
{
    /// <summary>
    ///     The status of the command execution.
    /// </summary>
    public Status Status { get; }

    /// <summary>
    ///     The progress of the command execution, as a value between 0 and 1, or <see langword="null" /> if the command does
    ///     not report progress.
    /// </summary>
    public Single? Progress { get; }
}
