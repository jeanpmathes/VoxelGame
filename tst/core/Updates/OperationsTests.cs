// <copyright file="OperationsTests.cs" company="VoxelGame">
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
using VoxelGame.Core.App;
using VoxelGame.Core.Updates;
using Xunit;

namespace VoxelGame.Core.Tests.Updates;

[TestSubject(typeof(Operations))]
[Collection(LoggerCollection.Name)]
public sealed class OperationsTests : IDisposable
{
    private readonly UpdateDispatch dispatch = new(singleton: false, Application.Instance);
    private readonly ManualResetEventSlim signal = new();

    public void Dispose()
    {
        dispatch.Dispose();
        signal.Dispose();
    }

    [Fact]
    public void Operations_CreateDone_ShouldBeCompleted()
    {
        Operation operation = Operations.CreateDone(dispatch);

        Assert.True(operation.IsOk);
    }

    [Fact]
    public void Operations_CreateDone_ShouldReturnResult()
    {
        const Int32 result = 42;

        Operation<Int32> operation = Operations.CreateDone(result, dispatch);

        Assert.True(operation.IsOk);
        Assert.Equal(result, operation.Result?.UnwrapOrThrow());
    }

    [Fact]
    public void Operations_Launch_ShouldBeRunning()
    {
        Operation operation = Operations.Launch(async _ => await Task.CompletedTask.InAnyContext(), dispatch);

        Assert.True(operation.IsRunning);

        dispatch.CompleteAll();
    }

    [Fact]
    public void Operations_Launch_ShouldExecuteAction()
    {
        Boolean executed = false;

        Operation operation = Operations.Launch(async _ =>
            {
                executed = true;
                await Task.CompletedTask.InAnyContext();
            },
            dispatch);

        dispatch.CompleteAll();

        Assert.True(executed);
        Assert.True(operation.IsOk);
    }

    [Fact]
    public void Operations_Launch_ShouldHandleFailure()
    {
        Operation operation = Operations.Launch(async _ =>
            {
                await Task.CompletedTask.InAnyContext();

                throw new InvalidOperationException();
            },
            dispatch);

        dispatch.CompleteAll();

        Assert.True(operation.IsFailedOrCancelled);
    }

    [Fact]
    public void Operations_Launch_ShouldHandleCancellation()
    {
        Operation operation = Operations.Launch(async token =>
            {
                await Task.Delay(millisecondsDelay: -1, token).InAnyContext();
            },
            dispatch);

        operation.Cancel();
        dispatch.CompleteAll();

        Assert.True(operation.IsFailedOrCancelled);
    }

    [Fact]
    public void Operations_Then_ShouldPropagateFailure()
    {
        Boolean thenExecuted = false;

        Operation operation = Operations.Launch(async _ =>
                {
                    await Task.CompletedTask.InAnyContext();

                    throw new InvalidOperationException();
                },
                dispatch)
            .Then(async _ =>
            {
                thenExecuted = true;

                await Task.CompletedTask.InAnyContext();
            });

        dispatch.CompleteAll();

        Assert.False(thenExecuted);
        Assert.True(operation.IsFailedOrCancelled);
    }

    [Fact]
    public void Operations_Then_ShouldPropagateCancellation()
    {
        Boolean thenExecuted = false;

        Operation operation = Operations.Launch(async token =>
                {
                    await Task.Delay(millisecondsDelay: -1, token).InAnyContext();
                },
                dispatch)
            .Then(async _ =>
            {
                thenExecuted = true;

                await Task.CompletedTask.InAnyContext();
            });

        operation.Cancel();
        dispatch.CompleteAll();

        Assert.False(thenExecuted);
        Assert.True(operation.IsFailedOrCancelled);
    }

    [Fact]
    public void Operations_Then_ShouldNotRunOnFailure()
    {
        Boolean thenExecuted = false;

        Operation operation = Operations.Launch(async _ =>
            {
                await Task.CompletedTask.InAnyContext();

                throw new InvalidOperationException();
            },
            dispatch);

        dispatch.CompleteAll();

        operation = operation.Then(async _ =>
        {
            thenExecuted = true;
            await Task.CompletedTask.InAnyContext();
        });

        dispatch.CompleteAll();

        Assert.False(thenExecuted);
        Assert.True(operation.IsFailedOrCancelled);
    }

    [Fact]
    public void Operations_Then_ShouldNotRunOnCancellation()
    {
        Boolean thenExecuted = false;

        Operation operation = Operations.Launch(async _ =>
            {
                await Task.CompletedTask.InAnyContext();
            },
            dispatch);

        operation.Cancel();
        dispatch.CompleteAll();

        operation = operation.Then(async _ =>
        {
            thenExecuted = true;
            await Task.CompletedTask.InAnyContext();
        });

        dispatch.CompleteAll();

        Assert.False(thenExecuted);
        Assert.True(operation.IsFailedOrCancelled);
    }

