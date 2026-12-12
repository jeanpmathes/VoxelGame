// <copyright file="Binding.cs" company="VoxelGame">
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
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     Creates <see cref="Binding{T}">bindings</see>.
/// </summary>
public static class Binding
{
    /// <summary>
    ///     Creates a binding that provides a constant value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <returns>The binding.</returns>
    public static Binding<T> Constant<T>(T value)
    {
        return new ConstantBinding<T>(value);
    }

    /// <summary>
    ///     Creates a binding to an observable expression.
    /// </summary>
    /// <param name="state">The state passed to the getter. It must not be an expression as it is not observed.</param>
    /// <param name="getter">The observable expression, which computes the value from the state.</param>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <returns>The binding.</returns>
    public static Binding<T> Observe<TState, T>([VariableOnly] TState state, [StaticDelegateOnly] Func<TState, T> getter)
    {
        return new OneWayBinding<TState, T>(state, getter);
    }

    /// <summary>
    ///     Creates a binding to an observable expression with two states.
    /// </summary>
    /// <param name="first">The first state passed to the getter. It must not be an expression as it is not observed.</param>
    /// <param name="second">The second state passed to the getter. It must not be an expression as it is not observed.</param>
    /// <param name="getter">The observable expression, which computes the value from the states.</param>
    /// <typeparam name="TFirst">The type of the first state.</typeparam>
    /// <typeparam name="TSecond">The type of the second state.</typeparam>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <returns>The binding.</returns>
    public static Binding<T> Observe<TFirst, TSecond, T>(
        [VariableOnly] TFirst first,
        [VariableOnly] TSecond second,
        [StaticDelegateOnly] Func<TFirst, TSecond, T> getter)
    {
        (TFirst, TSecond, Func<TFirst, TSecond, T>) state = (first, second, getter);

        return Observe(state, static s => s.Item3(s.Item1, s.Item2));
    }

    /// <summary>
    ///     Creates a binding to an observable expression with three states.
    /// </summary>
    /// <param name="first">The first state passed to the getter. It must not be an expression as it is not observed.</param>
    /// <param name="second">The second state passed to the getter. It must not be an expression as it is not observed.</param>
    /// <param name="third">The third state passed to the getter. It must not be an expression as it is not observed.</param>
    /// <param name="getter">The observable expression, which computes the value from the states.</param>
    /// <typeparam name="TFirst">The type of the first state.</typeparam>
    /// <typeparam name="TSecond">The type of the second state.</typeparam>
    /// <typeparam name="TThird">The type of the third state.</typeparam>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <returns>The binding.</returns>
    public static Binding<T> Observe<TFirst, TSecond, TThird, T>(
        [VariableOnly] TFirst first,
        [VariableOnly] TSecond second,
        [VariableOnly] TThird third,
        [StaticDelegateOnly] Func<TFirst, TSecond, TThird, T> getter)
    {
        (TFirst, TSecond, TThird, Func<TFirst, TSecond, TThird, T>) state = (first, second, third, getter);

        return Observe(state, static s => s.Item4(s.Item1, s.Item2, s.Item3));
    }

    /// <summary>
    ///     Creates a two-way binding to a property of a target object, for example
    ///     <c>Binding.Access(target, static t => t.A.B)</c>. The <c>AccessInterceptorGenerator</c> generates the setter at
    ///     compile time.
    /// 
    ///     The getter must be a chain of property accesses that starts at its parameter. Each intermediate property must
    ///     have a reference type, and the last property must have a setter that is not init-only and can be assigned a
    ///     value of type <typeparamref name="TValue" />.
    ///     <typeparamref name="TTarget" /> and <typeparamref name="TValue" /> must be accessible from the calling
    ///     assembly. A property, getter or setter that is not accessible must be declared by a class that is not generic,
    ///     and the type of that property must be accessible. The generator reports any other getter as an error.
    /// </summary>
    /// <param name="target">
    ///     The target object. The argument must not be an expression as it is not observed.
    /// </param>
    /// <param name="getter">The getter that reads the property from the target.</param>
    /// <typeparam name="TTarget">The type of the target. It must be a reference type as otherwise writes to the target would be lost.</typeparam>
    /// <typeparam name="TValue">The type of the property.</typeparam>
    /// <returns>The binding.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the call was not intercepted at compile time.</exception>
    public static Binding<TValue> Access<TTarget, TValue>(
        [VariableOnly] TTarget target,
        [StaticDelegateOnly] Func<TTarget, TValue> getter) where TTarget : class
    {
        throw Exceptions.InvalidOperation("Binding.Access must be intercepted by AccessInterceptorGenerator at compile time.");
    }

    /// <summary>
    ///     Creates a two-way binding from a getter and a setter. Use it when the getter does not meet the requirements of
    ///     <see cref="Access{TTarget, TValue}(TTarget, Func{TTarget, TValue})" />.
    /// </summary>
    /// <param name="target">
    ///     The target object passed to the getter and the setter. The argument must not be an expression as it is not observed.
    /// </param>
    /// <param name="getter">The getter that reads the value from the target.</param>
    /// <param name="setter">The setter that writes the value to the target.</param>
    /// <typeparam name="TTarget">The type of the target.</typeparam>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <returns>The binding.</returns>
    public static Binding<TValue> Access<TTarget, TValue>(
        [VariableOnly] TTarget target,
        [StaticDelegateOnly] Func<TTarget, TValue> getter,
        [StaticDelegateOnly] Action<TTarget, TValue> setter) where TTarget : class
    {
        return new TwoWayBinding<TTarget, TValue>(target, getter, setter);
    }
}

/// <summary>
///     Computes a value from an observable expression and notifies subscribers when that value changes. A two-way
///     binding can also write a value back to its target. Create bindings with <see cref="Binding" />.
/// </summary>
/// <typeparam name="T">The type of the value.</typeparam>
public abstract class Binding<T> : IBinding<T>
{
    private protected Binding() {}

    /// <summary>
    ///     Whether this is a two-way binding, which can write a value back to its target.
    /// </summary>
    public virtual Boolean CanWrite => false;

    /// <inheritdoc />
    public abstract T GetValue();

    /// <summary>
    ///     Writes a value back to the target of a two-way binding.
    /// </summary>
    /// <param name="value">The value to write.</param>
    /// <exception cref="InvalidOperationException">Thrown if the binding is not a two-way binding.</exception>
    public virtual void SetValue(T value)
    {
        throw Exceptions.InvalidOperation("Binding is read-only.");
    }

    /// <summary>
    ///     Registers a callback that is called when the value of the binding changes. Subscribing does not call the callback.
    ///     When the observable properties that the binding reads change inside a
    ///     <see cref="VoxelGame.Toolkit.Observable.ObservableTransaction">transaction</see>, the callback is called only when
    ///     the outermost transaction ends. If the value of the binding is the same after these changes as before, the
    ///     callback is not called.
    /// </summary>
    /// <param name="state">The state passed to the callback.</param>
    /// <param name="onChanged">The callback. It receives the state, the old value and the new value.</param>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <returns>The subscription. Dispose it to remove the callback.</returns>
    public virtual IDisposable Subscribe<TState>(TState state, [StaticDelegateOnly] Action<TState, T, T> onChanged)
    {
        return new BindingSubscription<TState, T>(this, state, onChanged);
    }

    /// <inheritdoc />
    public override String ToString()
    {
        return $"{{{Evaluation.Untracked(this, static binding => binding.GetValue())?.ToString()}}}";
    }
}
