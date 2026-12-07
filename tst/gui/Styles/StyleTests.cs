// <copyright file="StyleTests.cs" company="VoxelGame">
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
using JetBrains.Annotations;
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls;
using VoxelGame.GUI.Styles;
using VoxelGame.GUI.Tests.Bindings;
using VoxelGame.GUI.Tests.Controls;
using VoxelGame.GUI.Tests.Rendering;
using VoxelGame.GUI.Themes;
using VoxelGame.Toolkit.Collections;
using VoxelGame.Toolkit.Observable;
using Xunit;

namespace VoxelGame.GUI.Tests.Styles;

[TestSubject(typeof(Style))]
public sealed partial class StyleTests : IDisposable
{
    private static readonly MockControl otherControl = new();

    private readonly Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());
    private readonly MockControl element = new();

    public StyleTests()
    {
        canvas.Child = element;
    }

    public void Dispose()
    {
        canvas.Dispose();
    }

    private MockPropertyControl AttachToCanvas(MockPropertyControl control)
    {
        canvas.Child = control;

        return control;
    }

    [Fact]
    public void Style_ShouldApplySetterWhenControlStyleIsAssigned()
    {
        Style<MockControl> style = Styling.Create<MockControl>("", static s => s.Set(static c => c.MinimumHeight, value: 12f));

        element.Style = style;

        Assert.Equal(expected: 12.0f, element.MinimumHeight.Value);
    }

    [Fact]
    public void Style_ShouldApplyStyleForInterfaceWhenControlStyleIsAssigned()
    {
        Style<IControl> style = Styling.Create<IControl>("", static s => s.Set(static c => c.MinimumHeight, value: 12f));

        element.Style = style;

        Assert.Equal(expected: 12.0f, element.MinimumHeight.Value);
    }

    [Fact]
    public void Style_ShouldRestoreDefaultValueWhenControlStyleIsCleared()
    {
        Style<MockControl> style = Styling.Create<MockControl>("", static s => s.Set(static c => c.MinimumHeight, value: 12f));

        element.Style = style;
        element.Style = (Style<MockControl>?) null;

        Assert.Equal(expected: 1.0f, element.MinimumHeight.Value);
    }

    [Fact]
    public void Style_ShouldApplyStyleAssignedBeforeAttaching()
    {
        MockControl detached = new()
        {
            Style = Styling.Create<MockControl>("", static s => s.Set(static c => c.MinimumHeight, value: 12f))
        };

        canvas.Child = detached;

        Assert.Equal(expected: 12.0f, detached.MinimumHeight.Value);
    }

    [Fact]
    public void Style_ShouldUpdateSetterWhenBindingSourceChanges()
    {
        MockStyleModel model = new() {MinimumHeight = 12f};

        Style<MockControl> style = Styling.Create<MockControl>("", s => s.Set(static c => c.MinimumHeight, Binding.Observe(model, static m => m.MinimumHeight)));

        element.Style = style;
        model.MinimumHeight = 24f;

        Assert.Equal(expected: 24f, element.MinimumHeight.Value);
    }

    [Fact]
    public void Style_ShouldUpdateSetterWhenPropertyReadByComputedValueChanges()
    {
        element.Style = Styling.Create<MockControl>("", static s => s.Set(static c => c.MinimumHeight, static c => c.MinimumWidth.Value * 2));

        element.MinimumWidth = 7f;

        Assert.Equal(expected: 14f, element.MinimumHeight.Value);
    }

    [Fact]
    public void Style_ShouldThrowWhenSelectorReadsObservableValue()
    {
        Style<MockControl> style = Styling.Create<MockControl>("",
            static s => s.Set(static c => c.MinimumWidth.Value > 5f ? c.MinimumHeight : c.MinimumWidth, value: 12f));

        Assert.Throws<InvalidOperationException>(() => element.Style = style);
    }

    [Fact]
    public void Style_ShouldThrowWhenSelectorSelectsPropertyOfOtherControl()
    {
        Style<MockControl> style = Styling.Create<MockControl>("",
            static s => s.Set(static _ => otherControl.MinimumHeight, value: 12f));

        Assert.Throws<InvalidOperationException>(() => element.Style = style);
    }

    [Fact]
    public void Style_ShouldThrowWhenSelectorDoesNotSelectDeclaredProperty()
    {
        Style<MockControl> style = Styling.Create<MockControl>("",
            static s => s.Set(static _ => PropertyValue.From(12f), value: 24f));

        Assert.Throws<InvalidOperationException>(() => element.Style = style);
    }

    [Fact]
    public void Style_ShouldGiveLaterSetterPrecedence()
    {
        element.Style = Styling.Create<MockControl>("",
            static s => s
                .Set(static c => c.MinimumHeight, value: 10f)
                .Set(static c => c.MinimumHeight, value: 11f));

        Assert.Equal(expected: 11f, element.MinimumHeight.Value);
    }

    [Fact]
    public void Style_ShouldNotKeepSubscriptionsToBindingSourcesOfDetachedControls()
    {
        MockSource source = new(3);

        MockPropertyControl control = new()
        {
            Style = Styling.Create<MockPropertyControl>("", s => s.Set(static c => c.Number, Binding.Observe(source, static m => m.Value)))
        };

        canvas.Child = control;

        Assert.Equal(expected: 3, control.Number.Value);
        Assert.Equal(expected: 1, source.SubscriptionCount);

        canvas.Child = null;

        Assert.Equal(expected: 0, source.SubscriptionCount);
    }

    [Fact]
    public void Style_ShouldApplyTriggerOnlyWhileConditionHolds()
    {
        element.Style = Styling.Create<MockControl>("",
            static s => s
                .Set(static c => c.MinimumHeight, value: 10f)
                .Trigger(static c => c.MinimumWidth.Value > 5f, static c => c.MinimumHeight, value: 20f));

        Assert.Equal(expected: 10f, element.MinimumHeight.Value);

        element.MinimumWidth = 10f;

        Assert.Equal(expected: 20f, element.MinimumHeight.Value);

        element.MinimumWidth = 0f;

        Assert.Equal(expected: 10f, element.MinimumHeight.Value);
    }

    [Fact]
    public void Style_ShouldUpdateTriggerWhenPropertyReadByComputedValueChanges()
    {
        element.Style = Styling.Create<MockControl>("",
            static s => s.Trigger(static _ => true, static c => c.MinimumHeight, static c => c.MinimumWidth.Value * 2));

        element.MinimumWidth = 10f;

        Assert.Equal(expected: 20f, element.MinimumHeight.Value);
    }

    [Fact]
    public void Style_ShouldGiveLaterTriggerPrecedence()
    {
        element.Style = Styling.Create<MockControl>("",
            static s => s
                .Trigger(static _ => true, static c => c.MinimumHeight, value: 20f)
                .Trigger(static _ => true, static c => c.MinimumHeight, value: 30f));

        Assert.Equal(expected: 30f, element.MinimumHeight.Value);
    }

    [Fact]
    public void Style_ShouldNotTrackConditionOfOverriddenTrigger()
    {
        MockSource source = new(1);

        MockPropertyControl control = new()
        {
            Condition = source,
            Style = Styling.Create<MockPropertyControl>("",
                static s => s
                    .Trigger(static c => c.Condition!.Value > 0, static c => c.Number, value: 1)
                    .Trigger(static _ => true, static c => c.Number, value: 2))
        };

        canvas.Child = control;

        Assert.Equal(expected: 2, control.Number.Value);
        Assert.Equal(expected: 0, source.SubscriptionCount);
    }

    [Fact]
    public void Style_ShouldTakePrecedenceOverDefaultButNotOverLocalValue()
    {
        Style<MockPropertyControl> style = Styling.Create<MockPropertyControl>("test", static s => s.Set(static c => c.Number, value: 5));

        MockPropertyControl control = AttachToCanvas(new MockPropertyControl {Style = style});

        Assert.Equal(expected: 5, control.Number.Value);

        control.Number = 9;

        Assert.Equal(expected: 9, control.Number.Value);
    }

    [Fact]
    public void Style_ShouldUpdateTriggerWhenBindingSourceChanges()
    {
        MockStyleModel model = new() {MinimumHeight = 12f};

        element.Style = Styling.Create<MockControl>("",
            s => s.Trigger(static _ => true, static c => c.MinimumHeight, Binding.Observe(model, static m => m.MinimumHeight)));

        Assert.Equal(expected: 12f, element.MinimumHeight.Value);

        model.MinimumHeight = 24f;

        Assert.Equal(expected: 24f, element.MinimumHeight.Value);
    }

    [Fact]
    public void Style_ShouldCallChangeCallbackWhenTriggerConditionStartsToHold()
    {
        Style<MockPropertyControl> style = Styling.Create<MockPropertyControl>("trigger",
            static s => s
                .Set(static c => c.Number, value: 1)
                .Trigger(static c => c.Flag > 0, static c => c.Number, value: 2));

        MockPropertyControl control = AttachToCanvas(new MockPropertyControl {Style = style});

        Assert.Equal(expected: 1, control.Number.Value);

        control.Flag = 1;

        Assert.Equal(expected: 2, control.Number.Value);
        Assert.Equal([(1, 2)], control.NumberChanges);
    }

    [Fact]
    public void Style_TryGetValue_ShouldProvideValueOfStyledProperty()
    {
        Style<MockControl> style = Styling.Create<MockControl>("", static s => s.Set(static c => c.MinimumHeight, value: 12f));

        Assert.True(style.TryGetValue(element, element.MinimumHeight.Property!, out Single value));
        Assert.Equal(expected: 12.0f, value);

        Assert.False(style.TryGetValue(element, element.MinimumWidth.Property!, out Single _));
    }

    [Fact]
    public void Style_CollectStyledProperties_ShouldContainAllStyledProperties()
    {
        Style<MockControl> style = Styling.Create<MockControl>("",
            static s => s
                .Set(static c => c.MinimumHeight, value: 12f)
                .Set(static c => c.MinimumWidth, value: 10f)
                .Trigger(static _ => true, static c => c.Opacity, value: 0.5f));

        using PooledList<PropertyID> properties = PooledList<PropertyID>.Rent();
        style.CollectStyledProperties(element, properties);

        HashSet<PropertyID> expected = [element.MinimumHeight.Property!.ID, element.MinimumWidth.Property!.ID, element.Opacity.Property!.ID];
        Assert.Equal(expected, properties.ToHashSet());
    }

    [Observable]
    private sealed partial class MockStyleModel
    {
        public MockStyleModel()
        {
            MinimumHeight = 12f;
        }

        public partial Single MinimumHeight { get; set; }
    }
}
