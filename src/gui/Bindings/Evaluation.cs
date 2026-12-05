// <copyright file="Evaluation.cs" company="VoxelGame">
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
using System.Collections.Generic;
using System.Diagnostics;
using VoxelGame.Annotations.Attributes;
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     Records reads and remembers <see cref="Property">property</see> values during the evaluation of GUI expressions.
///     An evaluation records what an expression reads as <see cref="Dependency">dependencies</see>, so the result can
///     be updated when a dependency changes. An evaluation also remembers the values of properties evaluated during that
///     evaluation.
///     During an outermost evaluation, each property of a <see cref="PropertyHost">host</see> is evaluated at most
///     once, and later reads of that property reuse the remembered value. Without remembered values, a value reached
///     along several paths would be evaluated once per path, and the number of paths can grow exponentially with tree
///     depth. Ending the outermost evaluation or changing a property discards all remembered values.
///     During an evaluation, code must not change <see cref="IObservable">observable objects</see>, so remembered
///     values stay valid. Inside an <see cref="Untracked()">untracked scope</see>, code can change observable objects
///     even while an outer evaluation runs. A property change inside an untracked scope discards all remembered values,
///     but a change of another observable object does not.
///     This class builds on <see cref="Tracker" />. GUI code should use this class instead of <see cref="Tracker" />.
/// </summary>
internal static class Evaluation
{
    [ThreadStatic] private static State? threadState;

    /// <summary>
    ///     Begins an evaluation that records reads until the returned <see cref="Scope" /> is disposed. When evaluations
    ///     are nested, only the innermost evaluation records reads. This method can also be called inside an
    ///     <see cref="Untracked()">untracked scope</see>.
    /// </summary>
    /// <returns>
    ///     The evaluation scope. The caller must dispose the scope on the same thread in reverse order of creation.
    /// </returns>
    public static Scope Begin()
    {
        State current = threadState ??= new State();

        Tracker.Scope tracking = Tracker.Begin();

        current.Depth += 1;

        return new Scope(current.Depth, tracking);
    }

    /// <summary>
    ///     Begins an untracked scope in which reads are not recorded. While an evaluation is active, property reads inside
    ///     the untracked scope still reuse remembered values, and evaluated property values are still remembered for that
    ///     evaluation.
    /// </summary>
    /// <returns>
    ///     The untracked scope. The caller must dispose the scope on the same thread in reverse order of creation.
    /// </returns>
    public static Scope Untracked()
    {
        return new Scope(depth: 0, Tracker.Untracked());
    }

    /// <summary>
    ///     Evaluates a function inside an <see cref="Untracked()">untracked scope</see> without recording reads.
    /// </summary>
    /// <param name="state">The state passed to the function.</param>
    /// <param name="function">The function to evaluate.</param>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <returns>The result of the function.</returns>
    public static TResult Untracked<TState, TResult>(TState state, [StaticDelegateOnly] Func<TState, TResult> function)
    {
        using (Untracked())
        {
            return function(state);
        }
    }

    /// <summary>
    ///     Throws if the current thread is recording reads. A <see cref="PropertyHost">host</see> must call this method
    ///     before changing a <see cref="Property">property</see> value, because code running during an evaluation must not
    ///     change <see cref="IObservable">observable objects</see>.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if the current thread is recording reads.</exception>
    public static void ThrowIfRecording()
    {
        Tracker.ThrowIfTracking();
    }

    /// <summary>
    ///     Records a read of a property in the current evaluation. This method does nothing when no evaluation is active or
    ///     when the current scope is an <see cref="Untracked()">untracked scope</see>.
    /// </summary>
    /// <param name="host">The host of the property.</param>
    /// <param name="property">The property that is read.</param>
    public static void Read(PropertyHost host, PropertyID property)
    {
        Tracker.Track(host, property);
    }

