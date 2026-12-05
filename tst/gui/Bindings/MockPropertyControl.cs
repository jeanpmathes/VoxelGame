// <copyright file="MockPropertyControl.cs" company="VoxelGame">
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
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls;
using VoxelGame.GUI.Controls.Templates;
using VoxelGame.GUI.Tests.Visuals;
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.GUI.Tests.Bindings;

/// <summary>
///     A control with properties that cover defaults, coercion, dependencies and change callbacks.
/// </summary>
[Observable]
[GeneratePropertyAccessors]
public partial class MockPropertyControl : Control<MockPropertyControl>
{
    /// <summary>
    ///     A plain property.
    /// </summary>
    protected static readonly Property<Int32, MockPropertyControl> NumberProperty = Property.Declare<Int32, MockPropertyControl>(
        nameof(Number),
        defaultValue: 0,
        onChanged: static (self, oldValue, newValue) => self.NumberChanges.Add((oldValue, newValue)));

    /// <summary>
    ///     A property clamped to the range from zero to <see cref="ClampMaximum" />.
    /// </summary>
    protected static readonly Property<Int32, MockPropertyControl> ClampedProperty = Property.Declare<Int32, MockPropertyControl>(
        nameof(Clamped),
        defaultValue: 5,
        static (self, value) => Math.Clamp(value, min: 0, self.ClampMaximum));

    /// <summary>
    ///     A property whose default is the value of the parent.
    /// </summary>
    protected static readonly Property<Int32, MockPropertyControl> InheritedProperty = Property.Declare<Int32, MockPropertyControl>(
        nameof(Inherited),
        static self => self.Parent is MockPropertyControl parent ? parent.Inherited.Value : 1,
        onChanged: static (self, oldValue, newValue) => self.InheritedChanges.Add((oldValue, newValue)));

    /// <summary>
    ///     A property clamped to at most the value of the parent.
    /// </summary>
    protected static readonly Property<Int32, MockPropertyControl> BoundedProperty = Property.Declare<Int32, MockPropertyControl>(
        nameof(Bounded),
        defaultValue: 10,
        static (self, value) => self.Parent is MockPropertyControl parent ? Math.Min(value, parent.Bounded.Value) : value,
        static (self, oldValue, newValue) => self.BoundedChanges.Add((oldValue, newValue)));

    /// <summary>
    ///     A property whose default and coercion both read the value of the parent, like the visibility of a control.
    ///     Each evaluation of the default is counted in <see cref="ParentReadTwiceEvaluations" />.
    /// </summary>
    protected static readonly Property<Int32, MockPropertyControl> ParentReadTwiceProperty = Property.Declare<Int32, MockPropertyControl>(
        nameof(ParentReadTwice),
        static self =>
        {
            self.ParentReadTwiceEvaluations++;

            return self.Parent is MockPropertyControl parent ? parent.ParentReadTwice.Value : 10;
        },
        static (self, value) => self.Parent is MockPropertyControl parent ? Math.Min(value, parent.ParentReadTwice.Value) : value);

    /// <summary>
    ///     A property whose default reads the <see cref="ParentReadTwiceProperty" /> of the parent, then sets it on
    ///     <see cref="RewriteTarget" /> in an untracked scope to one less, and reads it again.
    /// </summary>
    protected static readonly Property<Int32, MockPropertyControl> ReadAfterRewriteProperty = Property.Declare<Int32, MockPropertyControl>(
        nameof(ReadAfterRewrite),
        static self =>
        {
            if (self.Parent is not MockPropertyControl parent || self.RewriteTarget is not {} target)
                return -1;

            Int32 before = parent.ParentReadTwice.Value;

            using (Tracker.Untracked())
                target.ParentReadTwice = before - 1;

            return parent.ParentReadTwice.Value;
        });

    /// <summary>
    ///     A property whose default depends on other properties of the same control.
    /// </summary>
    protected static readonly Property<Int32, MockPropertyControl> DerivedProperty = Property.Declare<Int32, MockPropertyControl>(
        nameof(Derived),
        static self => self.Number.Value * 2 + self.Flag,
        onChanged: static (self, oldValue, newValue) => self.DerivedChanges.Add((oldValue, newValue)));

