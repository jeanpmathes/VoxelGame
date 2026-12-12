// <copyright file="PropertyTests.cs" company="VoxelGame">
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
using VoxelGame.GUI.Controls;
using VoxelGame.GUI.Drawing.Brushes;
using VoxelGame.GUI.Tests.Controls;
using VoxelGame.GUI.Tests.Rendering;
using VoxelGame.GUI.Themes;
using VoxelGame.Toolkit.Observable;
using VoxelGame.Toolkit.Utilities;
using Xunit;

namespace VoxelGame.GUI.Tests.Bindings;

[TestSubject(typeof(Property))]
public sealed partial class PropertyTests : IDisposable
{
    private readonly Canvas canvas = Canvas.Create(new MockRenderer(), new Theme());

    public void Dispose()
    {
        canvas.Dispose();
    }

    private MockPropertyControl Attach(MockPropertyControl control)
    {
        canvas.Child = control;

        return control;
    }

    [Fact]
    public void Property_ShouldReturnDefaultWhenNotSet()
    {
        MockPropertyControl control = new();

        Assert.Equal(expected: 0, control.Number.Value);
    }

    [Fact]
    public void Property_ShouldPreferLocalConstantOverDefault()
    {
        MockPropertyControl control = new() {Number = 42};

        Assert.Equal(expected: 42, control.Number.Value);
    }

    [Fact]
    public void Property_ShouldNotNotifyObserversWhenSetToSameLocalConstant()
    {
        MockPropertyControl control = new() {Number = 42};
        Int32 notifications = 0;

        Dependency dependency;

        using (Tracker.Scope scope = Tracker.Begin())
        {
            _ = control.Number.Value;
            dependency = Assert.Single([.. scope.Dependencies]);
        }

        MockObserver observer = new(() => notifications += 1);
        dependency.Source.Subscribe(dependency.Property, observer);

        control.Number = 42;

        Assert.Equal(expected: 0, notifications);

        control.Number = 43;

        Assert.Equal(expected: 1, notifications);
    }

    [Fact]
    public void Property_ShouldUnsubscribeFromBindingSourceWhenLocalValueIsReplaced()
    {
        MockSource source = new(3);
        MockPropertyControl control = Attach(new MockPropertyControl {Clamped = Binding.Observe(source, static s => s.Value)});

        Assert.Equal(expected: 3, control.Clamped.Value);
        Assert.Equal(expected: 1, source.SubscriptionCount);

        control.Clamped = 4;

        Assert.Equal(expected: 0, source.SubscriptionCount);
    }

    [Fact]
    public void Property_ShouldPreferLocalBindingOverDefault()
    {
        MockSource source = new(7);
        MockPropertyControl control = new() {Number = Binding.Observe(source, static s => s.Value)};

        Assert.Equal(expected: 7, control.Number.Value);

        source.Value = 8;

        Assert.Equal(expected: 8, control.Number.Value);
    }

    [Fact]
    public void Property_ShouldCoerceDefaultAndLocalValues()
    {
        MockPropertyControl control = new();

        Assert.Equal(expected: 3, control.Clamped.Value);

        control.Clamped = -4;

        Assert.Equal(expected: 0, control.Clamped.Value);
    }

    [Fact]
    public void Property_ShouldCoerceAgainWhenCoercionStateChanges()
    {
        MockPropertyControl control = new();

        Assert.Equal(expected: 3, control.Clamped.Value);

        control.ClampMaximum = 10;

        Assert.Equal(expected: 5, control.Clamped.Value);
    }

    [Fact]
    public void Property_ShouldCallChangeCallbackOnlyWhileAttached()
    {
        MockPropertyControl control = new() {Number = 1};

        Assert.Empty(control.NumberChanges);

        Attach(control);

        Assert.Empty(control.NumberChanges);

        control.Number = 2;

        Assert.Equal([(1, 2)], control.NumberChanges);

        canvas.Child = null;
        control.Number = 3;

        Assert.Single(control.NumberChanges);
    }

    [Fact]
    public void Property_ShouldNotCallChangeCallbackWhenTransactionRestoresValue()
    {
        MockPropertyControl control = Attach(new MockPropertyControl());

        using (ObservableTransaction.Begin())
        {
            control.Number = 5;
            control.Number = 0;
        }

        Assert.Empty(control.NumberChanges);
    }

