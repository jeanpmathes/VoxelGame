// <copyright file="Operations.cs" company="VoxelGame">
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
using System.Threading;
using System.Threading.Tasks;
using VoxelGame.Core.Utilities;
using VoxelGame.Toolkit.Utilities;
using Void = VoxelGame.Toolkit.Utilities.Void;

namespace VoxelGame.Core.Updates;

/// <summary>
///     Utility class to work with operations.
/// </summary>
public static partial class Operations
{
    /// <summary>
    ///     Launches an action as an operation.
    ///     The action should be async code.
    ///     It will run on a background thread.
    /// </summary>
    /// <param name="action">The action to run.</param>
    /// <param name="dispatch">The dispatch to use for the operation. If <see langword="null" />, the singleton dispatch will be used.</param>
    /// <returns>The operation.</returns>
    public static Operation Launch(Func<CancellationToken, Task> action, UpdateDispatch? dispatch = null)
    {
        return Launch(ReturnVoid(action), dispatch);
    }

    /// <summary>
    ///     Launches a function as an operation.
    ///     The function should be async code.
    ///     The result will be available when the operation is finished.
    /// </summary>
    /// <param name="function">The function to run.</param>
    /// <param name="dispatch">The dispatch to use for the operation. If <see langword="null" />, the singleton dispatch will be used.</param>
    /// <returns>The operation.</returns>
    public static Operation<T> Launch<T>(Func<CancellationToken, Task<T>> function, UpdateDispatch? dispatch = null)
    {
        return Start(new TaskOperation<T>(GetDispatch(dispatch), function));
    }

    /// <summary>
    ///     Creates an operation that is done immediately.
    /// </summary>
    /// <param name="dispatch">The dispatch to use for the operation. If <see langword="null" />, the singleton dispatch will be used.</param>
    /// <returns>The operation.</returns>
    public static Operation CreateDone(UpdateDispatch? dispatch = null)
    {
        return CreateDone(Void.Instance, dispatch);
    }

    /// <summary>
    ///     Creates an operation that is done immediately.
    /// </summary>
    /// <param name="result">The result of the operation.</param>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="dispatch">The dispatch to use for the operation. If <see langword="null" />, the singleton dispatch will be used.</param>
    /// <returns>The operation.</returns>
    public static Operation<T> CreateDone<T>(T result, UpdateDispatch? dispatch = null)
    {
        return new CompletedOperation<T>(GetDispatch(dispatch), result);
    }

    /// <summary>
    ///     Creates an operation that runs until the given action is called.
    ///     Waiting for it blocks until another thread calls the action.
    /// </summary>
    /// <param name="complete">The action that completes the operation successfully.</param>
    /// <param name="dispatch">The dispatch to use for the operation. If <see langword="null" />, the singleton dispatch will be used.</param>
    /// <returns>The operation.</returns>
    public static Operation CreatePending(out Action complete, UpdateDispatch? dispatch = null)
    {
        PendingOperation operation = new(GetDispatch(dispatch));

        complete = operation.Finish;

        return Start(operation);
    }

    /// <summary>
    ///     Starts an operation that runs a function after the work of another operation has finished successfully.
    /// </summary>
    internal static Operation<T> Continue<T>(Operation previous, Func<CancellationToken, Task<T>> function)
    {
        return Start(new TaskOperation<T>(previous.Dispatch, function, previous));
    }

    /// <summary>
    ///     Gets the given dispatch, or the singleton dispatch if none is given.
    /// </summary>
    internal static UpdateDispatch GetDispatch(UpdateDispatch? dispatch)
    {
        return dispatch ?? UpdateDispatch.Instance ?? throw Exceptions.InvalidOperation("No singleton dispatch available.");
    }

    /// <summary>
    ///     Wraps an async action into an async function with a <see cref="Void" /> result.
    /// </summary>
    internal static Func<CancellationToken, Task<Void>> ReturnVoid(Func<CancellationToken, Task> action)
    {
        return async token =>
        {
            await action(token).InAnyContext();

            return Void.Instance;
        };
    }

    private static TOperation Start<TOperation>(TOperation operation) where TOperation : Operation
    {
        operation.Dispatch.Add(operation);

        return operation;
    }

    private sealed class TaskOperation<T>(UpdateDispatch dispatch, Func<CancellationToken, Task<T>> function, Operation? previous = null) : Operation<T>(dispatch, previous)
    {
        protected override void Run()
        {
            _ = Task.Run(async () => FinishWork(await RunAsync().InAnyContext()));
        }

        private async Task<Result<T>> RunAsync()
        {
            try
            {
                if (Previous != null)
                    (await Previous.Work.InAnyContext()).ThrowIfError();

                Token.ThrowIfCancellationRequested();

                return Result<T>.Ok(await function(Token).InAnyContext());
            }
            catch (Exception exception)
            {
                return Result<T>.Error(exception);
            }
        }
    }

    private sealed class PendingOperation(UpdateDispatch dispatch) : Operation(dispatch)
    {
        public void Finish()
        {
            FinishWork(Result.Ok());
        }

        protected override void OnCancel()
        {
            FinishWork(Result.Error(new OperationCanceledException(Token)));
        }
    }

    private sealed class CompletedOperation<T>(UpdateDispatch dispatch, T result) : Operation<T>(dispatch, Result<T>.Ok(result));
}