    /// <summary>
    ///     The value of <see cref="ObservedSource" />, or -1 without a source. The source has no relation to the control,
    ///     so this value has an observed dependency.
    /// </summary>
    protected static readonly Property<Int32, MockPropertyControl> ObservedSourceValueProperty = Property.Declare<Int32, MockPropertyControl>(
        nameof(ObservedSourceValue),
        static self => self.ObservedSource?.Value ?? -1,
        onChanged: static (self, oldValue, newValue) => self.ObservedSourceValueChanges.Add((oldValue, newValue)));

    /// <summary>
    ///     The value of <see cref="ObservedSource" />, or -1 without a source, without a change callback.
    /// </summary>
    protected static readonly Property<Int32, MockPropertyControl> SourceValueWithoutCallbackProperty = Property.Declare<Int32, MockPropertyControl>(
        nameof(SourceValueWithoutCallback),
        static self => self.ObservedSource?.Value ?? -1);

    /// <summary>
    ///     One more than <see cref="SourceValueWithoutCallbackProperty" />, without a change callback.
    /// </summary>
    protected static readonly Property<Int32, MockPropertyControl> SourceValuePlusOneProperty = Property.Declare<Int32, MockPropertyControl>(
        nameof(SourceValuePlusOne),
        static self => self.SourceValueWithoutCallback.Value + 1);

    /// <summary>
    ///     The <see cref="Number" /> of <see cref="Link" />, or -1 without a link. The link is reached through a plain
    ///     reference, not through a relation.
    /// </summary>
    protected static readonly Property<Int32, MockPropertyControl> LinkedNumberProperty = Property.Declare<Int32, MockPropertyControl>(
        nameof(LinkedNumber),
        static self => self.Link?.Number.Value ?? -1);

    /// <summary>
    ///     A property whose default depends on another property in one branch, and the other property depends on it in
    ///     the other branch.
    /// </summary>
    protected static readonly Property<Int32, MockPropertyControl> FirstOfCycleProperty = Property.Declare<Int32, MockPropertyControl>(
        nameof(FirstOfCycle),
        static self => self.Flag > 0 ? self.SecondOfCycle.Value + 1 : 0);

    /// <summary>
    ///     The other property of the cycle.
    /// </summary>
    protected static readonly Property<Int32, MockPropertyControl> SecondOfCycleProperty = Property.Declare<Int32, MockPropertyControl>(
        nameof(SecondOfCycle),
        static self => self.Flag > 0 ? 0 : self.FirstOfCycle.Value + 1);

    /// <summary>
    ///     Creates a mock control.
    /// </summary>
    public MockPropertyControl()
    {
        ClampMaximum = 3;
    }

    /// <summary>
    ///     A value read by <see cref="DerivedProperty" />.
    /// </summary>
    public partial Int32 Flag { get; set; }

    /// <summary>
    ///     The upper bound of <see cref="ClampedProperty" />.
    /// </summary>
    public partial Int32 ClampMaximum { get; set; }

    /// <summary>
    ///     The object read by <see cref="ObservedSourceValueProperty" />.
    /// </summary>
    public MockSource? ObservedSource { get; init; }

    /// <summary>
    ///     The control read by <see cref="LinkedNumberProperty" />.
    /// </summary>
    public MockPropertyControl? Link { get; init; }

    /// <summary>
    ///     The control whose <see cref="ParentReadTwice" /> the default of <see cref="ReadAfterRewriteProperty" /> sets.
    /// </summary>
    public MockPropertyControl? RewriteTarget { get; init; }

    /// <summary>
    ///     An object that only style conditions read.
    /// </summary>
    public MockSource? Condition { get; init; }

    /// <summary>
    ///     How often the default of <see cref="ParentReadTwiceProperty" /> was evaluated for this control.
    /// </summary>
    public Int32 ParentReadTwiceEvaluations { get; set; }