    [Fact]
    public void Property_ShouldPassFirstOldAndLastNewValueOfTransactionToChangeCallback()
    {
        MockPropertyControl control = Attach(new MockPropertyControl());

        using (ObservableTransaction.Begin())
        {
            control.Number = 5;
            control.Number = 6;
        }

        Assert.Equal([(0, 6)], control.NumberChanges);
    }

    [Fact]
    public void Property_ShouldNotCallChangeCallbackWhenComputedValueStaysSame()
    {
        MockIsolatedPropertyControl control = new();
        Attach(control);

        control.Inherited = 2;

        Assert.Empty(control.PositiveChanges);
    }

    [Fact]
    public void Property_ShouldCallChangeCallbackOfChildWhenChildPropertyWasNeverRead()
    {
        MockPropertyControl parent = Attach(new MockPropertyControl());
        MockPropertyControl child = new();

        parent.AddChildControl(child);
        parent.Inherited = 5;

        Assert.Equal([(1, 5)], child.InheritedChanges);
    }

    [Fact]
    public void Property_ShouldUpdateDependentPropertiesOfSameControl()
    {
        MockPropertyControl control = Attach(new MockPropertyControl());

        control.Number = 2;
        control.Flag = 1;

        Assert.Equal(expected: 5, control.Derived.Value);
        Assert.Equal([(0, 4), (4, 5)], control.DerivedChanges);
    }

    [Fact]
    public void Property_ShouldUpdateDependentPropertiesOfDescendants()
    {
        MockPropertyControl parent = Attach(new MockPropertyControl());
        MockPropertyControl child = new();
        MockPropertyControl grandchild = new();

        parent.AddChildControl(child);
        child.AddChildControl(grandchild);

        parent.Inherited = 4;

        Assert.Equal(expected: 4, grandchild.Inherited.Value);
        Assert.Equal([(1, 4)], child.InheritedChanges);
        Assert.Equal([(1, 4)], grandchild.InheritedChanges);
    }

    [Fact]
    public void Property_ShouldEvaluateEachAncestorOnceWhenDefaultAndCoercionReadParent()
    {
        List<MockPropertyControl> chain = CreateChain(length: 16);

        foreach (MockPropertyControl control in chain)
            control.ParentReadTwiceEvaluations = 0;

        Assert.Equal(expected: 10, chain[^1].ParentReadTwice.Value);

        foreach (MockPropertyControl control in chain)
            Assert.Equal(expected: 1, control.ParentReadTwiceEvaluations);
    }

    [Fact]
    public void Property_ShouldNotReuseValuesOfEarlierReadAfterAncestorChanged()
    {
        List<MockPropertyControl> chain = CreateChain(length: 4);

        Assert.Equal(expected: 10, chain[^1].ParentReadTwice.Value);

        chain[0].ParentReadTwice = 3;

        Assert.Equal(expected: 3, chain[^1].ParentReadTwice.Value);
    }

    [Fact]
    public void Property_ShouldThrowWhenSetInUntrackedScopeDuringEvaluation()
    {
        MockPropertyControl control = Attach(new MockPropertyControl());

        using Tracker.Scope evaluation = Tracker.Begin();
        using Tracker.Scope untracked = Tracker.Untracked();

        Assert.Throws<InvalidOperationException>(() => control.Number = 1);
    }

    [Fact]
    public void Property_ShouldNotEvaluateInheritedValueAgainWhenReadTwice()
    {
        List<MockPropertyControl> chain = CreateChain(length: 16);

        Assert.Equal(expected: 1, chain[^1].Inherited.Value);

        foreach (MockPropertyControl control in chain)
            control.InheritedEvaluations = 0;

        Assert.Equal(expected: 1, chain[^1].Inherited.Value);

        foreach (MockPropertyControl control in chain)
            Assert.Equal(expected: 0, control.InheritedEvaluations);
    }

    [Fact]
    public void Property_ShouldEvaluateInheritedValueAgainWhenAncestorChanged()
    {
        List<MockPropertyControl> chain = CreateChain(length: 8);

        Assert.Equal(expected: 1, chain[^1].Inherited.Value);

        foreach (MockPropertyControl control in chain)
            control.InheritedEvaluations = 0;

        chain[2].Inherited = 3;

        Assert.Equal(expected: 3, chain[^1].Inherited.Value);
        Assert.Equal(expected: 1, chain[1].Inherited.Value);

        for (Int32 index = 0; index < chain.Count; index++)
            Assert.Equal(index > 2 ? 1 : 0, chain[index].InheritedEvaluations);
    }

