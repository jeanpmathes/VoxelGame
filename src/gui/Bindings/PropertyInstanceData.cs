// <copyright file="PropertyInstanceData.cs" company="VoxelGame">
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

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     The base class of <see cref="PropertyInstanceData{T}" />, without the type of the value.
/// </summary>
internal abstract class PropertyInstanceData(PropertyID id) : ICachingObserver
{
    /// <summary>
    ///     The identifier of the property.
    /// </summary>
    public PropertyID ID { get; } = id;

    /// <inheritdoc />
    public abstract void OnChanged(IObservable source, PropertyID changedProperty);

    /// <inheritdoc />
    public abstract void Update();

    /// <inheritdoc cref="ObservedValue{T}.MarkOutdated" />
    public abstract void MarkOutdated();

    /// <inheritdoc cref="ObservedValue{T}.StopObserving" />
    public abstract void StopObserving();

    /// <summary>
    ///     Schedules a call of the change callback at the end of the transaction, if the change callback is active.
    /// </summary>
    public abstract void ScheduleChangeCallback();

    /// <summary>
    ///     Stops calling the change callback.
    /// </summary>
    public abstract void DeactivateChangeCallback();
}

/// <summary>
///     The data that one <see cref="PropertyHost" /> keeps for one of its properties. It holds the local value or
///     binding, the <see cref="ObservedValue{T}" /> of a property with observed dependencies, and what the change
///     callback needs. A host creates it only for the properties that need it.
/// </summary>
/// <typeparam name="T">The type of the value.</typeparam>
internal sealed class PropertyInstanceData<T>(PropertyHost host, Property<T> property) : PropertyInstanceData(property.ID)
{
    // The instance data stores three values for a property, each with a different purpose.
    // The local value is the value (or binding) that was set by an outside user.
    // The observed value is a cached copy of the effective property value.
    // It is used when the value depends on observed dependencies, which can come through a local binding, the default value function, a style or coercion.
    // The reported value is the value that the change callback received last.
    // The callback is only called if the new value differs from it, and it receives it as the old value.

    private PropertyValue<T>? localValue;
    private ObservedValue<T> observedValue;
    private T reportedValue = default!;

    private Action<PropertyHost, T, T>? changeCallback;
    private Boolean isChangeCallbackScheduled;

    /// <summary>
    ///     Whether a local value or binding is set.
    /// </summary>
    public Boolean HasLocal => localValue != null;

    /// <summary>
    ///     Gets the local value. Call only when <see cref="HasLocal" /> is <see langword="true" />.
    /// </summary>
    /// <returns>The local value.</returns>
    public T GetLocalValue()
    {
        return localValue!.Value.Value;
    }

    /// <summary>
    ///     Sets the local value or binding, and stops observing the dependencies of the old value.
    /// </summary>
    /// <param name="newLocalValue">The local value or binding.</param>
    /// <returns>
    ///     <see langword="false" /> if the property already had an equal constant local value; otherwise,
    ///     <see langword="true" />.
    /// </returns>
    public Boolean SetLocal(PropertyValue<T> newLocalValue)
    {
        if (localValue is {IsConstant: true} existing && newLocalValue.IsConstant && existing == newLocalValue)
            return false;

        localValue = newLocalValue;

        StopObserving();

        return true;
    }

    /// <inheritdoc cref="ObservedValue{T}.TryGetValue" />
    public Boolean TryGetObservedValue(out T currentValue)
    {
        return observedValue.TryGetValue(out currentValue);
    }

    /// <summary>
    ///     Keeps a value and subscribes to its observed dependencies.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="observedDependencies">The observed dependencies of the value.</param>
    public void Observe(T value, ReadOnlySpan<Dependency> observedDependencies)
    {
        observedValue.Observe(value, observedDependencies, this);
    }

    /// <inheritdoc />
    public override void StopObserving()
    {
        observedValue.StopObserving(this);
    }

    /// <inheritdoc />
    public override void MarkOutdated()
    {
        observedValue.MarkOutdated();
    }

    /// <inheritdoc />
    public override void OnChanged(IObservable source, PropertyID changedProperty)
    {
        if (!observedValue.IsCurrent)
            return;

        observedValue.MarkOutdated();

        PropertyChangeNotifier.NotifyChanged(host, ID);
    }

    /// <summary>
    ///     Reads the current value, so that the change callback is called with that value as the old value when the
    ///     property next changes. The host must be active.
    /// </summary>
    /// <param name="callback">The change callback.</param>
    public void ActivateChangeCallback(Action<PropertyHost, T, T> callback)
    {
        changeCallback = callback;
        reportedValue = Read();
    }

    /// <inheritdoc />
    public override void DeactivateChangeCallback()
    {
        changeCallback = null;
        isChangeCallbackScheduled = false;
        reportedValue = default!;
    }

    /// <inheritdoc />
    public override void ScheduleChangeCallback()
    {
        if (changeCallback == null || isChangeCallbackScheduled)
            return;

        isChangeCallbackScheduled = true;
        ObservableTransaction.ScheduleUpdate(this);
    }

    /// <inheritdoc />
    public override void Update()
    {
        Action<PropertyHost, T, T>? callback = changeCallback;

        if (!isChangeCallbackScheduled || callback == null)
            return;

        isChangeCallbackScheduled = false;

        T newValue = Read();

        if (EqualityComparer<T>.Default.Equals(reportedValue, newValue))
            return;

        T oldValue = reportedValue;
        reportedValue = newValue;

        callback(host, oldValue, newValue);
    }

    private T Read()
    {
        using Evaluation.Scope untracked = Evaluation.Untracked();

        return property.GetValue(host);
    }
}
