// <copyright file="Coroutine.cs" company="VoxelGame">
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
using System.Collections;
using VoxelGame.Core.Utilities;

namespace VoxelGame.Core.Updates;

/// <summary>
///     An <see cref="Operation" /> that runs entirely on the main thread and can yield to wait.
///     By default, yielding <see langword="null" /> will wait for the next update cycle.
///
///     Some might say that this is inspired by coroutines in a certain game engine, but those people are wrong.
/// </summary>
public sealed class Coroutine : Operation
{
    private readonly Func<IEnumerable> factory;

    private IEnumerator? iterator;
    private Boolean isStepping;

    private Coroutine(UpdateDispatch dispatch, Func<IEnumerable> factory) : base(dispatch)
    {
        this.factory = factory;
    }

    /// <summary>
    ///     Starts a new coroutine.
    /// </summary>
    /// <param name="coroutine">The coroutine to start.</param>
    /// <param name="dispatch">The dispatch to add the coroutine to. If <see langword="null" />, the singleton dispatch will be used.</param>
    /// <returns>The operation that runs the coroutine.</returns>
    public static Operation Start(Func<IEnumerable> coroutine, UpdateDispatch? dispatch = null)
    {
        Coroutine operation = new(Operations.GetDispatch(dispatch), coroutine);

        operation.Dispatch.Add(operation);

        return operation;
    }

    /// <summary>
    ///     Starts a new coroutine.
    /// </summary>
    /// <param name="coroutine">The coroutine to start.</param>
    /// <param name="dispatch">The dispatch to add the coroutine to. If <see langword="null" />, the singleton dispatch will be used.</param>
    /// <returns>The operation that runs the coroutine.</returns>
    public static Operation Start(IEnumerable coroutine, UpdateDispatch? dispatch = null)
    {
        return Start(() => coroutine, dispatch);
    }

    /// <inheritdoc />
    protected override void Run()
    {
        try
        {
            // The iterator is needed until the coroutine stops, which disposes it.
            // ReSharper disable once GenericEnumeratorNotDisposed
            iterator = factory().GetEnumerator();
        }
        catch (Exception exception)
        {
            FinishWork(Result.Error(exception));
        }
    }

    /// <inheritdoc />
    protected override Result? CheckCompletion()
    {
        if (!Work.IsCompleted)
            Step();

        return Work.IsCompleted ? Work.Result : null;
    }

    /// <inheritdoc />
    protected override Result DoWait()
    {
        while (!Work.IsCompleted)
            Step();

        return Work.Result;
    }

    /// <inheritdoc />
    protected override void OnCancel()
    {
        // The iterator cannot be disposed during a step, so a step that cancels its own coroutine is stopped after it returns.
        if (!isStepping)
            Stop(Cancelled());
    }

    private void Step()
    {
        Boolean hasNext;

        isStepping = true;

        try
        {
            hasNext = iterator!.MoveNext();
        }
        catch (Exception exception)
        {
            Stop(Result.Error(exception));

            return;
        }
        finally
        {
            isStepping = false;
        }

        if (Token.IsCancellationRequested)
            Stop(Cancelled());
        else if (!hasNext)
            Stop(Result.Ok());
    }

    private void Stop(Result result)
    {
        try
        {
            (iterator as IDisposable)?.Dispose();
        }
        catch (Exception exception)
        {
            result = result.Switch(
                () => Result.Error(exception),
                error => Result.Error(new AggregateException(error, exception)));
        }

        iterator = null;

        FinishWork(result);
    }

    private Result Cancelled()
    {
        return Result.Error(new OperationCanceledException(Token));
    }
}