    [Fact]
    public void Property_ShouldTakeInheritedValueOfNewParentAfterMove()
    {
        MockPropertyControl root = Attach(new MockPropertyControl());
        MockPropertyControl first = new() {Inherited = 3};
        MockPropertyControl second = new() {Inherited = 7};
        MockPropertyControl child = new();

        root.AddChildControl(first);
        root.AddChildControl(second);

        first.AddChildControl(child);

        Assert.Equal(expected: 3, child.Inherited.Value);

        first.RemoveChildControl(child);
        second.AddChildControl(child);

        Assert.Equal(expected: 7, child.Inherited.Value);
    }

    [Fact]
    public void Property_ShouldThrowInDebugWhenPropertyReadingParentDoesNotSayWhetherItIsAlwaysCached()
    {
        List<MockPropertyControl> chain = CreateChain(length: 2);

#if DEBUG
        Assert.Throws<MissedOptimizationException>(() => chain[^1].UnmarkedInherited.Value);
#else
        Assert.Equal(expected: 1, chain[^1].UnmarkedInherited.Value);
#endif
    }

    [Fact]
    public void Property_ShouldTakeInheritedValueThatChangedWhileDetachedAfterAttachingAgain()
    {
        MockPropertyControl parent = Attach(new MockPropertyControl {Inherited = 3});
        MockPropertyControl child = new();

        parent.AddChildControl(child);

        Assert.Equal(expected: 3, child.Inherited.Value);

        parent.RemoveChildControl(child);
        parent.Inherited = 5;
        parent.AddChildControl(child);

        Assert.Equal(expected: 5, child.Inherited.Value);
    }

    [Fact]
    public void Property_ShouldNotKeepInheritedValueOfDetachedControl()
    {
        MockPropertyControl parent = new();
        MockPropertyControl child = new();

        parent.AddChildControl(child);

        Assert.Equal(expected: 1, child.Inherited.Value);
        Assert.Equal(expected: 1, child.Inherited.Value);

        Assert.Equal(expected: 2, child.InheritedEvaluations);
    }

    private List<MockPropertyControl> CreateChain(Int32 length)
    {
        List<MockPropertyControl> chain = [Attach(new MockPropertyControl())];

        for (Int32 index = 1; index < length; index++)
        {
            MockPropertyControl child = new();
            chain[^1].AddChildControl(child);
            chain.Add(child);
        }

        return chain;
    }

    [Fact]
    public void Property_ShouldNotChangeChildWhenChildHasLocalValue()
    {
        MockPropertyControl parent = Attach(new MockPropertyControl());
        MockPropertyControl child = new() {Inherited = 9};

        parent.AddChildControl(child);
        parent.Inherited = 4;

        Assert.Equal(expected: 9, child.Inherited.Value);
        Assert.Empty(child.InheritedChanges);
    }

    [Fact]
    public void Property_ShouldCoerceLocalValueOfChildAgainWhenParentChanges()
    {
        MockPropertyControl parent = Attach(new MockPropertyControl());
        MockPropertyControl child = new() {Bounded = 5};

        parent.AddChildControl(child);
        parent.Bounded = 3;

        Assert.Equal(expected: 3, child.Bounded.Value);
        Assert.Equal([(5, 3)], child.BoundedChanges);
    }

    [Fact]
    public void Property_ShouldReturnValueOfNewParentWhenReparented()
    {
        MockPropertyControl first = new() {Inherited = 2};
        MockPropertyControl second = new() {Inherited = 3};
        MockPropertyControl child = new();

        first.AddChildControl(child);
        Assert.Equal(expected: 2, child.Inherited.Value);

        first.RemoveChildControl(child);
        second.AddChildControl(child);

        Assert.Equal(expected: 3, child.Inherited.Value);
    }

    [Fact]
    public void Property_ShouldReturnValueOfParentWhenParentChanges()
    {
        MockMultiChildControl parent = new();
        MockControl child = new();

        parent.Children.Add(child);

        Assert.Equal(parent.Foreground.Value, child.Foreground.Value);

        parent.Foreground = Brush.Red;

        Assert.Equal(Brush.Red, child.Foreground.Value);
    }

    [Fact]
    public void Property_ShouldTerminateWhenDependenciesFormCycle()
    {
        MockPropertyControl control = Attach(new MockPropertyControl());

        Assert.Equal(expected: 0, control.FirstOfCycle.Value);
        Assert.Equal(expected: 1, control.SecondOfCycle.Value);

        control.Flag = 1;

        Assert.Equal(expected: 1, control.FirstOfCycle.Value);

        control.Flag = 2;

        Assert.Equal(expected: 1, control.FirstOfCycle.Value);
        Assert.Equal(expected: 0, control.SecondOfCycle.Value);
    }

