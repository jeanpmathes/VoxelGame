// <copyright file="Bindings.cs" company="VoxelGame">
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

namespace VoxelGame.GUI.Bindings;

// To reduce allocations, the bindings explicitly store the state.
// This allows us to omit the closure allocation.

/// <summary>
///     A binding to a constant value.
/// </summary>
internal sealed class ConstantBinding<T>(T constant) : Binding<T>
{
    public override T GetValue()
    {
        return constant;
    }

    public override IDisposable Subscribe<TState>(TState state, Action<TState, T, T> onChanged)
    {
        return EmptySubscription.Instance;
    }
}

file sealed class EmptySubscription : IDisposable
{
    public static EmptySubscription Instance { get; } = new();

    public void Dispose() {}
}

/// <summary>
///     A binding that computes its value with an observable expression on a state.
/// </summary>
internal sealed class OneWayBinding<TState, T>(TState state, Func<TState, T> getter) : Binding<T>
{
    public override T GetValue()
    {
        return getter(state);
    }
}

/// <summary>
///     A two-way binding to a property of a target object.
/// </summary>
internal sealed class TwoWayBinding<TTarget, TValue>(
    TTarget target,
    Func<TTarget, TValue> getter,
    Action<TTarget, TValue> setter) : Binding<TValue>
{
    public override Boolean CanWrite => true;

    public override TValue GetValue()
    {
        return getter(target);
    }

    public override void SetValue(TValue value)
    {
        setter(target, value);
    }
}
