// <copyright file="Property.cs" company="VoxelGame">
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
using System.Diagnostics;
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Visuals;
using VoxelGame.Toolkit.Collections;
using VoxelGame.Toolkit.Observable;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     Delegate for coercing a property value based on host state.
/// </summary>
/// <typeparam name="THost">The host type.</typeparam>
/// <typeparam name="T">The property value type.</typeparam>
/// <param name="host">The host object instance.</param>
/// <param name="baseValue">The raw uncoerced value.</param>
/// <returns>The coerced property value.</returns>
public delegate T Coerce<in THost, T>(THost host, T baseValue);

/// <summary>
///     A property of a <see cref="PropertyHost" />, such as a control or a visual. Unlike a C# property, its value is
///     not stored in a field. The value comes from the local value or binding, else from a style, else from the default
///     value, and is then coerced. Hosted properties can be observed and bound, and their values update when the
///     objects they read change. Declare a property in a static field of its host type, with
///     <see cref="Declare{TValue, THost}(string, TValue, Coerce{THost, TValue}?, Action{THost,TValue,TValue}?, Boolean?)" /> or
///     <see cref="VisualProperty.Declare{TValue, TVisual}(String, Func{TVisual, TValue}, Invalidation, Action{TVisual, TValue, TValue}?, Boolean?)" />.
///     All declarations, overrides and host callbacks of a type must be registered before a host of the type or a
///     subtype first reads a property, so register them in static field initializers or a static constructor.
/// </summary>
public abstract class Property
{
    private protected Property(PropertyID id, String name, Type ownerType, Type valueType)
    {
        ID = id;
        Name = name;
        OwnerType = ownerType;
        ValueType = valueType;

        PropertyDeclarations.Declare(this);
    }

    /// <summary>
    ///     The global unique identifier of this property.
    /// </summary>
    public PropertyID ID { get; }

    /// <summary>
    ///     The name of this property.
    /// </summary>
    public String Name { get; }

    /// <summary>
    ///     The type owning this property declaration.
    /// </summary>
    public Type OwnerType { get; }

    /// <summary>
    ///     The type of the value stored in this property.
    /// </summary>
    public Type ValueType { get; }

    /// <summary>
    ///     Declares a statically registered property with a constant default value.
    /// </summary>
    /// <typeparam name="TValue">The type of the property value.</typeparam>
    /// <typeparam name="THost">The host type.</typeparam>
    /// <param name="name">The property name.</param>
    /// <param name="defaultValue">The constant default value.</param>
    /// <param name="coerce">Optional coercion logic applied to values.</param>
    /// <param name="onChanged">Optional callback invoked with the old and new value when the property changes.</param>
    /// <param name="alwaysCache">Whether the property is always cached. See <see cref="Property{T}.IsAlwaysCached" />.</param>
    /// <returns>The declared property definition.</returns>
    [StaticInitializationOnly]
    public static Property<TValue, THost> Declare<TValue, THost>(
        String name,
        TValue defaultValue,
        [StaticDelegateOnly] Coerce<THost, TValue>? coerce = null,
        [StaticDelegateOnly] Action<THost, TValue, TValue>? onChanged = null,
        Boolean? alwaysCache = null)
        where THost : PropertyHost
    {
        return new Property<TValue, THost>(PropertyRegistry.Register<THost>(name), name, _ => defaultValue, coerce, onChanged, alwaysCache);
    }

    /// <summary>
    ///     Declares a statically registered property with a computed default value.
    /// </summary>
    /// <typeparam name="TValue">The type of the property value.</typeparam>
    /// <typeparam name="THost">The host type.</typeparam>
    /// <param name="name">The property name.</param>
    /// <param name="computeDefault">Function computing the default value from host state.</param>
    /// <param name="coerce">Optional coercion logic applied to values.</param>
    /// <param name="onChanged">Optional callback invoked with the old and new value when the property changes.</param>
    /// <param name="alwaysCache">Whether the property is always cached. See <see cref="Property{T}.IsAlwaysCached" />.</param>
    /// <returns>The declared property definition.</returns>
    [StaticInitializationOnly]
    public static Property<TValue, THost> Declare<TValue, THost>(
        String name,
        [StaticDelegateOnly] Func<THost, TValue> computeDefault,
        [StaticDelegateOnly] Coerce<THost, TValue>? coerce = null,
        [StaticDelegateOnly] Action<THost, TValue, TValue>? onChanged = null,
        Boolean? alwaysCache = null)
        where THost : PropertyHost
    {
        return new Property<TValue, THost>(PropertyRegistry.Register<THost>(name), name, computeDefault, coerce, onChanged, alwaysCache);
    }