    [Fact]
    public void Property_ShouldCallChangeCallbackWhenObservedSourceChangesWhileAttached()
    {
        MockSource source = new(1);
        MockPropertyControl control = Attach(new MockPropertyControl {ObservedSource = source});

        Assert.Equal(expected: 1, control.ObservedSourceValue.Value);

        source.Value = 2;

        Assert.Equal([(1, 2)], control.ObservedSourceValueChanges);
    }

    [Fact]
    public void Property_ShouldReturnCurrentObservedSourceValueInsideTransaction()
    {
        MockSource source = new(1);
        MockPropertyControl control = Attach(new MockPropertyControl {ObservedSource = source});

        Assert.Equal(expected: 1, control.ObservedSourceValue.Value);

        using (ObservableTransaction.Begin())
        {
            source.Value = 2;

            Assert.Equal(expected: 2, control.ObservedSourceValue.Value);
        }
    }

    [Fact]
    public void Property_ShouldReturnCurrentObservedSourceValueWhileDetached()
    {
        MockSource source = new(1);
        MockPropertyControl control = new() {ObservedSource = source};

        Assert.Equal(expected: 1, control.ObservedSourceValue.Value);

        source.Value = 2;

        Assert.Equal(expected: 2, control.ObservedSourceValue.Value);
        Assert.Empty(control.ObservedSourceValueChanges);
    }

    [Fact]
    public void Property_ShouldNotSubscribeToObservedSourceWhileDetached()
    {
        MockSource source = new(1);
        MockPropertyControl control = Attach(new MockPropertyControl {ObservedSource = source});

        Assert.Equal(expected: 1, control.ObservedSourceValue.Value);
        Assert.Equal(expected: 1, source.SubscriptionCount);

        canvas.Child = null;

        Assert.Equal(expected: 0, source.SubscriptionCount);

        source.Value = 2;

        Assert.Equal(expected: 2, control.ObservedSourceValue.Value);
        Assert.Equal(expected: 0, source.SubscriptionCount);
    }

    [Fact]
    public void Property_ShouldCallChangeCallbackForObservedSourceAgainWhenReattached()
    {
        MockSource source = new(1);
        MockPropertyControl control = Attach(new MockPropertyControl {ObservedSource = source});

        Assert.Equal(expected: 1, control.ObservedSourceValue.Value);

        canvas.Child = null;
        source.Value = 2;
        canvas.Child = control;

        source.Value = 3;

        Assert.Equal(expected: 3, control.ObservedSourceValue.Value);
        Assert.Equal([(2, 3)], control.ObservedSourceValueChanges);
    }

    [Fact]
    public void Property_ShouldUpdateBindingCreatedBeforeAttachingWhenObservedSourceChanges()
    {
        MockSource source = new(1);
        MockPropertyControl control = new() {ObservedSource = source};
        List<Int32> values = [];

        using IDisposable subscription = Binding.Observe(control, static c => c.ObservedSourceValue.Value)
            .Subscribe(values, static (list, _, newValue) => list.Add(newValue));

        Attach(control);
        source.Value = 2;

        Assert.Equal([2], values);
    }

    [Fact]
    public void Property_ShouldUpdateBindingWhenAttachingAfterObservedSourceChangedWhileDetached()
    {
        MockSource source = new(1);
        MockPropertyControl control = new() {ObservedSource = source};
        List<Int32> values = [];

        using IDisposable subscription = Binding.Observe(control, static c => c.ObservedSourceValue.Value)
            .Subscribe(values, static (list, _, newValue) => list.Add(newValue));

        source.Value = 2;
        Attach(control);

        Assert.Equal([2], values);
    }

    [Fact]
    public void Property_ShouldThrowWithoutChangingValueWhenSetWhileEvaluating()
    {
        MockPropertyControl control = new();

        using (Tracker.Begin())
            Assert.Throws<InvalidOperationException>(() => control.Number = 5);

        Assert.Equal(expected: 0, control.Number.Value);
    }

