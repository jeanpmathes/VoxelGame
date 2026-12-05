// <copyright file="EngineParameter.cs" company="VoxelGame">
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

namespace VoxelGame.Client.Visuals;

/// <summary>
///     A rendering parameter of the <see cref="Engine" /> exposed by <see cref="EngineConfiguration" />.
///     <see cref="EngineConfiguration.Reset" /> restores the parameter to its default value.
/// </summary>
/// <typeparam name="T">The type of the parameter value.</typeparam>
public sealed class EngineParameter<T>
{
    private readonly Action<T> apply;
    private readonly T defaultValue;

    internal EngineParameter(T defaultValue, Action<T> apply)
    {
        this.defaultValue = defaultValue;
        this.apply = apply;

        Value = defaultValue;
    }

    /// <summary>
    ///     Gets the current value of the parameter.
    /// </summary>
    public T Value { get; private set; }

    /// <summary>
    ///     Sets <see cref="Value" /> and applies it to the <see cref="Engine" />.
    /// </summary>
    /// <param name="value">The new parameter value.</param>
    public void Set(T value)
    {
        Value = value;
        apply(value);
    }

    internal void Reset()
    {
        Set(defaultValue);
    }
}
