// <copyright file="UpdateDispatchTests.cs" company="VoxelGame">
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
using System.Threading.Tasks;
using JetBrains.Annotations;
using VoxelGame.Core.App;
using VoxelGame.Core.Updates;
using Xunit;

namespace VoxelGame.Core.Tests.Updates;

[TestSubject(typeof(UpdateDispatch))]
[Collection(LoggerCollection.Name)]
public sealed class UpdateDispatchTests : IDisposable
{
    private readonly UpdateDispatch dispatch = new(singleton: false, Application.Instance);

    public void Dispose()
    {
        dispatch.Dispose();
    }

    [Fact]
    public void UpdateDispatch_CompleteAll_ShouldCompleteOperationsStartedByCallbacks()
    {
        Operation? added = null;

        Coroutine.Start(Body, dispatch).OnCompletionSync(_ => added = Coroutine.Start(Body, dispatch));

        dispatch.CompleteAll();

        Assert.NotNull(added);
        Assert.True(added.IsOk);
    }

    [Fact]
    public void UpdateDispatch_CancelAndCompleteAll_ShouldCancelOperationsStartedByCallbacks()
    {
        Operation? added = null;

        Coroutine.Start(Body, dispatch).OnCompletionSync(_ =>
            added = Operations.Launch(async token => await Task.Delay(millisecondsDelay: -1, token).InAnyContext(), dispatch));

        dispatch.CancelAndCompleteAll();

        Assert.NotNull(added);
        Assert.True(added.IsFailedOrCancelled);
    }

    [Fact]
    public void UpdateDispatch_CancelAndCompleteAll_ShouldNotCancelOperationsOfOtherDispatches()
    {
        using UpdateDispatch other = new(singleton: false, Application.Instance);

        Operation operation = Coroutine.Start(Body, other);

        dispatch.CancelAndCompleteAll();
        other.CompleteAll();

        Assert.True(operation.IsOk);
    }

    [Fact]
    public void UpdateDispatch_Dispose_ShouldCompleteAllOperations()
    {
        Operation operation = Coroutine.Start(Body, dispatch);

        dispatch.Dispose();

        Assert.True(operation.IsOk);
    }

    [Fact]
    public void UpdateDispatch_Dispose_ShouldRejectNewOperations()
    {
        dispatch.Dispose();

        Assert.Throws<ObjectDisposedException>(() => Coroutine.Start(Body, dispatch));
    }

    private static IEnumerable<Object?> Body()
    {
        yield return null;
        yield return null;
    }
}
