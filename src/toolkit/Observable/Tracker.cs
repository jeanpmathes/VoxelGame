// <copyright file="Tracker.cs" company="VoxelGame">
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
using System.Diagnostics;
using VoxelGame.Annotations.Attributes;
using VoxelGame.Toolkit.Collections;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.Toolkit.Observable;

/// <summary>
///     Records the <see cref="Dependency">dependencies</see> of observable expressions. The dependencies of an
///     expression are the <see cref="PropertyID">observable properties</see> that it reads during evaluation.
///     <see cref="IObservable">Observable objects</see> must report every read of an observable property with
///     <see cref="Track" />.
///
///     To record dependencies, open a scope with <see cref="Begin" />, evaluate the expression, and read
///     <see cref="Scope.Dependencies" /> before disposing the scope. When scopes are nested, only the innermost scope
///     records reads. For code that runs during an evaluation without contributing to its value, such as formatting a
///     value, use <see cref="Untracked()" /> to suppress tracking.
///
///     A tracking scope is an evaluation. During an evaluation, code must not modify observable objects, even inside a
///     non-tracking scope, because changing a dependency during evaluation can trigger unbounded re-evaluation.
/// </summary>
public static class Tracker
{
    [ThreadStatic] private static ThreadState? threadState;

    /// <summary>
    ///     Gets whether the current thread is inside an evaluation, including inside a non-tracking scope nested within a
    ///     tracking scope.
    /// </summary>
    public static Boolean IsEvaluating => threadState?.Evaluations > 0;

    /// <summary>
    ///     Throws if the current thread is inside an evaluation. Observable objects must call this before changing a
    ///     value, because an evaluation must not modify observable objects.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if the current thread is inside an evaluation.</exception>
    public static void ThrowIfEvaluating()
    {
        if (IsEvaluating)
            throw Exceptions.InvalidOperation("Observable objects must not be changed while an observable expression is evaluated.");
    }

    /// <summary>
    ///     Records a read of an observable property in the current tracking scope. Observable objects must call this
    ///     whenever one of their observable properties is read. This method does nothing if no scope is active or the
    ///     current scope is non-tracking. Repeated reads of the same property are recorded once.
    /// </summary>
    /// <param name="source">The observable object that is read.</param>
    /// <param name="property">The property that is read.</param>
    public static void Track(IObservable source, PropertyID property)
    {
        PooledList<Dependency>? reads = threadState?.Reads;

        if (reads == null)
            return;

        Dependency dependency = new(source, property);

        if (!reads.Contains(dependency))
            reads.Add(dependency);
    }

    /// <summary>
    ///     Begins a scope that records reads until it is disposed. This method can also be called inside a non-tracking
    ///     scope.
    /// </summary>
    /// <returns>The scope, which must be disposed on the same thread, in reverse order of creation.</returns>
    public static Scope Begin()
    {
        return Push(PooledList<Dependency>.Rent());
    }

    /// <summary>
    ///     Begins a non-tracking scope in which reads are not recorded by enclosing scopes. While an evaluation is active,
    ///     the evaluation continues inside this scope, so observable objects still must not be modified.
    /// </summary>
    /// <returns>The scope, which must be disposed on the same thread, in reverse order of creation.</returns>
    public static Scope Untracked()
    {
        return Push(reads: null);
    }

    /// <summary>
    ///     Runs a function in a non-tracking scope without recording its reads in enclosing scopes.
    /// </summary>
    /// <param name="state">The state passed to the function.</param>
    /// <param name="function">The function to run.</param>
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

    private static Scope Push(PooledList<Dependency>? reads)
    {
        ThreadState current = threadState ??= new ThreadState();

        Scope scope = new(reads, current.Reads, current.Depth + 1);
        current.Enter(reads);

        return scope;
    }

    private static void Pop(PooledList<Dependency>? reads, PooledList<Dependency>? outerReads, Int32 depth)
    {
        ThreadState current = threadState!;

        Debug.Assert(current.Depth == depth, "Tracking scopes must be disposed in reverse order of creation.");

        current.Exit(reads, outerReads);
        reads?.Dispose();
    }

    private sealed class ThreadState
    {
        /// <summary>
        ///     The number of scopes that are currently open.
        /// </summary>
        public Int32 Depth { get; private set; }

        /// <summary>
        ///     The reads recorded by the current scope, or <see langword="null" /> if there is no scope or the current
        ///     scope is non-tracking.
        /// </summary>
        public PooledList<Dependency>? Reads { get; private set; }

        /// <summary>
        ///     The number of tracking scopes that are currently open.
        /// </summary>
        public Int32 Evaluations { get; private set; }

        public void Enter(PooledList<Dependency>? reads)
        {
            Depth += 1;
            Reads = reads;

            if (reads != null)
                Evaluations += 1;
        }

        public void Exit(PooledList<Dependency>? reads, PooledList<Dependency>? outerReads)
        {
            Depth -= 1;
            Reads = outerReads;

            if (reads != null)
                Evaluations -= 1;
        }
    }

    /// <summary>
    ///     A scope of <see cref="Tracker" />, begun with <see cref="Tracker.Begin" /> or
    ///     <see cref="Tracker.Untracked()" />.
    /// </summary>
    public readonly ref struct Scope
    {
        private readonly PooledList<Dependency>? reads;
        private readonly PooledList<Dependency>? outerReads;
        private readonly Int32 depth;

        /// <summary>
        ///     Creates a scope.
        /// </summary>
        internal Scope(PooledList<Dependency>? reads, PooledList<Dependency>? outerReads, Int32 depth)
        {
            this.reads = reads;
            this.outerReads = outerReads;
            this.depth = depth;
        }

        /// <summary>
        ///     Gets the distinct reads recorded by this scope, in the order of their first read.
        ///     The span is only valid until the next read is recorded or this scope is disposed.
        /// </summary>
        public ReadOnlySpan<Dependency> Dependencies => reads == null ? [] : reads.AsSpan();

        /// <summary>
        ///     Ends the scope and restores the surrounding scope.
        /// </summary>
        public void Dispose()
        {
            if (depth == 0)
                return;

            Pop(reads, outerReads, depth);
        }
    }
}
