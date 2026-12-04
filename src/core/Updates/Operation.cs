// <copyright file="Operation.cs" company="VoxelGame">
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
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Microsoft.Extensions.Logging;
using VoxelGame.Core.App;
using VoxelGame.Core.Utilities;
using VoxelGame.Logging;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.Core.Updates;

/// <summary>
///     An operation is similar to a task but runs at least partially on the main thread.
///     This means that it is only considered completed after both the actual work has completed and the main thread has
///     detected this.
///     The work itself might run on a background thread.
/// </summary>
/// <seealso cref="Future" />
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "The cancellation source is disposed when the operation completes.")]
public abstract partial class Operation
{
    private readonly TaskCompletionSource<Result> work = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly CancellationTokenSource cancellation = new();
    private readonly CancellationToken cancellationToken;

    private List<Action>? completionCallbacks = [];

    /// <summary>
    ///     Creates an operation that starts when it is added to its dispatch.
    /// </summary>
    /// <param name="dispatch">The update dispatch for which this operation is created.</param>
    /// <param name="previous">The operation this operation continues, if any.</param>
    protected Operation(UpdateDispatch dispatch, Operation? previous = null)
    {
        Dispatch = dispatch;
        Previous = previous;

        cancellationToken = cancellation.Token;
    }

    /// <summary>
    ///     Creates an operation that is already completed.
    /// </summary>
    /// <param name="dispatch">The update dispatch for which this operation is created.</param>
    /// <param name="result">The result of the operation.</param>
    protected Operation(UpdateDispatch dispatch, Result result) : this(dispatch)
    {
        FinishWork(result);
        Complete(result);
    }

    /// <summary>
    ///     Gets the current status of the operation.
    /// </summary>
    protected Status Status { get; private set; } = Status.Running;

    /// <summary>
    ///     Whether the operation was successful.
    /// </summary>
    public Boolean IsOk => Status == Status.Ok;

    /// <summary>
    ///     Whether the operation failed or was canceled.
    /// </summary>
    public Boolean IsFailedOrCancelled => Status == Status.ErrorOrCancel;

    /// <summary>
    ///     Whether the operation is still running.
    /// </summary>
    public Boolean IsRunning => Status == Status.Running;

    /// <summary>
    ///     Gets the result of the operation, or <see langword="null" /> if the operation is still running.
    /// </summary>
    public Result? Result { get; private set; }

    /// <summary>
    ///     The update dispatch for which this operation is created.
    /// </summary>
    internal UpdateDispatch Dispatch { get; }

    /// <summary>
    ///     The operation this operation continues, if any.
    /// </summary>
    protected Operation? Previous { get; }

    /// <summary>
    ///     Gets the result of the work once it has finished, even before the main thread has detected this.
    /// </summary>
    protected internal Task<Result> Work => work.Task;

    /// <summary>
    ///     The token that is canceled when <see cref="Cancel" /> is called on this operation or on a continuation of it.
    /// </summary>
    protected CancellationToken Token => cancellationToken;

    /// <summary>
    ///     Starts the operation.
    /// </summary>
    internal void Start()
    {
        Run();
    }

    /// <summary>
    ///     Completes the operation if its work has finished.
    /// </summary>
    internal void Update()
    {
        if (!IsRunning)
            return;

        if (CheckCompletion() is {} result)
            Complete(result);
    }

    /// <summary>
    ///     Starts working on the operation.
    ///     Is called on the main thread, but not necessarily in the logic update cycle.
    ///     Override it to start work that does not wait for updates.
    /// </summary>
    protected virtual void Run() {}

    /// <summary>
    ///     Checks if the work has finished.
    ///     Is called on the main thread in the logic update cycle.
    ///     Override it to do work on the main thread.
    /// </summary>
    /// <returns>The result of the work, or <see langword="null" /> if the work is still running.</returns>
    protected virtual Result? CheckCompletion()
    {
        return Work.IsCompleted ? Work.Result : null;
    }

    /// <summary>
    ///     Blocks until the work has finished.
    ///     Override it to do the remaining main thread work without waiting for updates.
    /// </summary>
    /// <returns>The result of the work.</returns>
    protected virtual Result DoWait()
    {
        return Work.GetAwaiter().GetResult();
    }

    /// <summary>
    ///     Is called on the main thread after cancellation of a running operation was requested.
    ///     Override it to stop main thread work.
    /// </summary>
    protected virtual void OnCancel() {}