    /// <inheritdoc />
    public override String ToString()
    {
        return ID.ToString();
    }

    /// <summary>
    ///     Creates the metadata of this property for a host type, applying the overrides and host callbacks of each type
    ///     in the hierarchy.
    /// </summary>
    /// <param name="hierarchy">The host type and its base types that are hosts, starting with the base-most type.</param>
    /// <returns>The metadata.</returns>
    internal abstract PropertyMetadata CreateMetadata(IReadOnlyList<Type> hierarchy);
}

/// <summary>
///     A property whose values are of type <typeparamref name="T" />. The shared part of control properties and
///     visual properties.
/// </summary>
/// <typeparam name="T">The type of the property value.</typeparam>
public abstract class Property<T> : Property
{
    private readonly List<(Type Type, Func<Func<PropertyHost, T>, Func<PropertyHost, T>> Apply)> overrides = [];
    private readonly List<(Type Type, Action<PropertyHost, T, T> Callback)> changeCallbacks = [];

    private readonly Boolean? alwaysCache;

    private Func<PropertyHost, T> defaultValue = null!;

    private protected Property(PropertyID id, String name, Type ownerType, Boolean? alwaysCache)
        : base(id, name, ownerType, typeof(T))
    {
        this.alwaysCache = alwaysCache;
    }

    /// <summary>
    ///     Whether an attached <see cref="PropertyHost" /> caches the value between reads when all dependencies of the
    ///     property are reads through a <see cref="Relation" />. A property with
    ///     <see cref="ObservedValue{T}">observed dependencies</see> is cached anyway, so this has no effect on it. Caching
    ///     makes reads faster for a property that is expensive to evaluate, such as one inherited from the parent along a
    ///     long chain of hosts. Leaving the parameter <see langword="null" /> means <see langword="false" />, but debug
    ///     builds require an explicit value for some properties.
    /// </summary>
    public Boolean IsAlwaysCached => alwaysCache == true;

    /// <summary>
    ///     Gets the current value of this property on the specified host.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <returns>The value.</returns>
    public T GetValue(PropertyHost host)
    {
        Evaluation.Read(host, ID);

        PropertyInstanceData<T>? data = host.GetInstanceData<T>(ID);

        if (data != null && data.TryGetObservedValue(out T observed))
            return observed;

        if (Evaluation.TryGetRemembered(host, ID, out T remembered))
            return remembered;

        T value = Evaluate(host, data);

        Evaluation.Remember(host, ID, value);

        return value;
    }

    private T Evaluate(PropertyHost host, PropertyInstanceData<T>? data)
    {
        T value;
        PooledList<Dependency>? observedDependencies;

        using (Evaluation.Scope evaluation = Evaluation.Begin())
        {
            value = Compute(host, data, out Boolean isDefault);
            observedDependencies = LearnDependencies(host, evaluation.Dependencies, isDefault);
        }

        if (observedDependencies == null)
        {
            if (IsAlwaysCached && host.IsActive)
                (data ?? host.GetOrCreateInstanceData(this)).Observe(value, ReadOnlySpan<Dependency>.Empty);
            else
                data?.StopObserving();

            return value;
        }

        using (observedDependencies)
        {
            host.TypeMetadata.AddPropertyWithObservedDependencies(ID);

            if (host.IsActive)
                (data ?? host.GetOrCreateInstanceData(this)).Observe(value, observedDependencies.AsSpan());
        }

        return value;
    }

    private T Compute(PropertyHost host, PropertyInstanceData<T>? data, out Boolean isDefault)
    {
        T value;
        isDefault = false;

        if (data is {HasLocal: true})
        {
            value = data.GetLocalValue();
        }
        else if (!host.TryGetStyledValue(this, out value!))
        {
            value = host.TypeMetadata.GetDefaultValue(this, host);
            isDefault = true;
        }

        return Coerce(host, value);
    }

