// <copyright file="CoroutineTests.cs" company="VoxelGame">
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
using System.Collections.Generic;
using System.Threading.Tasks;
using JetBrains.Annotations;
using VoxelGame.Core.App;
using VoxelGame.Core.Updates;
using Xunit;

namespace VoxelGame.Core.Tests.Updates;

[TestSubject(typeof(Coroutine))]
[Collection(LoggerCollection.Name)]
public sealed class CoroutineTests : IDisposable
{
    private readonly UpdateDispatch dispatch = new(singleton: false, Application.Instance);

    public void Dispose()
    {
        dispatch.Dispose();
    }

    [Fact]
    public void Coroutine_RunSimpleCoroutine_CoroutineRunsToCompletion()
    {
        Int32 steps = 0;
        Boolean disposed = false;

        Coroutine.Start(CoroutineBody, dispatch);

        dispatch.CompleteAll();

        Assert.Equal(expected: 3, steps);
        Assert.True(disposed);
        return;

        IEnumerable<Object?> CoroutineBody()
        {
            try
            {
                steps += 1;
                yield return null;

                steps += 1;
                yield return null;

                steps += 1;
                yield return null;
            }
            finally
            {
                disposed = true;
            }
        }
    }

    [Fact]
    public void Coroutine_Start_ShouldFailWhenFactoryThrows()
    {
        InvalidOperationException failure = new();

        Operation operation = Coroutine.Start(() => throw failure, dispatch);

        Assert.Same(failure, Record.Exception(() => operation.Wait().ThrowIfError()));
    }

    [Fact]
    public void Coroutine_Start_ShouldFailAndDisposeWhenStepThrows()
    {
        InvalidOperationException failure = new();
        MockIterator iterator = new(() => throw failure);

        Operation operation = Coroutine.Start(iterator, dispatch);

        dispatch.CompleteAll();

        Assert.Same(failure, Record.Exception(() => operation.Wait().ThrowIfError()));
        Assert.Equal(expected: 1, iterator.Disposals);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Coroutine_Start_ShouldFailWhenDisposeThrows(Boolean stepFails)
    {
        InvalidOperationException stepFailure = new();
        InvalidOperationException disposeFailure = new();
        MockIterator iterator = new(() => stepFails ? throw stepFailure : false, () => throw disposeFailure);

        Operation operation = Coroutine.Start(iterator, dispatch);

        Exception? failure = Record.Exception(() => operation.Wait().ThrowIfError());

        if (stepFails)
            Assert.Equal([stepFailure, disposeFailure], Assert.IsType<AggregateException>(failure).InnerExceptions);
        else
            Assert.Same(disposeFailure, failure);
    }

    [Fact]
    public void Coroutine_Wait_ShouldNotAdvanceOtherCoroutines()
    {
        Int32 otherSteps = 0;

        Coroutine.Start(OtherBody, dispatch);
        Operation operation = Coroutine.Start(Body, dispatch);

        operation.Wait().ThrowIfError();

        Assert.Equal(expected: 0, otherSteps);
        return;

        IEnumerable<Object?> Body()
        {
            yield return null;
            yield return null;
        }

        IEnumerable<Object?> OtherBody()
        {
            otherSteps += 1;
            yield return null;
        }
    }

    [Fact]
    public void Coroutine_Cancel_ShouldDisposeAfterCurrentStep()
    {
        Boolean stepping = false;
        Boolean disposedDuringStep = false;

        MockIterator iterator = new(() =>
            {
                stepping = true;
                dispatch.CancelAll();
                stepping = false;

                return true;
            },
            () => disposedDuringStep = stepping);

        Operation operation = Coroutine.Start(iterator, dispatch);

        dispatch.CompleteAll();

        Assert.True(operation.IsFailedOrCancelled);
        Assert.False(disposedDuringStep);
        Assert.Equal(expected: 1, iterator.Disposals);
    }

    [Fact]
    public void Coroutine_Then_ShouldRunContinuationOnBackgroundThread()
    {
        Int32 mainThread = Environment.CurrentManagedThreadId;
        Int32 stepThread = 0;
        Int32 continuationThread = 0;

        MockIterator iterator = new(() =>
        {
            stepThread = Environment.CurrentManagedThreadId;

            return false;
        });

        Operation operation = Coroutine.Start(iterator, dispatch).Then(_ =>
        {
            continuationThread = Environment.CurrentManagedThreadId;

            return Task.CompletedTask;
        });

        operation.Wait().ThrowIfError();

        Assert.Equal(mainThread, stepThread);
        Assert.NotEqual(mainThread, continuationThread);
    }

    [Fact]
    public void Coroutine_Cancel_ShouldCancelCoroutineFromContinuation()
    {
        Boolean continued = false;
        MockIterator iterator = new(() => true);

        Operation coroutine = Coroutine.Start(iterator, dispatch);

        Operation continuation = coroutine.Then(_ =>
        {
            continued = true;

            return Task.CompletedTask;
        });

        continuation.Cancel();
        dispatch.CompleteAll();

        Assert.False(continued);
        Assert.Equal(expected: 1, iterator.Disposals);
        Assert.True(coroutine.IsFailedOrCancelled);
        Assert.True(continuation.IsFailedOrCancelled);
    }

    private sealed class MockIterator(Func<Boolean> step, Action? dispose = null) : IEnumerable, IEnumerator, IDisposable
    {
        public Int32 Disposals { get; private set; }

        public void Dispose()
        {
            Disposals += 1;
            dispose?.Invoke();
        }

        public IEnumerator GetEnumerator()
        {
            return this;
        }

        public Object? Current => null;

        public Boolean MoveNext()
        {
            return step();
        }

        public void Reset()
        {
            throw new NotSupportedException();
        }
    }
}
