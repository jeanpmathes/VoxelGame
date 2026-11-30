// <copyright file="ObservableStateTests.cs" company="VoxelGame">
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
using JetBrains.Annotations;
using VoxelGame.Toolkit.Observable;
using Xunit;

namespace VoxelGame.Toolkit.Tests.Observable;

[TestSubject(typeof(ObservableState))]
public class ObservableStateTests
{
    private static readonly PropertyID firstProperty = new(Owner: 1, Index: 0);
    private static readonly PropertyID secondProperty = new(Owner: 1, Index: 1);

    private readonly MockObservable source = new();
    private readonly ObservableState state = new();

    [Fact]
    public void ObservableState_Subscribe_ShouldCountRepeatedSubscriptions()
    {
        MockObserver observer = new();

        state.Subscribe(firstProperty, observer);
        state.Subscribe(firstProperty, observer);
        state.Unsubscribe(firstProperty, observer);

        state.Notify(source, firstProperty);

        Assert.Equal(expected: 1, state.Count);
        Assert.Equal(expected: 1, observer.NotificationCount);
    }

    [Fact]
    public void ObservableState_Subscribe_ShouldKeepManyObserversOfDifferentProperties()
    {
        List<MockObserver> firstObservers = [];
        List<MockObserver> secondObservers = [];

        for (Int32 index = 0; index < 10; index++)
        {
            MockObserver first = new();
            MockObserver second = new();

            state.Subscribe(firstProperty, first);
            state.Subscribe(secondProperty, second);

            firstObservers.Add(first);
            secondObservers.Add(second);
        }

        state.Notify(source, firstProperty);

        Assert.All(firstObservers, observer => Assert.Equal(expected: 1, observer.NotificationCount));
        Assert.All(secondObservers, observer => Assert.Equal(expected: 0, observer.NotificationCount));
    }

    [Fact]
    public void ObservableState_Unsubscribe_ShouldReleaseStateWithoutSubscriptions()
    {
        ObservableState? field = null;
        MockObserver observer = new();

        ObservableState.Subscribe(ref field, firstProperty, observer);
        Assert.NotNull(field);

        ObservableState.Unsubscribe(ref field, firstProperty, observer);
        Assert.Null(field);
    }

    [Fact]
    public void ObservableState_Notify_ShouldOnlyInformObserversOfTheProperty()
    {
        MockObserver firstObserver = new();
        MockObserver secondObserver = new();

        state.Subscribe(firstProperty, firstObserver);
        state.Subscribe(secondProperty, secondObserver);

        state.Notify(source, firstProperty);

        Assert.Equal(expected: 1, firstObserver.NotificationCount);
        Assert.Equal(expected: 0, secondObserver.NotificationCount);
    }

    [Fact]
    public void ObservableState_Notify_ShouldInformObserversInsideTransaction()
    {
        Boolean wasInTransaction = false;

        state.Subscribe(firstProperty, new MockObserver(() => wasInTransaction = ObservableTransaction.IsActive));

        state.Notify(source, firstProperty);

        Assert.True(wasInTransaction);
        Assert.False(ObservableTransaction.IsActive);
    }

    [Fact]
    public void ObservableState_Notify_ShouldInformRemainingObserversWhenOneUnsubscribesAnother()
    {
        MockObserver thirdObserver = new();
        MockObserver secondObserver = new();
        MockObserver firstObserver = new(() => state.Unsubscribe(firstProperty, secondObserver));

        state.Subscribe(firstProperty, firstObserver);
        state.Subscribe(firstProperty, secondObserver);
        state.Subscribe(firstProperty, thirdObserver);

        state.Notify(source, firstProperty);

        Assert.Equal(expected: 1, thirdObserver.NotificationCount);
        Assert.Equal(expected: 2, state.Count);
    }

    [Fact]
    public void ObservableState_Notify_ShouldNotInformObserverSubscribedDuringNotification()
    {
        MockObserver secondObserver = new();
        MockObserver firstObserver = new(() => state.Subscribe(firstProperty, secondObserver));

        state.Subscribe(firstProperty, firstObserver);

        state.Notify(source, firstProperty);

        Assert.Equal(expected: 0, secondObserver.NotificationCount);
        Assert.Equal(expected: 2, state.Count);
    }

    [Fact]
    public void ObservableState_Notify_ShouldThrowWhileObservableExpressionIsEvaluated()
    {
        using Tracker.Scope scope = Tracker.Begin();

        Assert.Throws<InvalidOperationException>(() => state.Notify(source, firstProperty));
    }
}
