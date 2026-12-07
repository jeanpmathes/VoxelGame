// <copyright file="MissedOptimizationException.cs" company="VoxelGame">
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

namespace VoxelGame.Toolkit.Utilities;

/// <summary>
///     The exception thrown when code does not use an available optimization. The code still behaves correctly, so throw
///     this exception only in debug builds.
/// </summary>
public sealed class MissedOptimizationException : Exception
{
    /// <summary>
    ///     Creates a new <see cref="MissedOptimizationException" />.
    /// </summary>
    /// <param name="message">The message describing the missed optimization.</param>
    public MissedOptimizationException(String message) : base(message) {}
}