    [Fact]
    public void Operations_ThenWithResult_ShouldPropagateResult()
    {
        const Int32 initialResult = 42;
        const String nextResult = "success";

        Boolean thenExecuted = false;

        Operation<String> operation = Operations.Launch(async _ =>
                {
                    await Task.CompletedTask.InAnyContext();

                    return initialResult;
                },
                dispatch)
            .Then(async (result, _) =>
            {
                await Task.CompletedTask.InAnyContext();
                thenExecuted = true;
                Assert.Equal(initialResult, result);

                return nextResult;
            });

        dispatch.CompleteAll();

        Assert.True(thenExecuted);
        Assert.True(operation.IsOk);
        Assert.Equal(nextResult, operation.Result?.UnwrapOrThrow());
    }

    [Fact]
    public void Operations_OnCompletionSync_ShouldExecuteOnSuccess()
    {
        Boolean initialExecuted = false;
        Boolean successExecuted = false;
        Boolean failExecuted = false;

        Operation operation = Operations.Launch(async _ =>
            {
                await Task.CompletedTask.InAnyContext();
            },
            dispatch);

        operation.OnCompletionSync(
            status =>
            {
                initialExecuted = true;
                Assert.Equal(Status.Ok, status);
            },
            () => successExecuted = true,
            _ => failExecuted = true);

        dispatch.CompleteAll();

        Assert.True(initialExecuted);
        Assert.True(successExecuted);
        Assert.False(failExecuted);
    }

    [Fact]
    public void Operations_OnCompletionSync_ShouldExecuteOnFailure()
    {
        Boolean initialExecuted = false;
        Boolean successExecuted = false;
        Boolean failExecuted = false;

        Operation operation = Operations.Launch(async _ =>
            {
                await Task.CompletedTask.InAnyContext();

                throw new InvalidOperationException();
            },
            dispatch);

        operation.OnCompletionSync(
            status =>
            {
                initialExecuted = true;
                Assert.Equal(Status.ErrorOrCancel, status);
            },
            () => successExecuted = true,
            _ => failExecuted = true);

        dispatch.CompleteAll();

        Assert.True(initialExecuted);
        Assert.False(successExecuted);
        Assert.True(failExecuted);
    }

    [Fact]
    public void Operations_OnSuccessfulSync_ShouldExecuteOnSuccess()
    {
        Boolean executed = false;

        Operation operation = Operations.Launch(async _ =>
            {
                await Task.CompletedTask.InAnyContext();
            },
            dispatch);

        operation.OnSuccessfulSync(() => executed = true);

        dispatch.CompleteAll();

        Assert.True(executed);
    }

    [Fact]
    public void Operations_OnFailedOrCancelledSync_ShouldExecuteOnFailure()
    {
        Exception exception = new InvalidOperationException();
        Boolean executed = false;

        Operation operation = Operations.Launch(async _ =>
            {
                await Task.CompletedTask.InAnyContext();

                throw exception;
            },
            dispatch);

        operation.OnFailedOrCancelledSync(ex =>
        {
            executed = true;
            Assert.Same(exception, ex);
        });

        dispatch.CompleteAll();

        Assert.True(executed);
    }

    [Fact]
    public void Operations_OnCompletionSyncWithResult_ShouldExecuteOnSuccess()
    {
        const Int32 result = 42;

        Boolean initialExecuted = false;
        Boolean successExecuted = false;
        Boolean failExecuted = false;

        Int32 capturedResult = 0;

        Operation<Int32> operation = Operations.Launch(async _ =>
            {
                await Task.CompletedTask.InAnyContext();

                return result;
            },
            dispatch);

        operation.OnCompletionSync(
            status =>
            {
                initialExecuted = true;
                Assert.Equal(Status.Ok, status);
            },
            value =>
            {
                successExecuted = true;
                capturedResult = value;
            },
            _ => failExecuted = true);

        dispatch.CompleteAll();

        Assert.True(initialExecuted);
        Assert.True(successExecuted);
        Assert.False(failExecuted);
        Assert.Equal(result, capturedResult);
    }

    [Fact]
    public void Operations_OnSuccessfulSyncWithResult_ShouldExecuteOnSuccess()
    {
        const Int32 result = 42;

        Boolean executed = false;
        Int32 capturedResult = 0;

        Operation<Int32> operation = Operations.Launch(async _ =>
            {
                await Task.CompletedTask.InAnyContext();

                return result;
            },
            dispatch);

        operation.OnSuccessfulSync(value =>
        {
            executed = true;
            capturedResult = value;
        });

        dispatch.CompleteAll();

        Assert.True(executed);
        Assert.Equal(result, capturedResult);
    }

    [Fact]
    public void Operations_CreateDone_ShouldNotifyCallbackAddedAfterCompletionOnce()
    {
        Operation<Int32> operation = Operations.CreateDone(result: 42, dispatch);
        Int32 notifications = 0;

        operation.OnSuccessfulSync(_ => notifications += 1);

        Assert.Equal(expected: 42, operation.Wait().UnwrapOrThrow());

        dispatch.CompleteAll();

        Assert.Equal(expected: 1, notifications);
    }