    /// <summary>
    ///     Learns the dependencies of this property from one evaluation. The relation dependencies are added to the
    ///     <see cref="HostTypeMetadata" /> of the host type, so that a change of the read property notifies this one.
    /// </summary>
    /// <param name="host">The host of the evaluated value.</param>
    /// <param name="dependencies">The dependencies of the evaluation.</param>
    /// <param name="isDefault">Whether the evaluated value is the default value, before coercion.</param>
    /// <returns>The observed dependencies, which the caller must dispose, or <see langword="null" /> if there are none.</returns>
    private PooledList<Dependency>? LearnDependencies(PropertyHost host, ReadOnlySpan<Dependency> dependencies, Boolean isDefault)
    {
        if (dependencies.IsEmpty)
            return null;

        PooledList<Dependency>? observedDependencies = null;
        HostTypeMetadata metadata = host.TypeMetadata;

        using Evaluation.Scope untracked = Evaluation.Untracked();

        RelationTargets targets = GetRelationTargets(host, dependencies);

        foreach (Dependency dependency in dependencies)
        {
            if (targets.TryGetRelationOf(dependency.Source, out Relation relation))
            {
                metadata.AddRelationSource(ID, dependency.Property, relation);
            }
            else
            {
                observedDependencies ??= PooledList<Dependency>.Rent();
                observedDependencies.Add(dependency);
            }
        }

        CheckIfPropertyReadsItselfFromParentAndSuggestCaching(dependencies, targets, isDefault, observedDependencies);

        return observedDependencies;
    }

    [Conditional("DEBUG")]
    private void CheckIfPropertyReadsItselfFromParentAndSuggestCaching(ReadOnlySpan<Dependency> dependencies, in RelationTargets targets, Boolean isDefault, PooledList<Dependency>? observedDependencies)
    {
        if (alwaysCache != null || !isDefault || observedDependencies != null)
            return;

        foreach (Dependency dependency in dependencies)
        {
            if (dependency.Property != ID || !targets.TryGetRelationOf(dependency.Source, out Relation relation) || relation != Relation.Parent)
                continue;

            throw Exceptions.MissedOptimization(
                $"The default value of the property {Name} of {OwnerType.Name} reads the same property of the parent. Such values are usually expensive to evaluate. Declaring the property with alwaysCache: true is recommended, as it caches the value and makes reads faster. Declaring it with alwaysCache: false keeps the current behavior and suppresses this exception.");
        }
    }

    private static RelationTargets GetRelationTargets(PropertyHost host, ReadOnlySpan<Dependency> dependencies)
    {
        RelationTargets targets = new(host);
        host.AddFixedRelationTargets(ref targets);

        foreach (Dependency dependency in dependencies)
        {
            if (ReferenceEquals(dependency.Source, host) && host.TryGetRelationHeldBy(dependency.Property, out Relation relation, out IObservable? target))
                targets.Add(relation, target);
        }

        return targets;
    }

    /// <summary>
    ///     Applies the coercion of this property.
    /// </summary>
    private protected virtual T Coerce(PropertyHost host, T value)
    {
        return value;
    }

    private protected void SetDefault<THost>(Func<THost, T> computeDefault) where THost : PropertyHost
    {
        defaultValue = host => computeDefault((THost) host);
    }

    private protected void AddOverride<TDerived>(Func<TDerived, T, T> function) where TDerived : PropertyHost
    {
        PropertyDeclarations.AddOverride(overrides, typeof(TDerived), baseDefault => host => function((TDerived) host, baseDefault(host)));
    }

    private protected void AddOverride<TDerived>(Func<TDerived, T> function) where TDerived : PropertyHost
    {
        PropertyDeclarations.AddOverride(overrides, typeof(TDerived), _ => host => function((TDerived) host));
    }

    private protected void AddOverride<TDerived>(T value) where TDerived : PropertyHost
    {
        PropertyDeclarations.AddOverride(overrides, typeof(TDerived), _ => _ => value);
    }

