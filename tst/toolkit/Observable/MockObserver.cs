// <copyright file="MockObserver.cs" company="VoxelGame">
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
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.Toolkit.Tests.Observable;

/// <summary>
///     An observer that counts how often it is notified of a change. An observer created with <see cref="Observe" />
///     also keeps the value of an observable expression and updates it once per transaction.
/// </summary>
internal sealed class MockObserver : ICachingObserver
{
    private readonly Action? onChanged;
    private readonly Func<Int32>? expression;

    private Boolean isPending;
    private Int32 value;

    /// <summary>
    ///     Creates an observer that has to be subscribed manually.
    /// </summary>
    /// <param name="onChanged">Called whenever the observer is notified of a change.</param>
    public MockObserver(Action? onChanged = null)
    {
        this.onChanged = onChanged;
    }

    private MockObserver(Func<Int32> expression)
    {
        this.expression = expression;
    }

    /// <summary>
    ///     How often the observer was notified of a change.
    /// </summary>
    public Int32 NotificationCount { get; private set; }

    /// <summary>
    ///     The changes of the value found by the updates so far, as pairs of the old and the new value.
    /// </summary>
    public List<(Int32 oldValue, Int32 newValue)> Changes { get; } = [];

    /// <summary>
    ///     Called at the end of each update, after the change was recorded.
    /// </summary>
    public Action? OnUpdated { get; init; }

    /// <inheritdoc />
    public void OnChanged(IObservable source, PropertyID property)
    {
        NotificationCount += 1;
        onChanged?.Invoke();

        if (expression == null || isPending)
            return;

        isPending = true;
        ObservableTransaction.ScheduleUpdate(this);
    }

    /// <inheritdoc />
    public void Update()
    {
        isPending = false;

        Int32 newValue = expression!();

        if (newValue != value)
            Changes.Add((value, newValue));

        value = newValue;

        OnUpdated?.Invoke();
    }

    /// <summary>
    ///     Creates an observer of an observable expression, subscribed to the dependencies of its first evaluation.
    /// </summary>
    /// <param name="expression">The expression to observe.</param>
    /// <param name="onUpdated">Called at the end of each update.</param>
    /// <returns>The observer.</returns>
    public static MockObserver Observe(Func<Int32> expression, Action? onUpdated = null)
    {
        MockObserver observer = new(expression) {OnUpdated = onUpdated};

        using Tracker.Scope scope = Tracker.Begin();

        observer.value = expression();

        foreach (Dependency dependency in scope.Dependencies)
            dependency.Source.Subscribe(dependency.Property, observer);

        return observer;
    }
}
