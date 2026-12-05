// <copyright file="PropertyHost.cs" company="VoxelGame">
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
using System.Diagnostics.CodeAnalysis;
using VoxelGame.Toolkit.Collections;
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     Base class of the objects that host <see cref="Property" /> values, such as controls and visuals. A host stores
///     nothing for a property until the property needs it. It allocates the <see cref="PropertyInstanceData" /> of a
///     property only when a local value is set, the property has a change callback, or its value has
///     <see cref="ObservedValue{T}">observed dependencies</see>.
/// </summary>
public abstract class PropertyHost : IObservable
{
    private ObservableState? observableState;
    private InstanceDataTable instanceData;

    /// <summary>
    ///     The metadata of the type of this host.
    /// </summary>
    internal HostTypeMetadata TypeMetadata => field ??= HostTypeMetadata.Get(GetType());

    /// <summary>
    ///     Whether the properties observe their observed dependencies and call their change callbacks. A control is
    ///     active while it is attached to a canvas, and a visual while it is attached to a template owner.
    /// </summary>
    internal Boolean IsActive { get; private set; }

    /// <summary>
    ///     Activates the properties so that their observed dependencies are observed and their change callbacks are
    ///     called.
    /// </summary>
    protected void ActivateProperties()
    {
        if (IsActive)
            return;

        IsActive = true;

        using ObservableTransaction.Scope transaction = ObservableTransaction.Begin();

        TypeMetadata.ActivateProperties(this);
    }

    /// <summary>
    ///     Deactivates the properties so that no observed dependencies are observed and no change callbacks are called.
    /// </summary>
    protected void DeactivateProperties()
    {
        if (!IsActive)
            return;

        IsActive = false;

        foreach (PropertyInstanceData data in instanceData.All)
        {
            data.DeactivateChangeCallback();
            data.StopObserving();
        }
    }

    /// <summary>
    ///     Sets a local value or binding for the specified property on this instance.
    ///     A value read from a property of a host is stored as its current value. To keep the value in sync with that
    ///     property, set a binding.
    /// </summary>
    /// <param name="property">The property to set.</param>
    /// <param name="value">The local value or binding to assign.</param>
    /// <typeparam name="T">The type of the property value.</typeparam>
    public void SetLocal<T>(Property<T> property, PropertyValue<T> value)
    {
        Evaluation.ThrowIfRecording();

        if (value.IsBoundToHost)
            value = new PropertyValue<T>(value.Value);

        if (GetOrCreateInstanceData(property).SetLocal(value))
            NotifyProperty(property.ID);
    }

    /// <summary>
    ///     Sets a constant local value for the specified property on this instance.
    /// </summary>
    /// <param name="property">The property to set.</param>
    /// <param name="constantValue">The constant value to assign.</param>
    /// <typeparam name="T">The type of the property value.</typeparam>
    public void SetLocal<T>(Property<T> property, T constantValue)
    {
        SetLocal(property, new PropertyValue<T>(constantValue));
    }

    /// <summary>
    ///     Sets a local binding for the specified property on this instance.
    /// </summary>
    /// <param name="property">The property to set.</param>
    /// <param name="binding">The binding to assign.</param>
    /// <typeparam name="T">The type of the property value.</typeparam>
    public void SetLocal<T>(Property<T> property, Binding<T> binding)
    {
        SetLocal(property, new PropertyValue<T>(binding));
    }

    /// <summary>
    ///     Gets the value that the styles of this object provide for a property, if they provide one.
    /// </summary>
    /// <param name="property">The property to look up.</param>
    /// <param name="value">The styled value, if provided.</param>
    /// <typeparam name="T">The type of the property value.</typeparam>
    /// <returns><see langword="true" /> if a style provides a value for the property.</returns>
    internal virtual Boolean TryGetStyledValue<T>(Property<T> property, [MaybeNullWhen(false)] out T value)
    {
        value = default;

        return false;
    }

    /// <summary>
    ///     Notifies everything affected by a change of a property, using <see cref="PropertyChangeNotifier" />.
    /// </summary>
    /// <param name="propertyID">The property whose value has changed.</param>
    /// <exception cref="InvalidOperationException">Thrown if called while an observable expression is evaluated.</exception>
    protected internal void NotifyProperty(PropertyID propertyID)
    {
        Evaluation.ThrowIfRecording();

        using ObservableTransaction.Scope transaction = ObservableTransaction.Begin();

        PropertyChangeNotifier.NotifyChanged(this, propertyID);
    }

    /// <summary>
    ///     Gets the relation that a property of this host holds and the object it currently leads to. For example,
    ///     <see cref="Controls.Control.Parent" /> holds <see cref="Relation.Parent" /> and leads to the parent. An
    ///     evaluation that reads such a property reaches the object through the relation, tracked by
    ///     <see cref="RelationTargets" />.
    /// </summary>
    /// <param name="property">The property of this host.</param>
    /// <param name="relation">The relation that the property holds.</param>
    /// <param name="target">The object that the property currently leads to.</param>
    /// <returns>
    ///     <see langword="true" /> if the property holds a relation and leads to an object, <see langword="false" />
    ///     otherwise.
    /// </returns>
    internal virtual Boolean TryGetRelationHeldBy(PropertyID property, out Relation relation, [NotNullWhen(true)] out IObservable? target)
    {
        relation = Relation.Self;
        target = null;

        return false;
    }

    /// <summary>
    ///     Adds the objects that every evaluation on this host reaches through a relation, even if it did not read the
    ///     property that holds the relation. Only a relation that does not change while the host is attached can be
    ///     fixed in this way.
    /// </summary>
    /// <param name="targets">The targets to add to.</param>
    internal virtual void AddFixedRelationTargets(ref RelationTargets targets) {}

    /// <summary>
    ///     Adds the hosts whose properties can have a relation dependency on this host, with the <see cref="Relation" />
    ///     of this host to them. Each added host must reach this host through the added relation, either via a property
    ///     reported by <see cref="TryGetRelationHeldBy" /> or as a fixed target added by
    ///     <see cref="AddFixedRelationTargets" />.
    /// </summary>
    /// <param name="hosts">The list to add to.</param>
    internal virtual void CollectDependingHosts(PooledList<(PropertyHost Host, Relation Relation)> hosts) {}

    /// <summary>
    ///     Called when a property of this host has changed, before its observers are notified.
    /// </summary>
    /// <param name="propertyID">The changed property.</param>
    internal virtual void OnPropertyChanged(PropertyID propertyID) {}

    internal void NotifyObservers(PropertyID propertyID)
    {
        observableState?.Notify(this, propertyID);
    }

    internal PropertyInstanceData? GetInstanceData(PropertyID id)
    {
        return instanceData.Find(id);
    }

    internal PropertyInstanceData<T>? GetInstanceData<T>(PropertyID id)
    {
        return (PropertyInstanceData<T>?) instanceData.Find(id);
    }

    internal PropertyInstanceData<T> GetOrCreateInstanceData<T>(Property<T> property)
    {
        return instanceData.GetOrAdd(this, property);
    }

    #region OBSERVABLE

    /// <inheritdoc />
    public void Subscribe(PropertyID property, IObserver observer)
    {
        ObservableState.Subscribe(ref observableState, property, observer);
    }

    /// <inheritdoc />
    public void Unsubscribe(PropertyID property, IObserver observer)
    {
        ObservableState.Unsubscribe(ref observableState, property, observer);
    }

    #endregion OBSERVABLE
}