    /// <summary>
    ///     The changes of <see cref="Number" />, as old and new value.
    /// </summary>
    public List<(Int32, Int32)> NumberChanges { get; } = [];

    /// <summary>
    ///     The changes of <see cref="Inherited" />, as old and new value.
    /// </summary>
    public List<(Int32, Int32)> InheritedChanges { get; } = [];

    /// <summary>
    ///     The changes of <see cref="Bounded" />, as old and new value.
    /// </summary>
    public List<(Int32, Int32)> BoundedChanges { get; } = [];

    /// <summary>
    ///     The changes of <see cref="Derived" />, as old and new value.
    /// </summary>
    public List<(Int32, Int32)> DerivedChanges { get; } = [];

    /// <summary>
    ///     The changes of <see cref="ObservedSourceValue" />, as old and new value.
    /// </summary>
    public List<(Int32, Int32)> ObservedSourceValueChanges { get; } = [];

    /// <summary>
    ///     Overrides the default of <see cref="NumberProperty" /> for this type.
    /// </summary>
    /// <param name="value">The new default.</param>
    [StaticInitializationOnly]
    public static void OverrideNumber(Int32 value)
    {
        NumberProperty.Override<MockPropertyControl>(value);
    }

    /// <summary>
    ///     Adds a child control.
    /// </summary>
    /// <param name="child">The child.</param>
    public void AddChildControl(MockPropertyControl child)
    {
        AddChild(child);
    }

    /// <summary>
    ///     Removes a child control.
    /// </summary>
    /// <param name="child">The child.</param>
    public void RemoveChildControl(MockPropertyControl child)
    {
        RemoveChild(child);
    }

    /// <inheritdoc />
    protected override ControlTemplate<MockPropertyControl> CreateDefaultTemplate()
    {
        return ControlTemplate.Create<MockPropertyControl>(static _ => new MockVisual());
    }
}

/// <summary>
///     A control that overrides the default of <see cref="MockPropertyControl.NumberProperty" /> and adds a change
///     callback to it. It also overrides the default of
///     <see cref="MockPropertyControl.ObservedSourceValueProperty" /> with a value that does not use the default of
///     the base type.
/// </summary>
public sealed class MockDerivedPropertyControl : MockPropertyControl
{
    static MockDerivedPropertyControl()
    {
        NumberProperty.Override<MockDerivedPropertyControl>(static (_, baseValue) => baseValue + 100);
        ObservedSourceValueProperty.Override<MockDerivedPropertyControl>(static _ => 7);
        NumberProperty.AddChangeCallback<MockDerivedPropertyControl>(static (self, _, _) => self.BaseChangeCountsInDerivedCallback.Add(self.NumberChanges.Count));
    }

    /// <summary>
    ///     For each call of the change callback of this type, the number of changes the callback of the base type had
    ///     counted.
    /// </summary>
    public List<Int32> BaseChangeCountsInDerivedCallback { get; } = [];
}

/// <summary>
///     An observable value that counts its subscriptions.
/// </summary>
/// <param name="initialValue">The initial value.</param>
public sealed class MockSource(Int32 initialValue) : IObservable
{
    private static readonly PropertyID valueProperty = PropertyRegistry.Register<MockSource>(nameof(Value));

    private ObservableState? state;

    /// <summary>
    ///     The value.
    /// </summary>
    public Int32 Value
    {
        get
        {
            Tracker.Track(this, valueProperty);

            return field;
        }

        set
        {
            if (field == value)
                return;

            field = value;
            state?.Notify(this, valueProperty);
        }
    } = initialValue;

    /// <summary>
    ///     The number of subscriptions.
    /// </summary>
    public Int32 SubscriptionCount => state?.Count ?? 0;

    /// <inheritdoc />
    public void Subscribe(PropertyID property, IObserver observer)
    {
        ObservableState.Subscribe(ref state, property, observer);
    }

    /// <inheritdoc />
    public void Unsubscribe(PropertyID property, IObserver observer)
    {
        ObservableState.Unsubscribe(ref state, property, observer);
    }
}
