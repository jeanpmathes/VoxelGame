// <copyright file="Observation.cs" company="VoxelGame">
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

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     An observation calls a callback when the value that an observable expression computes from a target object
///     changes. Create an observation with <see cref="ObservationExtensions.Observe{T,TValue}" />. Dispose the
///     observation to stop the callbacks.
/// </summary>
/// <typeparam name="T">The type of the target object.</typeparam>
public sealed class Observation<T> : IDisposable where T : class
{
    private IDisposable? subscription;

    internal Observation(T target, IDisposable subscription)
    {
        this.subscription = subscription;

        Target = target;
    }

    /// <summary>
    ///     The observed target object.
    /// </summary>
    public T Target { get; }

    #region DISPOSABLE

    /// <inheritdoc />
    public void Dispose()
    {
        subscription?.Dispose();
        subscription = null;
    }

    #endregion DISPOSABLE
}

/// <summary>
///     Extension methods to observe the values that observable expressions compute from objects.
/// </summary>
public static class ObservationExtensions
{
    /// <summary>
    ///     Observes the value that an observable expression computes from the target object. The callback is called when the
    ///     value changes, as described in <see cref="Binding{T}.Subscribe{TState}" />.
    /// </summary>
    /// <param name="target">
    ///     The target object. The argument must not be an expression as it is not observed.
    /// </param>
    /// <param name="getter">The getter that computes the value from the target object.</param>
    /// <param name="onChanged">The callback. It receives the old value and the new value.</param>
    /// <typeparam name="T">The type of the target object.</typeparam>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <returns>The observation.</returns>
    public static Observation<T> Observe<T, TValue>(
        [VariableOnly] this T target,
        [StaticDelegateOnly] Func<T, TValue> getter,
        Action<TValue, TValue> onChanged)
        where T : class
    {
        IDisposable subscription = Binding.Observe(target, getter).Subscribe(onChanged, static (callback, oldValue, newValue) => callback(oldValue, newValue));

        return new Observation<T>(target, subscription);
    }
}