    /// <summary>
    ///     Sets the result of the work.
    ///     Only the first result is used.
    /// </summary>
    /// <param name="result">The result of the work.</param>
    protected void FinishWork(Result result)
    {
        work.TrySetResult(result);
    }

    /// <summary>
    ///     Attempts to cancel the operation.
    ///     Can lead to the operation being canceled, but does not guarantee it.
    ///     A canceled operation is marked as failed.
    ///     Cancelling a continuation also cancels the operations it continues.
    /// </summary>
    public void Cancel()
    {
        Application.ThrowIfNotOnMainThread(this);

        for (Operation? operation = this; operation != null; operation = operation.Previous)
            operation.RequestCancellation();
    }

    private void RequestCancellation()
    {
        if (!IsRunning || cancellationToken.IsCancellationRequested)
            return;

        cancellation.Cancel();

        OnCancel();
    }

    /// <summary>
    ///     Waits for the operation to complete.
    ///     Blocks and runs the main thread work of this operation and the operations it continues until it has completed.
    /// </summary>
    /// <returns>The result of the operation.</returns>
    [MustUseReturnValue]
    public Result Wait()
    {
        Application.ThrowIfNotOnMainThread(this);

        if (Result != null)
            return Result;

        // The work of a continuation awaits the work of the previous operation.
        // If that work only runs during updates, as for deferred operations and coroutines, it never finishes while this thread blocks.
        _ = Previous?.Wait();

        Complete(DoWait());

        return Result!;
    }

    private void Complete(Result result)
    {
        if (Result != null)
            return;

        Result = result;
        Status = result.Switch(() => Status.Ok, _ => Status.ErrorOrCancel);

        cancellation.Dispose();

        List<Action> callbacks = completionCallbacks!;
        completionCallbacks = null;

        foreach (Action callback in callbacks)
            InvokeCompletionCallback(callback);
    }

    /// <summary>
    ///     Adds a callback that runs on the main thread when the operation is completed.
    ///     If the operation is already completed, the callback runs immediately.
    /// </summary>
    /// <param name="callback">The callback.</param>
    /// <param name="token">A cancellation token. If canceled, the callback will not run.</param>
    protected void AddCompletionCallback(Action callback, CancellationToken token)
    {
        Application.ThrowIfNotOnMainThread(this);

        Action guarded = () =>
        {
            if (!token.IsCancellationRequested)
                callback();
        };

        if (completionCallbacks == null)
            InvokeCompletionCallback(guarded);
        else
            completionCallbacks.Add(guarded);
    }

    private static void InvokeCompletionCallback(Action callback)
    {
        try
        {
            callback();
        }
        catch (Exception exception)
        {
            LogCompletionCallbackFailed(logger, exception);
        }
    }

    /// <summary>
    ///     Performs an action directly after the operation has successfully completed.
    ///     Cancelling the returned operation will also cancel this operation.
    ///     Runs on a background thread.
    /// </summary>
    /// <param name="action">The action to perform. Will only run if the operation was successful.</param>
    /// <returns>The operation that runs the action.</returns>
    public Operation Then(Func<CancellationToken, Task> action)
    {
        return Operations.Continue(this, Operations.ReturnVoid(action));
    }

    /// <summary>
    ///     Runs an action when the operation is completed.
    ///     Note that the action will run both when the operation is successful and when it fails or is canceled.
    ///     The action will run on the main thread.
    /// </summary>
    /// <param name="action">The action to run.</param>
    /// <param name="token">A cancellation token. If canceled, the action will not run.</param>
    public void OnCompletionSync(Action<Status> action, CancellationToken token = default)
    {
        AddCompletionCallback(() => action(Status), token);
    }

    /// <summary>
    ///     Performs a group of actions when the operation is completed.
    ///     Note that an action is considered completed even if it failed or was canceled.
    ///     The actions will run on the main thread.
    /// </summary>
    /// <param name="initial">The initial action to run. Will run before the success or fail action.</param>
    /// <param name="success">The action to run if the operation was successful.</param>
    /// <param name="fail">The action to run if the operation failed.</param>
    /// <param name="token">A cancellation token. If canceled, the actions will not run.</param>
    public void OnCompletionSync(Action<Status> initial, Action success, Action<Exception> fail, CancellationToken token = default)
    {
        AddCompletionCallback(() =>
            {
                initial(Status);
                Result!.Switch(success, fail);
            },
            token);
    }