    [Fact]
    public void Property_ShouldUpdateBindingOfChainCreatedBeforeAttachingWhenObservedSourceChanges()
    {
        MockSource source = new(1);
        MockPropertyControl control = new() {ObservedSource = source};
        List<Int32> values = [];

        using IDisposable subscription = Binding.Observe(control, static c => c.SourceValuePlusOne.Value)
            .Subscribe(values, static (list, _, newValue) => list.Add(newValue));

        Attach(control);
        source.Value = 2;

        Assert.Equal([3], values);
    }

    [Fact]
    public void Property_ShouldUpdateBindingWhenControlReadThroughReferenceIsNoLongerParent()
    {
        MockPropertyControl root = new();
        MockPropertyControl first = new();
        MockPropertyControl second = new();
        MockPropertyControl child = new() {Link = first};

        root.AddChildControl(first);
        root.AddChildControl(second);
        first.AddChildControl(child);
        Attach(root);

        List<Int32> values = [];

        using IDisposable subscription = Binding.Observe(child, static c => c.LinkedNumber.Value)
            .Subscribe(values, static (list, _, newValue) => list.Add(newValue));

        first.RemoveChildControl(child);
        second.AddChildControl(child);

        first.Number = 5;

        Assert.Equal([5], values);
    }

    [Fact]
    public void Property_ShouldUpdateBindingOfDependentProperty()
    {
        MockPropertyControl control = new();
        List<Int32> values = [];

        using IDisposable subscription = Binding.Observe(control, static c => c.Derived.Value)
            .Subscribe(values, static (list, _, newValue) => list.Add(newValue));

        control.Number = 3;

        Assert.Equal([6], values);
    }

    [Fact]
    public void Property_ShouldCopyValueWhenAssigningValueOfOtherControl()
    {
        MockPropertyControl source = new() {Number = 4};
        MockPropertyControl target = new() {Number = source.Number};

        source.Number = 5;

        Assert.Equal(expected: 4, target.Number.Value);
    }

    [Fact]
    public void Property_ShouldCallChangeCallbacksOfBaseTypeFirst()
    {
        MockDerivedPropertyControl control = new();
        Attach(control);

        control.Number = 5;

        Assert.Equal([1], control.BaseChangeCountsInDerivedCallback);
    }

    [Fact]
    public void Property_ShouldUseOverriddenDefaultForDerivedType()
    {
        MockDerivedPropertyControl derived = new();
        MockPropertyControl plain = new();

        Assert.Equal(expected: 100, derived.Number.Value);
        Assert.Equal(expected: 0, plain.Number.Value);
    }

    [Fact]
    public void Property_ShouldNotComputeBaseDefaultForOverrideWithoutBaseValue()
    {
        MockSource source = new(1);
        MockPropertyControl control = Attach(new MockDerivedPropertyControl {ObservedSource = source});

        Assert.Equal(expected: 7, control.ObservedSourceValue.Value);
        Assert.Equal(expected: 0, source.SubscriptionCount);
    }

    [Fact]
    public void Property_ShouldThrowWhenOverridingAfterPropertiesOfTypeWereUsed()
    {
        _ = new MockPropertyControl().Number.Value;

#pragma warning disable MVGA0011 // The test checks that a late call throws.
        Assert.Throws<InvalidOperationException>(static () => MockPropertyControl.OverrideNumber(value: 1));
#pragma warning restore MVGA0011
    }

    [Fact]
    public void Property_Declare_ShouldThrowWhenPropertiesOfTypeWereUsed()
    {
        _ = new MockPropertyControl().Number.Value;

#pragma warning disable MVGA0011 // The test checks that a late call throws.
        Assert.Throws<InvalidOperationException>(static () => Property.Declare<Int32, MockPropertyControl>("Late", defaultValue: 0));
#pragma warning restore MVGA0011
    }

    [GenerateHostedPropertyAccessors]
    private sealed partial class MockIsolatedPropertyControl : MockPropertyControl
    {
        /// <summary>
        ///     Whether the inherited value is positive.
        /// </summary>
        private static readonly Property<Boolean, MockIsolatedPropertyControl> positiveProperty = Property.Declare<Boolean, MockIsolatedPropertyControl>(
            nameof(Positive),
            static self => self.Inherited.Value > 0,
            onChanged: static (self, oldValue, newValue) => self.PositiveChanges.Add((oldValue, newValue)));

        public List<(Boolean, Boolean)> PositiveChanges { get; } = [];
    }

    private sealed class MockObserver(Action onChanged) : IObserver
    {
        public void OnChanged(IObservable source, PropertyID property)
        {
            onChanged();
        }
    }
}
