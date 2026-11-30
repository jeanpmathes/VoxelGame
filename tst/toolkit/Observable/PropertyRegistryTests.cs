// <copyright file="PropertyRegistryTests.cs" company="VoxelGame">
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

[TestSubject(typeof(PropertyRegistry))]
public class PropertyRegistryTests
{
    [Fact]
    public void PropertyRegistry_Register_ShouldNumberPropertiesOfOwnerConsecutively()
    {
        PropertyID first = PropertyRegistry.Register<MockConsecutiveObservable>("TestPropertyA");
        PropertyID second = PropertyRegistry.Register<MockConsecutiveObservable>("TestPropertyB");

        Assert.Equal(first.Owner, second.Owner);
        Assert.Equal(first.Index + 1, second.Index);
    }

    [Fact]
    public void PropertyRegistry_Register_ShouldAssignNonZeroOwner()
    {
        PropertyID identifier = PropertyRegistry.Register<MockObservable>("NonZeroOwnerProperty");

        Assert.NotEqual(expected: 0u, identifier.Owner);
        Assert.NotEqual(expected: default, identifier);
    }

    [Fact]
    public void PropertyRegistry_Register_ShouldGiveOwnersDifferentNumbers()
    {
        PropertyID first = PropertyRegistry.Register<MockObservable>("TestProperty");
        PropertyID second = PropertyRegistry.Register<MockOtherObservable>("TestProperty");

        Assert.NotEqual(first.Owner, second.Owner);
    }

    [UsedImplicitly]
    private sealed class MockConsecutiveObservable : IObservable
    {
        public void Subscribe(PropertyID property, IObserver observer) {}

        public void Unsubscribe(PropertyID property, IObserver observer) {}
    }

    [UsedImplicitly]
    private sealed class MockOtherObservable : IObservable
    {
        public void Subscribe(PropertyID property, IObserver observer) {}

        public void Unsubscribe(PropertyID property, IObserver observer) {}
    }
}
