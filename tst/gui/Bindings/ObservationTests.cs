// <copyright file="ObservationTests.cs" company="VoxelGame">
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
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.Toolkit.Observable;
using Xunit;

namespace VoxelGame.GUI.Tests.Bindings;

[TestSubject(typeof(Observation<>))]
public partial class ObservationTests
{
    [Fact]
    public void Observation_Observe_ShouldReportChangesAndExposeTarget()
    {
        MockState target = new() {Value = 1};
        List<(Int32 OldValue, Int32 NewValue)> changes = [];

        using Observation<MockState> observation = target.Observe(static s => s.Value, (oldValue, newValue) => changes.Add((oldValue, newValue)));

        Assert.Same(target, observation.Target);
        Assert.Empty(changes);

        target.Value = 4;

        Assert.Equal([(1, 4)], changes);
    }

    [Fact]
    public void Observation_Observe_ShouldCoalesceChangesInsideTransaction()
    {
        MockState target = new() {Value = 1};
        List<(Int32 OldValue, Int32 NewValue)> changes = [];

        using Observation<MockState> observation = target.Observe(static s => s.Value, (oldValue, newValue) => changes.Add((oldValue, newValue)));

        using (ObservableTransaction.Begin())
        {
            target.Value = 2;
            target.Value = 5;
        }

        Assert.Equal([(1, 5)], changes);
    }

    [Fact]
    public void Observation_Dispose_ShouldStopReportingChanges()
    {
        MockState target = new() {Value = 1};
        List<(Int32 OldValue, Int32 NewValue)> changes = [];

        Observation<MockState> observation = target.Observe(static s => s.Value, (oldValue, newValue) => changes.Add((oldValue, newValue)));

        observation.Dispose();
        observation.Dispose();

        target.Value = 10;

        Assert.Empty(changes);
    }

    [Observable]
    public partial class MockState
    {
        public partial Int32 Value { get; set; }
    }
}
