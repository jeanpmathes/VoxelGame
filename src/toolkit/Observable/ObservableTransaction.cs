// <copyright file="ObservableTransaction.cs" company="VoxelGame">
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
using System.Runtime.ExceptionServices;
using VoxelGame.Toolkit.Collections;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.Toolkit.Observable;

/// <summary>
///     Defers updates scheduled with <see cref="ScheduleUpdate" /> until the outermost transaction ends.
///     <see cref="IObserver.OnChanged" /> still runs immediately for each change. A
///     <see cref="ICachingObserver">caching observer</see> marks itself outdated when notified and schedules one update,
///     so its value is recomputed once after all changes of the outermost transaction.
///     Without an enclosing transaction, updates scheduled for a change run immediately after it. Open a transaction
///     around multiple changes to batch their updates.
/// </summary>
public static class ObservableTransaction
{
    private const Int32 MaximumUpdates = 1_000_000;

    [ThreadStatic] private static ThreadState? threadState;

    /// <summary>
    ///     Gets whether a transaction is open on the current thread, including while its scheduled updates run.
    /// </summary>
    public static Boolean IsActive => threadState?.Depth > 0;

    /// <summary>
    ///     Begins a transaction on the current thread. When the outermost transaction ends, scheduled updates run. If
    ///     one update throws, that exception is rethrown; if multiple updates throw, an <see cref="AggregateException" />
    ///     is thrown. If both the transaction body and an update throw, only the update exception is thrown.
    /// </summary>
    /// <returns>The transaction scope, which must be disposed on the same thread, in reverse order of creation.</returns>
    public static Scope Begin()
    {
        ThreadState current = threadState ??= new ThreadState();

        current.Depth += 1;

        return new Scope(current.Depth);
    }

    /// <summary>
    ///     Schedules an update of an observer to run when the outermost transaction ends. This method must be called
    ///     inside an active transaction (which is always the case during <see cref="IObserver.OnChanged" />). Repeated
    ///     calls for the same observer are not deduplicated; callers should guard against scheduling twice.
    /// </summary>
    /// <param name="observer">The observer to update.</param>
    /// <exception cref="InvalidOperationException">Thrown if no transaction is open on the current thread.</exception>
    public static void ScheduleUpdate(ICachingObserver observer)
    {
        if (!IsActive)
            throw Exceptions.InvalidOperation("Updates can only be scheduled during a transaction.");

        threadState!.AddPendingUpdate(observer);
    }

    private static void End()
    {
        ThreadState current = threadState!;

        if (current.Depth > 1 || current.IsRunningUpdates)
        {
            current.Depth -= 1;

            return;
        }

        current.IsRunningUpdates = true;

        try
        {
            RunPendingUpdates(current);
        }
        finally
        {
            current.ReleasePendingUpdates();
            current.IsRunningUpdates = false;
            current.Depth = 0;
        }
    }

    private static void RunPendingUpdates(ThreadState current)
    {
        List<Exception>? exceptions = null;

        // An update can change observable objects again, which schedules further updates.
        // They are added to the end of the buffer, so this loop runs them as well.
        for (Int32 index = 0; index < current.PendingUpdateCount; index++)
        {
            if (index >= MaximumUpdates)
            {
                exceptions ??= [];
                exceptions.Add(Exceptions.InvalidOperation("A transaction did not finish, because its updates kept causing further changes. This usually means that there is a cycle."));

                break;
            }

            try
            {
                current.GetPendingUpdate(index).Update();
            }
            catch (Exception exception)
            {
                exceptions ??= [];
                exceptions.Add(exception);
            }
        }

        if (exceptions == null)
            return;

        if (exceptions.Count == 1)
            ExceptionDispatchInfo.Throw(exceptions[0]);

        throw new AggregateException(exceptions);
    }

    private sealed class ThreadState
    {
        private GrowableBuffer<ICachingObserver> pendingUpdates;

        /// <summary>
        ///     The number of transactions that are currently open.
        /// </summary>
        public Int32 Depth { get; set; }

        /// <summary>
        ///     Whether the scheduled updates of the outermost transaction are currently running.
        /// </summary>
        public Boolean IsRunningUpdates { get; set; }

        /// <summary>
        ///     The number of updates scheduled for the end of the outermost transaction.
        /// </summary>
        public Int32 PendingUpdateCount => pendingUpdates.Count;

        public void AddPendingUpdate(ICachingObserver observer)
        {
            pendingUpdates.Add(observer);
        }

        public ICachingObserver GetPendingUpdate(Int32 index)
        {
            return pendingUpdates.AsSpan()[index];
        }

        public void ReleasePendingUpdates()
        {
            pendingUpdates.Release();
        }
    }

    /// <summary>
    ///     The scope of a transaction, begun with <see cref="ObservableTransaction.Begin" />.
    /// </summary>
    public readonly ref struct Scope
    {
        private readonly Int32 level;

        /// <summary>
        ///     Creates a transaction scope.
        /// </summary>
        internal Scope(Int32 level)
        {
            this.level = level;
        }

        /// <summary>
        ///     Ends the transaction. Ending the outermost transaction runs all scheduled updates.
        /// </summary>
        public void Dispose()
        {
            if (level == 0)
                return;

            Debug.Assert(threadState?.Depth == level, "Transaction scopes must be disposed in reverse order of creation.");

            End();
        }
    }
}
