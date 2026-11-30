// <copyright file="PropertyIDTests.cs" company="VoxelGame">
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

using JetBrains.Annotations;
using VoxelGame.Toolkit.Observable;
using Xunit;

namespace VoxelGame.Toolkit.Tests.Observable;

[TestSubject(typeof(PropertyID))]
public class PropertyIDTests
{
    [Fact]
    public void PropertyID_ToString_ShouldDescribeRegisteredPropertyByOwnerAndName()
    {
        PropertyID identifier = PropertyRegistry.Register<MockObservable>("TestProperty");

        Assert.Equal("MockObservable.TestProperty", identifier.ToString());
    }

    [Fact]
    public void PropertyID_ToString_ShouldDescribeRegisteredIndexer()
    {
        PropertyID identifier = PropertyRegistry.RegisterIndexer<MockObservable>();

        Assert.Equal("MockObservable.Item[]", identifier.ToString());
    }

    [Fact]
    public void PropertyID_ToString_ShouldFormatUnregisteredIdentifiersWithRawNumbers()
    {
        PropertyID registered = PropertyRegistry.Register<MockObservable>("RegisteredProperty");

        Assert.Equal("#0.0", default(PropertyID).ToString());
        Assert.Equal("#999999.3", new PropertyID(Owner: 999999, Index: 3).ToString());
        Assert.Equal($"#{registered.Owner}.999999", new PropertyID(registered.Owner, Index: 999999).ToString());
    }

    [Fact]
    public void PropertyID_CompareTo_ShouldOrderByOwnerThenIndex()
    {
        PropertyID first = new(Owner: 1, Index: 0);
        PropertyID second = new(Owner: 1, Index: 1);
        PropertyID third = new(Owner: 2, Index: 0);

        Assert.True(first.CompareTo(second) < 0);
        Assert.True(second.CompareTo(third) < 0);
        Assert.True(third.CompareTo(first) > 0);
        Assert.Equal(expected: 0, second.CompareTo(new PropertyID(Owner: 1, Index: 1)));
    }
}