    [Fact]
    public void Operations_CreatePending_ShouldRunUntilActionIsCalled()
    {
        Operation operation = Operations.CreatePending(out Action complete, dispatch);

        dispatch.OnLogicUpdate(delta: default, timer: null);

        Assert.True(operation.IsRunning);

        complete();
        dispatch.CompleteAll();

        Assert.True(operation.IsOk);
    }

    [Fact]
    public void Operations_CreatePending_ShouldBeCanceledWithoutCallingAction()
    {
        Operation operation = Operations.CreatePending(out _, dispatch);

        dispatch.CancelAndCompleteAll();

        Assert.True(operation.IsFailedOrCancelled);
    }

    [Fact]
    public void Operations_Defer_ShouldRunOnMainThreadDuringLogicUpdate()
    {
        Int32? functionThread = null;

        Operation<Int32> operation = Operations.Defer(() =>
            {
                functionThread = Environment.CurrentManagedThreadId;

                return 42;
            },
            dispatch);

        Assert.Null(functionThread);

        dispatch.OnLogicUpdate(delta: default, timer: null);

        Assert.Equal(Environment.CurrentManagedThreadId, functionThread);
        Assert.Equal(expected: 42, operation.Result?.UnwrapOrThrow());
    }

    [Fact]
    public void Operations_Defer_ShouldPassResultToContinuation()
    {
        Operation<Int32> operation = Operations.Defer(() => 41, dispatch)
            .Then((value, _) => Task.FromResult(value + 1));

        Assert.Equal(expected: 42, operation.Wait().UnwrapOrThrow());
    }

    [Fact]
    public void Operations_Then_ShouldRunWithoutWaitingForUpdate()
    {
        Operation<Int32> first = Operations.Launch(_ => Task.FromResult(41), dispatch);

        Operation<Int32> second = first.Then((value, _) =>
        {
            signal.Set();

            return Task.FromResult(value + 1);
        });

        Assert.True(signal.Wait(TimeSpan.FromSeconds(seconds: 10)));
        Assert.Null(first.Result);
        Assert.Equal(expected: 42, second.Wait().UnwrapOrThrow());
    }

    [Fact]
    public void Operations_Then_ShouldNotifyCallbacksOnMainThread()
    {
        Int32 callbackThread = 0;

        Operation<Int32> operation = Operations.Launch(_ => Task.FromResult(41), dispatch)
            .Then((value, _) => Task.FromResult(value + 1));

        operation.OnSuccessfulSync(_ => callbackThread = Environment.CurrentManagedThreadId);

        dispatch.CompleteAll();

        Assert.Equal(Environment.CurrentManagedThreadId, callbackThread);
    }

    [Fact]
    public void Operations_Cancel_ShouldCancelAllPreviousOperations()
    {
        CancellationToken firstToken = CancellationToken.None;

        Operation first = Operations.Launch(async token =>
            {
                firstToken = token;
                signal.Set();

                await Task.Delay(millisecondsDelay: -1, token).InAnyContext();
            },
            dispatch);

        Operation last = first.Then(_ => Task.CompletedTask).Then(_ => Task.CompletedTask);

        Assert.True(signal.Wait(TimeSpan.FromSeconds(seconds: 10)));

        last.Cancel();
        dispatch.CompleteAll();

        Assert.True(firstToken.IsCancellationRequested);
        Assert.True(first.IsFailedOrCancelled);
        Assert.True(last.IsFailedOrCancelled);
    }

    [Fact]
    public void Operations_Cancel_ShouldKeepResultOfWorkThatIgnoresCancellation()
    {
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        Operation operation = Operations.Launch(async _ =>
            {
                signal.Set();

                await release.Task.InAnyContext();
            },
            dispatch);

        Assert.True(signal.Wait(TimeSpan.FromSeconds(seconds: 10)));

        operation.Cancel();
        release.SetResult();
        dispatch.CompleteAll();

        Assert.True(operation.IsOk);
    }

    [Fact]
    public void Operations_Wait_ShouldReturnResultInsideCompletionCallback()
    {
        Operation<Int32> operation = Operations.Launch(_ => Task.FromResult(42), dispatch);
        Int32? result = null;

        operation.OnCompletionSync(_ => result = operation.Wait().UnwrapOrThrow());

        dispatch.CompleteAll();

        Assert.Equal(expected: 42, result);
    }

    [Fact]
    public void Operations_OnCompletionSync_ShouldNotifyRemainingCallbacksAfterFailingCallback()
    {
        Boolean notified = false;

        Operation operation = Operations.Launch(_ => Task.CompletedTask, dispatch);

        operation.OnCompletionSync(_ => throw new InvalidOperationException());
        operation.OnCompletionSync(_ => notified = true);

        dispatch.CompleteAll();

        Assert.True(notified);
        Assert.True(operation.IsOk);
    }
}
