// <copyright file="PropertyValueTests.cs" company="VoxelGame">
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
using VoxelGame.GUI.Bindings;
using Xunit;

namespace VoxelGame.GUI.Tests.Bindings;

[TestSubject(typeof(PropertyValue<>))]
public class PropertyValueTests
{
    [Fact]
    public void PropertyValue_ShouldRepresentConstantValue()
    {
        PropertyValue<Int32> value = 42;

        Assert.True(value.IsConstant);
        Assert.False(value.IsBinding);
        Assert.False(value.IsBoundToHost);
        Assert.Equal(expected: 42, value.Constant);
        Assert.Equal(expected: 42, value.Value);
        Assert.Null(value.Binding);
        Assert.Null(value.Property);
    }

    [Fact]
    public void PropertyValue_ShouldRepresentBindingValue()
    {
        Binding<Int32> binding = Binding.Constant(7);
        PropertyValue<Int32> value = binding;

        Assert.False(value.IsConstant);
        Assert.True(value.IsBinding);
        Assert.False(value.IsBoundToHost);
        Assert.Same(binding, value.Binding);
        Assert.Equal(expected: 7, value.Value);
        Assert.Null(value.Property);
    }

    [Fact]
    public void PropertyValue_ShouldRepresentHostPropertyAccessor()
    {
        MockPropertyControl host = new() {Number = 15};
        PropertyValue<Int32> value = host.Number;

        Assert.False(value.IsConstant);
        Assert.False(value.IsBinding);
        Assert.True(value.IsBoundToHost);
        Assert.NotNull(value.Property);
        Assert.Equal(expected: 15, value.Value);
        Assert.Null(value.Binding);
    }

    [Fact]
    public void PropertyValue_From_ShouldCreateConstantAndBindingValues()
    {
        Binding<String> binding = Binding.Constant("text");

        PropertyValue<String> constant = PropertyValue.From("text");
        PropertyValue<String> fromBinding = PropertyValue.FromBinding(binding);

        Assert.True(constant.IsConstant);
        Assert.Equal("text", constant.Value);
        Assert.True(fromBinding.IsBinding);
        Assert.Same(binding, fromBinding.Binding);
    }

    [Fact]
    public void PropertyValue_Equals_ShouldCompareByKindAndContent()
    {
        PropertyValue<Int32> firstConstant = 5;
        PropertyValue<Int32> secondConstant = 5;
        PropertyValue<Int32> differentConstant = 6;

        Assert.True(firstConstant == secondConstant);
        Assert.False(firstConstant != secondConstant);
        Assert.Equal(firstConstant.GetHashCode(), secondConstant.GetHashCode());
        Assert.True(firstConstant != differentConstant);

        Binding<Int32> firstBinding = Binding.Constant(5);
        Binding<Int32> secondBinding = Binding.Constant(5);

        Assert.True((PropertyValue<Int32>) firstBinding == (PropertyValue<Int32>) firstBinding);
        Assert.True((PropertyValue<Int32>) firstBinding != (PropertyValue<Int32>) secondBinding);
        Assert.True(firstConstant != (PropertyValue<Int32>) firstBinding);

        MockPropertyControl firstHost = new();
        MockPropertyControl secondHost = new();

        Assert.True(firstHost.Number == firstHost.Number);
        Assert.True(firstHost.Number != secondHost.Number);
        Assert.True(firstHost.Number.Equals((Object) firstHost.Number));
    }
}
