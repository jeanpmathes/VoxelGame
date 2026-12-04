// <copyright file="FutureTests.cs" company="VoxelGame">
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
using JetBrains.Annotations;
using VoxelGame.Core.Updates;
using Xunit;

namespace VoxelGame.Core.Tests.Updates;

[TestSubject(typeof(Future))]
public class FutureTests
{
    [Fact]
    public void Future_Create_ShouldRunAsyncAction()
    {
        Boolean ran = false;

        Future.Create(async () =>
        {
            ran = true;

            await Task.CompletedTask.InAnyContext();
        }).Wait();

        Assert.True(ran);
    }

    [Fact]
    public void Future_Create_ShouldRunAsyncFunction()
    {
        Int32 result = Future.Create(async () =>
        {
            await Task.CompletedTask.InAnyContext();

            return 42;
        }).Wait().UnwrapOrThrow();

        Assert.Equal(expected: 42, result);
    }

    [Fact]
    public void Future_IsCompleted_ShouldBeTrueAfterCompletion()
    {
        Future future = Future.Create(async () => await Task.CompletedTask.InAnyContext());

        future.Wait();

        Assert.True(future.IsCompleted);
    }

    [Fact]
    public void Future_IsCompleted_ShouldBeFalseBeforeCompletion()
    {
        using CancellationTokenSource source = new();
        CancellationToken token = source.Token;

        Future future = Future.Create(async () =>
        {
            await Task.Delay(millisecondsDelay: -1, token).InAnyContext();
        });

        Assert.False(future.IsCompleted);

        source.Cancel();
    }

    [Fact]
    public void Future_Result_ShouldBeNullBeforeCompletion()
    {
        using CancellationTokenSource source = new();
        CancellationToken token = source.Token;

        Future<Int32> future = Future.Create(async () =>
        {
            await Task.Delay(millisecondsDelay: -1, token).InAnyContext();

            return 42;
        });

        Assert.Null(future.Result);

        source.Cancel();
    }

    [Fact]
    public void Future_Result_ShouldHoldValueAfterCompletion()
    {
        Future<Int32> future = Future.Create(async () =>
        {
            await Task.CompletedTask.InAnyContext();

            return 42;
        });

        future.Wait();

        Assert.Equal(expected: 42, future.Result?.UnwrapOrThrow());
    }

    [Fact]
    public void Future_ShouldHoldExceptionAfterCancellation()
    {
        using CancellationTokenSource source = new();
        CancellationToken token = source.Token;

        Future future = Future.Create(async () =>
        {
            await Task.Delay(millisecondsDelay: -1, token).InAnyContext();
        });

        source.Cancel();

        future.Wait().Switch(
            () => Assert.Fail(),
            e => Assert.IsAssignableFrom<OperationCanceledException>(e)
        );
    }

    [Fact]
    public void Future_ShouldHoldActualExceptionOnFailure()
    {
        InvalidOperationException exception = new();

        Future future = Future.Create(async () =>
        {
            await Task.CompletedTask.InAnyContext();

            throw exception;
        });

        future.Wait().Switch(
            () => Assert.Fail(),
            e => Assert.Equal(exception, e)
        );
    }
}
