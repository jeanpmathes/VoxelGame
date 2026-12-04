// <copyright file="DeferredOperation.cs" company="VoxelGame">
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
using VoxelGame.Core.Utilities;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.Core.Updates;

public static partial class Operations
{
    /// <summary>
    ///     Defers an action to run during a logic update.
    ///     This will run as soon as possible, but never immediately in this call.
    ///     This will never run on another thread except the main thread.
    /// </summary>
    /// <param name="action">The action to run.</param>
    /// <param name="dispatch">
    ///     The dispatch to use for the operation. If <see langword="null" />, the singleton dispatch will
    ///     be used.
    /// </param>
    /// <returns>The operation.</returns>
    public static Operation Defer(Action action, UpdateDispatch? dispatch = null)
    {
        return Defer(action.ToFunction(), dispatch);
    }

    /// <summary>
    ///     Defers a function to run during a logic update.
    ///     This will run as soon as possible, but never immediately in this call.
    ///     This will never run on another thread except the main thread.
    /// </summary>
    /// <param name="function">The function to run.</param>
    /// <param name="dispatch">
    ///     The dispatch to use for the operation. If <see langword="null" />, the singleton dispatch will
    ///     be used.
    /// </param>
    /// <returns>The operation.</returns>
    public static Operation<T> Defer<T>(Func<T> function, UpdateDispatch? dispatch = null)
    {
        return Start(new DeferredOperation<T>(GetDispatch(dispatch), function));
    }

    private sealed class DeferredOperation<T>(UpdateDispatch dispatch, Func<T> function) : Operation<T>(dispatch)
    {
        protected override Result CheckCompletion()
        {
            if (!Work.IsCompleted)
                FinishWork(Invoke());

            return Work.Result;
        }

        protected override Result DoWait()
        {
            return CheckCompletion();
        }

        protected override void OnCancel()
        {
            FinishWork(Result<T>.Error(new OperationCanceledException(Token)));
        }

        private Result<T> Invoke()
        {
            try
            {
                return Result<T>.Ok(function());
            }
            catch (Exception exception)
            {
                return Result<T>.Error(exception);
            }
        }
    }
}