    /// <summary>
    ///     Performs an action when the operation is completed and successful.
    ///     The action will run on the main thread.
    /// </summary>
    /// <param name="action">The action to run.</param>
    /// <param name="token">A cancellation token. If canceled, the action will not run.</param>
    /// <returns>This for chaining.</returns>
    public Operation OnSuccessfulSync(Action action, CancellationToken token = default)
    {
        AddCompletionCallback(() => Result!.Switch(action, _ => {}), token);

        return this;
    }

    /// <summary>
    ///     Performs an action when the operation is completed by error or cancellation.
    ///     The action will run on the main thread.
    /// </summary>
    /// <param name="action">The action to run.</param>
    /// <param name="token">A cancellation token. If canceled, the action will not run.</param>
    public void OnFailedOrCancelledSync(Action<Exception> action, CancellationToken token = default)
    {
        AddCompletionCallback(() => Result!.Switch(() => {}, action), token);
    }

    #region LOGGING

    private static readonly ILogger logger = LoggingHelper.CreateLogger<Operation>();

    [LoggerMessage(EventId = LogID.Operation + 0, Level = LogLevel.Error, Message = "Completion callback of operation failed")]
    private static partial void LogCompletionCallbackFailed(ILogger logger, Exception exception);

    #endregion LOGGING
}

/// <summary>
///     A variant of <see cref="Operation" /> that returns a result.
/// </summary>
/// <typeparam name="T">The type of the result.</typeparam>
public abstract class Operation<T> : Operation
{
    /// <inheritdoc />
    protected Operation(UpdateDispatch dispatch, Operation? previous = null) : base(dispatch, previous) {}

    /// <inheritdoc />
    protected Operation(UpdateDispatch dispatch, Result<T> result) : base(dispatch, result) {}

    /// <summary>
    ///     Gets the result of the operation, or <see langword="null" /> if the operation is still running.
    /// </summary>
    public new Result<T>? Result => (Result<T>?) base.Result;

    /// <inheritdoc cref="Operation.Wait" />
    [MustUseReturnValue]
    public new Result<T> Wait()
    {
        return (Result<T>) base.Wait();
    }

    /// <summary>
    ///     Performs an action directly after the operation has successfully completed.
    ///     Cancelling the returned operation will also cancel this operation.
    ///     Runs on a background thread.
    /// </summary>
    /// <param name="function">The action to perform. Will only run if the operation was successful.</param>
    /// <typeparam name="TNext">The type of the result of the action.</typeparam>
    /// <returns>The operation that runs the action.</returns>
    public Operation<TNext> Then<TNext>(Func<T, CancellationToken, Task<TNext>> function)
    {
        return Operations.Continue(this,
            async token =>
            {
                Result<T> result = (Result<T>) await Work.InAnyContext();

                return await function(result.UnwrapOrThrow(), token).InAnyContext();
            });
    }

    /// <summary>
    ///     Performs a group of actions when the operation is completed.
    ///     All actions will run on the main thread.
    /// </summary>
    /// <param name="initial">The initial action to run. Will run before the success or fail action.</param>
    /// <param name="success">The action to run if the operation was successful.</param>
    /// <param name="fail">The action to run if the operation failed.</param>
    /// <param name="token">A cancellation token. If canceled, the actions will not run.</param>
    public void OnCompletionSync(Action<Status> initial, Action<T> success, Action<Exception> fail, CancellationToken token = default)
    {
        AddCompletionCallback(() =>
            {
                initial(Status);
                Result!.Switch(success, fail);
            },
            token);
    }

    /// <summary>
    ///     Performs a group of actions when the operation is completed.
    ///     All actions will run on the main thread.
    ///     Will throw an exception if the operation was not successful.
    /// </summary>
    /// <param name="initial">The initial action to run. Will run before the success action.</param>
    /// <param name="success">The action to run if the operation was successful.</param>
    /// <param name="token">A cancellation token. If canceled, the actions will not run.</param>
    public void OnCompletionSync(Action<Status> initial, Action<T> success, CancellationToken token = default)
    {
        OnCompletionSync(initial, success, Fail, token);

        static void Fail(Exception exception)
        {
            throw Exceptions.Annotated("Operation failed", exception);
        }
    }

    /// <summary>
    ///     Performs an action when the operation is completed and successful.
    ///     The action will run on the main thread.
    /// </summary>
    /// <param name="action">The action to run.</param>
    /// <param name="token">A cancellation token. If canceled, the action will not run.</param>
    public void OnSuccessfulSync(Action<T> action, CancellationToken token = default)
    {
        AddCompletionCallback(() => Result!.Switch(action, _ => {}), token);
    }
}
