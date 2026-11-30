// <copyright file="ObservableTransactionTests.cs" company="VoxelGame">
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
using JetBrains.Annotations;
using VoxelGame.Toolkit.Observable;
using Xunit;

namespace VoxelGame.Toolkit.Tests.Observable;

[TestSubject(typeof(ObservableTransaction))]
public class ObservableTransactionTests
{
    private readonly MockObservable source = new();

    [Fact]
    public void ObservableTransaction_ShouldUpdateObserverRightAfterSingleChange()
    {
        MockObserver observer = MockObserver.Observe(() => source.First);

        source.First = 1;

        Assert.Equal(expected: 1, observer.NotificationCount);
        Assert.Equal([(0, 1)], observer.Changes);
        Assert.False(ObservableTransaction.IsActive);
    }

    [Fact]
    public void ObservableTransaction_Begin_ShouldInformOfEachChangeButUpdateOnceAtTheEnd()
    {
        MockObserver observer = MockObserver.Observe(() => source.First);

        using (ObservableTransaction.Begin())
        {
            source.First = 1;
            source.First = 2;

            Assert.Equal(expected: 2, observer.NotificationCount);
            Assert.Empty(observer.Changes);
        }

        Assert.Equal([(0, 2)], observer.Changes);
    }

    [Fact]
    public void ObservableTransaction_Begin_ShouldUpdateOnlyWhenTheOutermostTransactionEnds()
    {
        MockObserver observer = MockObserver.Observe(() => source.First);

        using (ObservableTransaction.Begin())
        {
            using (ObservableTransaction.Begin())
            {
                source.First = 1;
            }

            Assert.Empty(observer.Changes);
        }

        Assert.Equal([(0, 1)], observer.Changes);
    }

    [Fact]
    public void ObservableTransaction_Begin_ShouldFindNoChangeWhenValueEndsUnchanged()
    {
        MockObserver observer = MockObserver.Observe(() => source.First);

        using (ObservableTransaction.Begin())
        {
            source.First = 1;
            source.First = 0;
        }

        Assert.Empty(observer.Changes);
    }

    [Fact]
    public void ObservableTransaction_ScheduleUpdate_ShouldThrowOutsideTransaction()
    {
        Assert.Throws<InvalidOperationException>(() => ObservableTransaction.ScheduleUpdate(MockObserver.Observe(() => source.First)));
    }

    [Fact]
    public void ObservableTransaction_ShouldUpdateAgainWhenAnUpdateChangesTheObservedValue()
    {
        MockObserver observer = MockObserver.Observe(() => source.First,
            () =>
            {
                if (source.First == 1)
                    source.First = 5;
            });

        source.First = 1;

        Assert.Equal([(0, 1), (1, 5)], observer.Changes);
        Assert.False(ObservableTransaction.IsActive);
    }

    [Fact]
    public void ObservableTransaction_ShouldRunRemainingUpdatesWhenOneThrows()
    {
        MockObserver failingObserver = MockObserver.Observe(() => source.First, static () => throw new InvalidOperationException("Update failed."));
        MockObserver observer = MockObserver.Observe(() => source.First);

        Assert.Throws<InvalidOperationException>(() => source.First = 1);

        Assert.Equal([(0, 1)], failingObserver.Changes);
        Assert.Equal([(0, 1)], observer.Changes);
        Assert.False(ObservableTransaction.IsActive);
    }

    [Fact]
    public void ObservableTransaction_ShouldAggregateMultipleFailures()
    {
        MockObserver.Observe(() => source.First, static () => throw new InvalidOperationException("First update failed."));
        MockObserver.Observe(() => source.First, static () => throw new InvalidOperationException("Second update failed."));

        AggregateException exception = Assert.Throws<AggregateException>(() => source.First = 1);

        Assert.Equal(expected: 2, exception.InnerExceptions.Count);
        Assert.False(ObservableTransaction.IsActive);
    }

    [Fact]
    public void ObservableTransaction_ShouldReportTransactionThatDoesNotFinish()
    {
        MockObserver.Observe(() => source.First, () => source.First += 1);

        Assert.Throws<InvalidOperationException>(() => source.First = 1);
        Assert.False(ObservableTransaction.IsActive);

        MockObservable otherSource = new();
        MockObserver otherObserver = MockObserver.Observe(() => otherSource.First);

        otherSource.First = 1;

        Assert.Equal([(0, 1)], otherObserver.Changes);
    }

    [Fact]
    public void ObservableTransaction_ShouldReportFailedUpdatesTogetherWithTransactionThatDoesNotFinish()
    {
        MockObserver.Observe(() => source.Second, static () => throw new InvalidOperationException("Update failed."));
        MockObserver.Observe(() => source.First, () => source.First += 1);

        AggregateException exception = Assert.Throws<AggregateException>(() =>
        {
            using (ObservableTransaction.Begin())
            {
                source.Second = 1;
                source.First = 1;
            }
        });

        Assert.Equal(expected: 2, exception.InnerExceptions.Count);
        Assert.False(ObservableTransaction.IsActive);
    }
}
