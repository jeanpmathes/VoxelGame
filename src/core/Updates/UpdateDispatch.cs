// <copyright file="UpdateDispatch.cs" company="VoxelGame">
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
using Microsoft.Extensions.Logging;
using VoxelGame.Core.App;
using VoxelGame.Core.Profiling;
using VoxelGame.Core.Utilities;
using VoxelGame.Logging;
using VoxelGame.Toolkit.Utilities;
using Thread = System.Threading.Thread;

namespace VoxelGame.Core.Updates;

/// <summary>
///     Starts operations and updates them until they are completed.
/// </summary>
public class UpdateDispatch : ApplicationComponent
{
    #region LOGGING

    private static readonly ILogger logger = LoggingHelper.CreateLogger<UpdateDispatch>();

    #endregion LOGGING

    private readonly List<Operation> operations = [];

    private Boolean isUpdating;

    /// <summary>
    ///     Creates a new update dispatch instance.
    /// </summary>
    /// <param name="singleton">Whether to make this the singleton instance.</param>
    /// <param name="application">The application instance.</param>
    public UpdateDispatch(Boolean singleton, Application application) : base(application)
    {
        if (singleton)
            Instance = this;
    }

    /// <summary>
    ///     The name of this dispatch, used for debugging and logging purposes.
    /// </summary>
    public virtual String Name => "Operations";

    /// <summary>
    ///     The singleton instance of the operation update dispatch.
    /// </summary>
    public static UpdateDispatch? Instance { get; private set; }

    /// <summary>
    ///     Adds an operation and starts it.
    /// </summary>
    /// <param name="operation">The operation to add.</param>
    internal void Add(Operation operation)
    {
        Application.ThrowIfNotOnMainThread(this);
        ExceptionTools.ThrowIfDisposed(disposed);

        operations.Add(operation);

        operation.Start();
    }

    private void Update()
    {
        if (isUpdating)
            throw Exceptions.InvalidOperation("Cannot update the dispatch while it is updating.");

        isUpdating = true;

        try
        {
            // Completion callbacks can add operations, so the loop cannot use an enumerator.
            // ReSharper disable once ForCanBeConvertedToForeach
            for (Int32 index = 0; index < operations.Count; index++)
                operations[index].Update();
        }
        finally
        {
            operations.RemoveAll(static operation => !operation.IsRunning);

            isUpdating = false;
        }
    }

    /// <summary>
    ///     Sets up a mock instance for testing.
    ///     It will override the singleton instance.
    /// </summary>
    public static void SetUpMockInstance()
    {
        Instance = new UpdateDispatch(singleton: true, Application.Instance);
    }

    /// <summary>
    ///     Tries cancelling all currently running operations.
    ///     Note that operations can ignore this.
    /// </summary>
    public void CancelAll()
    {
        Application.ThrowIfNotOnMainThread(this);

        // Cancelling a coroutine disposes its iterator, which can start new operations, so the loop cannot use an enumerator.
        // ReSharper disable once ForCanBeConvertedToForeach
        for (Int32 index = 0; index < operations.Count; index++)
            operations[index].Cancel();
    }

    /// <summary>
    ///     Waits for all operations to complete, including operations added while waiting.
    ///     Must be called from the main thread.
    ///     This will block the current thread.
    ///     Make sure to call this only in the logic update cycle.
    /// </summary>
    public void CompleteAll()
    {
        Application.ThrowIfNotOnMainThread(this);

        while (operations.Count > 0)
        {
            Update();
            Thread.Yield();
        }
    }

    /// <summary>
    ///     Tries cancelling all operations and waits for them to complete.
    ///     Operations added while waiting are canceled as well.
    ///     Must be called from the main thread.
    ///     This will block the current thread.
    /// </summary>
    public void CancelAndCompleteAll()
    {
        Application.ThrowIfNotOnMainThread(this);

        while (operations.Count > 0)
        {
            CancelAll();
            Update();
            Thread.Yield();
        }
    }

    /// <inheritdoc />
    public override void OnLogicUpdate(Delta delta, Timer? timer)
    {
        using (logger.BeginTimedSubScoped(Name, timer))
        {
            Update();
        }
    }

    #region DISPOSABLE

    private Boolean disposed;

    /// <inheritdoc />
    protected override void Dispose(Boolean disposing)
    {
        if (disposed)
            return;

        if (disposing)
        {
            CompleteAll();

            if (ReferenceEquals(Instance, this))
                Instance = null;
        }

        disposed = true;

        base.Dispose(disposing);
    }

    #endregion DISPOSABLE
}
