// <copyright file="StateSetTests.cs" company="VoxelGame">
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
using System.Linq;
using System.Text.Json.Nodes;
using JetBrains.Annotations;
using VoxelGame.Core.Behaviors;
using VoxelGame.Core.Logic.Attributes;
using VoxelGame.Core.Tests.Logic.Elements;
using VoxelGame.Core.Tests.Utilities.Resources;
using Xunit;

namespace VoxelGame.Core.Tests.Logic.Attributes;

[TestSubject(typeof(StateSet))]
[Collection(LoggerCollection.Name)]
public class StateSetTests
{
    private static StateBuilder CreateStateBuilder()
    {
        Validator validator = new(new MockResourceContext());

        validator.SetScope(new MockBlock());

        return new StateBuilder(validator);
    }

    [Fact]
    public void StateSet_GenerationDefault_ShouldContainSpecifiedValues()
    {
        StateBuilder builder = CreateStateBuilder();
        IAttributeData<Boolean> booleanAttributeData = builder.Define("Boolean").Boolean().Attribute(generationDefault: true);
        IAttributeData<TestState> enumAttributeData = builder.Define("Enum").Enum<TestState>().Attribute(generationDefault: TestState.C);

        StateSet set = builder.Build(new MockBlock(), setOffset: 0);

        State generationDefault = set.GenerationDefault;

        Assert.True(generationDefault.Get(booleanAttributeData));
        Assert.Equal(TestState.C, generationDefault.Get(enumAttributeData));
    }

    [Fact]
    public void StateSet_SetJson_ShouldIgnoreUnknownKeys()
    {
        StateBuilder builder = CreateStateBuilder();
        IAttributeData<Boolean> booleanAttributeData = null!;
        builder.Enclose("Test.Scope", scoped => booleanAttributeData = scoped.Define("Boolean").Boolean().Attribute());

        StateSet set = builder.Build(new MockBlock(), setOffset: 0);

        State state = set.SetJson(CreateJsonWithUnknownKeys());

        Assert.True(state.Get(booleanAttributeData));
    }

    [Fact]
    public void StateSet_GetUnknownKeys_ShouldReturnPathsOfKeysWithoutEntry()
    {
        StateBuilder builder = CreateStateBuilder();
        builder.Enclose("Test.Scope", scoped => _ = scoped.Define("Boolean").Boolean().Attribute());

        StateSet set = builder.Build(new MockBlock(), setOffset: 0);

        IReadOnlyList<String> unknownKeys = set.GetUnknownKeys(CreateJsonWithUnknownKeys());

        Assert.Equal(["Test.Scope/Missing", "Test.Unknown"], unknownKeys.Order());
    }

    [Fact]
    public void StateSet_GetUnknownKeys_ShouldNotReturnKeysOfEmptyScopes()
    {
        StateBuilder builder = CreateStateBuilder();
        builder.Enclose("Empty", _ => {});
        _ = builder.Define("Boolean").Boolean().Attribute();

        StateSet set = builder.Build(new MockBlock(), setOffset: 0);

        JsonObject json = new()
        {
            ["Empty"] = new JsonObject(),
            ["Boolean"] = false
        };

        Assert.Empty(set.GetUnknownKeys(json));
    }

    [Fact]
    public void StateSet_SetJson_ShouldRoundTripWithGetJson()
    {
        StateBuilder builder = CreateStateBuilder();
        builder.Enclose("Test.Scope", scoped => _ = scoped.Define("Enum").Enum<TestState>().Attribute());

        StateSet set = builder.Build(new MockBlock(), setOffset: 0);

        foreach (State state in set.AllStates)
        {
            JsonNode json = set.GetJson(state);

            Assert.Equal(state.Index, set.SetJson(json).Index);
            Assert.Empty(set.GetUnknownKeys(json));
        }
    }

    private static JsonObject CreateJsonWithUnknownKeys()
    {
        return new JsonObject
        {
            ["Test.Scope"] = new JsonObject {["Boolean"] = true, ["Missing"] = true},
            ["Test.Unknown"] = new JsonObject {["Boolean"] = true}
        };
    }

    private enum TestState
    {
        A,
        B,
        C
    }
}
