// <copyright file="Future.cs" company="VoxelGame">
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
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using VoxelGame.Core.Utilities;

namespace VoxelGame.Core.Updates;

/// <summary>
///     A future holds the result of asynchronous work that runs on a background thread.
///     The future captures exceptions from the work in a <see cref="Utilities.Result" /> instead of throwing them.
///     To handle completion without blocking, you must poll the future, for example once per update.
/// </summary>
/// <seealso cref="Operation" />
public class Future
{
    private readonly Task task;

    /// <summary>
    ///     Create a future from a task.
    /// </summary>
    /// <param name="task">The task to wrap.</param>
    private protected Future(Task task)
    {
        this.task = task;
    }

    /// <summary>
    ///     Whether the future has completed.
    /// </summary>
    public Boolean IsCompleted => task.IsCompleted;

    /// <summary>
    ///     Get the result if completed, otherwise <c>null</c>.
    /// </summary>
    public Result? Result => IsCompleted ? Wait() : null;

    /// <summary>
    ///     Get the exception that was thrown by the inner work, if any.
    ///     This also includes exceptions from cancellation.
    /// </summary>
    private protected Exception? Exception
    {
        get
        {
            if (!task.IsCompleted || task.IsCompletedSuccessfully)
                return null;

            if (task.IsFaulted)
                return task.Exception.GetBaseException();

            if (!task.IsCanceled)
                return null;

            try { task.GetAwaiter().GetResult(); }
            catch (TaskCanceledException e) { return e; }
            catch (OperationCanceledException e) { return e; }

            return null;
        }
    }

    /// <summary>
    ///     Run an async action on a background thread.
    /// </summary>
    /// <param name="action">The async action to run.</param>
    /// <returns>The future.</returns>
    public static Future Create(Func<Task> action)
    {
        return new Future(Task.Run(action));
    }

    /// <summary>
    ///     Run an async function on a background thread.
    /// </summary>
    /// <param name="function">The async function to run.</param>
    /// <typeparam name="T">The type of the future value.</typeparam>
    /// <returns>The future.</returns>
    public static Future<T> Create<T>(Func<Task<T>> function)
    {
        return new Future<T>(Task.Run(function));
    }

    /// <summary>
    ///     Wait for the future to complete.
    ///     Will not throw exceptions.
    /// </summary>
    public Result Wait()
    {
        try
        {
            task.GetAwaiter().GetResult();

            return Result.Ok();
        }
        catch (Exception)
        {
            return Result.Error(Exception!);
        }
    }
}

/// <summary>
///     A future is a value that will be available at some point in the future.
///     This specific class is used to wrap a task that will be completed at some point.
/// </summary>
/// <typeparam name="T">The type of the future value.</typeparam>
public class Future<T> : Future
{
    private readonly Task<T> task;

    /// <summary>
    ///     Create a future from a task.
    /// </summary>
    /// <param name="task">The task to wrap.</param>
    internal Future(Task<T> task) : base(task)
    {
        this.task = task;
    }

    /// <summary>
    ///     Get the result if completed, otherwise null.
    /// </summary>
    public new Result<T>? Result => IsCompleted ? Wait() : null;

    /// <summary>
    ///     Wait for the future to complete, will not throw exceptions.
    /// </summary>
    /// <returns>The value of the future.</returns>
    public new Result<T> Wait()
    {
        try
        {
            T result = task.GetAwaiter().GetResult();

            return Utilities.Result.Ok(result);
        }
        catch (Exception)
        {
            return Utilities.Result.Error<T>(Exception!);
        }
    }
}

/// <summary>
///     Utility methods for futures and tasks.
/// </summary>
public static class FutureExtensions
{
    /// <summary>
    ///     Configure a task to not continue on the captured context.
    /// </summary>
    public static ConfiguredTaskAwaitable InAnyContext(this Task task)
    {
        return task.ConfigureAwait(continueOnCapturedContext: false);
    }

    /// <summary>
    ///     Configure a task to not continue on the captured context.
    /// </summary>
    public static ConfiguredTaskAwaitable<T> InAnyContext<T>(this Task<T> task)
    {
        return task.ConfigureAwait(continueOnCapturedContext: false);
    }

    /// <summary>
    ///     Configure a task to not continue on the captured context.
    /// </summary>
    public static ConfiguredValueTaskAwaitable InAnyContext(this ValueTask task)
    {
        return task.ConfigureAwait(continueOnCapturedContext: false);
    }

    /// <summary>
    ///     Configure a task to not continue on the captured context.
    /// </summary>
    public static ConfiguredValueTaskAwaitable<T> InAnyContext<T>(this ValueTask<T> task)
    {
        return task.ConfigureAwait(continueOnCapturedContext: false);
    }

    /// <summary>
    ///     Configure a task to continue on the captured context.
    /// </summary>
    public static ConfiguredTaskAwaitable InThisContext(this Task task)
    {
        return task.ConfigureAwait(continueOnCapturedContext: true);
    }

    /// <summary>
    ///     Configure a task to continue on the captured context.
    /// </summary>
    public static ConfiguredTaskAwaitable<T> InThisContext<T>(this Task<T> task)
    {
        return task.ConfigureAwait(continueOnCapturedContext: true);
    }

    /// <summary>
    ///     Configure a task to continue on the captured context.
    /// </summary>
    public static ConfiguredValueTaskAwaitable InThisContext(this ValueTask task)
    {
        return task.ConfigureAwait(continueOnCapturedContext: true);
    }

    /// <summary>
    ///     Configure a task to continue on the captured context.
    /// </summary>
    public static ConfiguredValueTaskAwaitable<T> InThisContext<T>(this ValueTask<T> task)
    {
        return task.ConfigureAwait(continueOnCapturedContext: true);
    }
}
