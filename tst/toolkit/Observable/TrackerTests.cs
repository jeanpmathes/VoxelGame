// <copyright file="TrackerTests.cs" company="VoxelGame">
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

[TestSubject(typeof(Tracker))]
public class TrackerTests
{
    private readonly MockObservable source = new();

    [Fact]
    public void Tracker_IsEvaluating_ShouldBeFalseOutsideOfScope()
    {
        Assert.False(Tracker.IsEvaluating);
    }

    [Fact]
    public void Tracker_IsEvaluating_ShouldStayTrueAfterNestedEvaluationEnds()
    {
        using Tracker.Scope outer = Tracker.Begin();

        using (Tracker.Begin()) {}

        Assert.True(Tracker.IsEvaluating);
    }

    [Fact]
    public void Tracker_IsEvaluating_ShouldBeFalseAfterEvaluationEnds()
    {
        using (Tracker.Begin()) {}

        Assert.False(Tracker.IsEvaluating);
    }

    [Fact]
    public void Tracker_IsEvaluating_ShouldBeFalseInUntrackedScopeOutsideOfEvaluation()
    {
        using Tracker.Scope untracked = Tracker.Untracked();

        Assert.False(Tracker.IsEvaluating);
    }

    [Fact]
    public void Tracker_IsEvaluating_ShouldBeTrueInUntrackedScopeDuringEvaluation()
    {
        using Tracker.Scope evaluation = Tracker.Begin();
        using Tracker.Scope untracked = Tracker.Untracked();

        Assert.True(Tracker.IsEvaluating);
    }

    [Fact]
    public void Tracker_ThrowIfEvaluating_ShouldThrowInUntrackedScopeDuringEvaluation()
    {
        using Tracker.Scope evaluation = Tracker.Begin();
        using Tracker.Scope untracked = Tracker.Untracked();

        Assert.Throws<InvalidOperationException>(Tracker.ThrowIfEvaluating);
    }

    [Fact]
    public void Tracker_Begin_ShouldRecordEachReadExactlyOnce()
    {
        Dependency first = DependencyOf(() => source.First);
        Dependency second = DependencyOf(() => source.Second);

        using Tracker.Scope scope = Tracker.Begin();

        _ = source.First;
        _ = source.Second;
        _ = source.First;

        Assert.Equal([first, second], scope.Dependencies.ToArray());
    }

    [Fact]
    public void Tracker_Begin_ShouldDistinguishSourcesByReference()
    {
        MockObservable otherSource = new();

        using Tracker.Scope scope = Tracker.Begin();

        _ = source.First;
        _ = otherSource.First;

        Assert.Equal(expected: 2, scope.Dependencies.Length);
    }

    [Fact]
    public void Tracker_Begin_ShouldNotRecordNestedScopeReadsInOuterScope()
    {
        Dependency first = DependencyOf(() => source.First);
        Dependency second = DependencyOf(() => source.Second);

        // An expression evaluated during the evaluation of another one has its own dependencies.
        using Tracker.Scope outer = Tracker.Begin();

        _ = source.First;

        using (Tracker.Scope inner = Tracker.Begin())
        {
            _ = source.Second;

            Assert.Equal([second], inner.Dependencies.ToArray());
        }

        Assert.Equal([first], outer.Dependencies.ToArray());
    }

    [Fact]
    public void Tracker_Begin_ShouldRecordReadsOfScopeBegunInsideUntrackedScope()
    {
        Dependency first = DependencyOf(() => source.First);

        using (Tracker.Untracked())
        {
            using Tracker.Scope scope = Tracker.Begin();

            _ = source.First;

            Assert.Equal([first], scope.Dependencies.ToArray());
        }
    }

    [Fact]
    public void Tracker_Untracked_ShouldHideReadsFromOuterScope()
    {
        using Tracker.Scope scope = Tracker.Begin();

        using (Tracker.Untracked())
        {
            _ = source.First;
        }

        Assert.Equal(expected: 0, scope.Dependencies.Length);

        _ = source.Second;

        Assert.Equal([DependencyOf(() => source.Second)], scope.Dependencies.ToArray());
    }

    [Fact]
    public void Tracker_Untracked_ShouldReturnResultWithoutRecordingReads()
    {
        source.First = 3;

        using Tracker.Scope scope = Tracker.Begin();

        Int32 result = Tracker.Untracked(source, static observable => observable.First);

        Assert.Equal(expected: 3, result);
        Assert.Equal(expected: 0, scope.Dependencies.Length);
    }

    [Fact]
    public void Tracker_ShouldRestoreOuterScopeAfterException()
    {
        Dependency first = DependencyOf(() => source.First);

        using Tracker.Scope outer = Tracker.Begin();

        try
        {
            using Tracker.Scope inner = Tracker.Begin();

            _ = source.Second;

            throw new InvalidOperationException("Evaluation failed.");
        }
        catch (InvalidOperationException)
        {
            // The exception is the point of the test.
        }

        _ = source.First;

        Assert.Equal([first], outer.Dependencies.ToArray());
    }

    [Fact]
    public void Tracker_ShouldPreventChangeOfPropertyWithoutObserversWhileEvaluating()
    {
        source.First = 1;

        using (Tracker.Begin())
            Assert.Throws<InvalidOperationException>(() => source.First = 2);

        Assert.Equal(expected: 1, source.First);
    }

    [Fact]
    public void Tracker_ShouldPreventSettingPropertyToSameValueWhileEvaluating()
    {
        source.First = 1;

        using (Tracker.Begin())
            Assert.Throws<InvalidOperationException>(() => source.First = 1);
    }

    private static Dependency DependencyOf(Func<Int32> read)
    {
        using Tracker.Scope scope = Tracker.Begin();

        _ = read();

        return Assert.Single([.. scope.Dependencies]);
    }
}