    private protected void AddHostCallback<TDerived>(Action<TDerived, T, T> callback) where TDerived : PropertyHost
    {
        PropertyDeclarations.AddHostCallback(changeCallbacks, typeof(TDerived), (host, oldValue, newValue) => callback((TDerived) host, oldValue, newValue));
    }

    internal override PropertyMetadata CreateMetadata(IReadOnlyList<Type> hierarchy)
    {
        return PropertyMetadata<T>.Create(this, defaultValue, overrides, changeCallbacks, hierarchy);
    }
}

/// <summary>
///     A property declared on the host type <typeparamref name="THost" /> with
///     <see cref="Property.Declare{TValue, THost}(String, TValue, Coerce{THost, TValue}?, Action{THost, TValue, TValue}?, Boolean?)" />.
/// </summary>
/// <typeparam name="TValue">The type of the property value.</typeparam>
/// <typeparam name="THost">The host type declaring the property.</typeparam>
public class Property<TValue, THost> : Property<TValue>
    where THost : PropertyHost
{
    private readonly Coerce<THost, TValue>? coerce;

    internal Property(
        PropertyID id,
        String name,
        Func<THost, TValue> computeDefault,
        Coerce<THost, TValue>? coerce,
        Action<THost, TValue, TValue>? onChanged,
        Boolean? alwaysCache)
        : base(id, name, typeof(THost), alwaysCache)
    {
        this.coerce = coerce;

        SetDefault(computeDefault);

        if (onChanged != null)
            AddHostCallback(onChanged);
    }

    /// <summary>
    ///     Gets the property value accessor for this property on the specified host instance.
    /// </summary>
    /// <param name="host">The host object.</param>
    /// <returns>A property value accessor bound to the host object.</returns>
    public PropertyValue<TValue> Get(THost host)
    {
        return new PropertyValue<TValue>(this, host);
    }

    /// <summary>
    ///     Sets the value or binding of this property on the specified host instance.
    /// </summary>
    /// <param name="host">The host object.</param>
    /// <param name="value">The value or binding to assign.</param>
    public void Set(THost host, PropertyValue<TValue> value)
    {
        host.SetLocal(this, value);
    }

    /// <summary>
    ///     Overrides the default value for a derived host type, based on the default value of its base type.
    /// </summary>
    /// <param name="function">Computes the default value from the host and the default value of the base type.</param>
    /// <typeparam name="TDerived">The derived host type.</typeparam>
    [StaticInitializationOnly]
    public void Override<TDerived>([StaticDelegateOnly] Func<TDerived, TValue, TValue> function) where TDerived : THost
    {
        AddOverride(function);
    }

    /// <summary>
    ///     Overrides the default value for a derived host type with a value computed from the host. The default value of
    ///     the base type is not computed.
    /// </summary>
    /// <param name="function">Computes the default value from the host.</param>
    /// <typeparam name="TDerived">The derived host type.</typeparam>
    [StaticInitializationOnly]
    public void Override<TDerived>([StaticDelegateOnly] Func<TDerived, TValue> function) where TDerived : THost
    {
        AddOverride(function);
    }

    /// <summary>
    ///     Overrides the default value for a derived host type with a constant value.
    /// </summary>
    /// <param name="value">The default value.</param>
    /// <typeparam name="TDerived">The derived host type.</typeparam>
    [StaticInitializationOnly]
    public void Override<TDerived>(TValue value) where TDerived : THost
    {
        AddOverride<TDerived>(value);
    }

    /// <summary>
    ///     Adds a host callback for a derived host type, called after the host callbacks of its base types.
    /// </summary>
    /// <param name="callback">The callback, called with the host, the old value and the new value.</param>
    /// <typeparam name="TDerived">The derived host type.</typeparam>
    [StaticInitializationOnly]
    public void AddChangeCallback<TDerived>([StaticDelegateOnly] Action<TDerived, TValue, TValue> callback) where TDerived : THost
    {
        AddHostCallback(callback);
    }

    private protected override TValue Coerce(PropertyHost host, TValue value)
    {
        return coerce != null ? coerce((THost) host, value) : value;
    }
}