    /// <summary>
    ///     Gets the remembered value of a property for the current outermost evaluation.
    /// </summary>
    /// <param name="host">The host of the property.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The remembered value, if a value is remembered.</param>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <returns><see langword="true" /> if a value is remembered; otherwise, <see langword="false" />.</returns>
    public static Boolean TryGetRemembered<T>(PropertyHost host, PropertyID property, out T value)
    {
        if (threadState is {Depth: > 0})
            return RememberedValues<T>.TryGet(host, property, out value);

        value = default!;

        return false;
    }

    /// <summary>
    ///     Remembers the value of a property for later reads within the current outermost evaluation. When evaluating a
    ///     property in a <see cref="Scope" />, the caller should call this method after that scope ends, so the value is
    ///     remembered only when an outer evaluation is active. When no evaluation is active, this method does nothing.
    /// </summary>
    /// <param name="host">The host of the property.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The value to remember.</param>
    /// <typeparam name="T">The type of the value.</typeparam>
    public static void Remember<T>(PropertyHost host, PropertyID property, T value)
    {
        if (threadState is not {Depth: > 0} current)
            return;

        RememberedValues<T>.Add(current, host, property, value);
    }

    /// <summary>
    ///     Discards all remembered values of the current outermost evaluation. Code that notifies a
    ///     <see cref="Property">property</see> change must call this method so an active evaluation does not reuse
    ///     outdated remembered values. When no evaluation is active, this method does nothing.
    /// </summary>
    public static void Discard()
    {
        if (threadState is {Depth: > 0} current)
            current.DiscardValues();
    }

    private static void End(Int32 depth)
    {
        State current = threadState!;

        Debug.Assert(current.Depth == depth, "Evaluation scopes must be disposed in reverse order of creation.");

        current.Depth = depth - 1;

        if (current.Depth == 0)
            current.DiscardValues();
    }

    /// <summary>
    ///     An evaluation scope begun with <see cref="Begin" /> or an untracked scope begun with
    ///     <see cref="Untracked()" />. The caller must dispose a scope on the same thread in reverse order of creation.
    /// </summary>
    public readonly ref struct Scope
    {
        private readonly Int32 depth;
        private readonly Tracker.Scope tracking;

        internal Scope(Int32 depth, Tracker.Scope tracking)
        {
            this.depth = depth;
            this.tracking = tracking;
        }

        /// <inheritdoc cref="Tracker.Scope.Dependencies" />
        public ReadOnlySpan<Dependency> Dependencies => tracking.Dependencies;

        /// <summary>
        ///     Ends this scope and restores the surrounding scope. Ending the outermost evaluation discards all remembered
        ///     values.
        /// </summary>
        public void Dispose()
        {
            try
            {
                tracking.Dispose();
            }
            finally
            {
                if (depth > 0)
                    End(depth);
            }
        }
    }

    private interface IRememberedValues
    {
        void Clear();
    }

    private sealed class State
    {
        private readonly List<IRememberedValues> used = [];

        public Int32 Depth { get; set; }

        public void Use(IRememberedValues values)
        {
            used.Add(values);
        }

        public void DiscardValues()
        {
            foreach (IRememberedValues values in used)
                values.Clear();

            used.Clear();
        }
    }

    private sealed class RememberedValues<T> : IRememberedValues
    {
        [ThreadStatic] private static RememberedValues<T>? instance;

        private readonly Dictionary<(PropertyHost, PropertyID), T> entries = new(HostPropertyComparer.Shared);

        public void Clear()
        {
            entries.Clear();
        }

        public static Boolean TryGet(PropertyHost host, PropertyID property, out T value)
        {
            if (instance is {entries.Count: > 0} current)
                return current.entries.TryGetValue((host, property), out value!);

            value = default!;

            return false;
        }

        public static void Add(State evaluation, PropertyHost host, PropertyID property, T value)
        {
            RememberedValues<T> current = instance ??= new RememberedValues<T>();

            if (current.entries.Count == 0)
                evaluation.Use(current);

            current.entries[(host, property)] = value;
        }
    }
}
