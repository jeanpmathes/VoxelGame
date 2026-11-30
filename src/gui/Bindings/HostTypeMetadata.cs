// <copyright file="HostTypeMetadata.cs" company="VoxelGame">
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
using System.Runtime.CompilerServices;
using VoxelGame.Core.App;
using VoxelGame.Toolkit.Observable;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     The per-type metadata of a <see cref="PropertyHost" /> type, which all hosts of the type share. It holds the
///     <see cref="PropertyMetadata" /> of each <see cref="Property" /> of the type and the dependencies found while
///     evaluating these properties. It is built from the <see cref="PropertyDeclarations" /> when a host of the type
///     first reads a property.
/// </summary>
internal sealed class HostTypeMetadata
{
    /// <summary>
    ///     The metadata of the properties, grouped by the type in the hierarchy that declared them.
    /// </summary>
    private readonly OwnerMetadata[] metadataByOwner;

    /// <summary>
    ///     The metadata of the properties that have a change callback, which are also in
    ///     <see cref="metadataByOwner" />. Activation reads only these.
    /// </summary>
    private readonly PropertyMetadata[] metadataWithChangeCallbacks;

    private readonly RelationReaderLookup relationReaders = new();
    private readonly List<PropertyID> propertiesWithObservedDependencies = [];

    private HostTypeMetadata(Type type, OwnerMetadata[] metadataByOwner, PropertyMetadata[] metadataWithChangeCallbacks)
    {
        Type = type;

        this.metadataByOwner = metadataByOwner;
        this.metadataWithChangeCallbacks = metadataWithChangeCallbacks;
    }

    /// <summary>
    ///     The host type.
    /// </summary>
    public Type Type { get; }

    /// <summary>
    ///     Gets the metadata of a host type, building it on first use.
    /// </summary>
    /// <param name="type">The host type.</param>
    /// <returns>The metadata.</returns>
    public static HostTypeMetadata Get(Type type)
    {
        if (PropertyDeclarations.TryGetMetadata(type, out HostTypeMetadata? existing))
            return existing;

        List<Type> hierarchy = GetHostTypeHierarchy(type);

        RunClassConstructors(hierarchy);

        return PropertyDeclarations.GetOrCreateMetadata(type, hierarchy);
    }

    /// <summary>
    ///     Creates the metadata of a host type, with one entry for each type of the hierarchy that declares properties.
    /// </summary>
    /// <param name="type">The host type.</param>
    /// <param name="hierarchy">The host type and its base types that are hosts, starting with the base-most type.</param>
    /// <param name="declaredProperties">The properties that each type of the hierarchy declares, in the same order.</param>
    /// <returns>The metadata.</returns>
    public static HostTypeMetadata Create(Type type, IReadOnlyList<Type> hierarchy, IReadOnlyList<IReadOnlyList<Property>> declaredProperties)
    {
        List<OwnerMetadata> byOwner = [];
        List<PropertyMetadata> withChangeCallbacks = [];

        foreach (IReadOnlyList<Property> declared in declaredProperties)
        {
            if (declared.Count == 0)
                continue;

            OwnerMetadata owner = OwnerMetadata.Create(declared, hierarchy);
            byOwner.Add(owner);

            foreach (PropertyMetadata? metadata in owner.Metadata)
            {
                if (metadata is {HasChangeCallback: true})
                    withChangeCallbacks.Add(metadata);
            }
        }

        return new HostTypeMetadata(type, [.. byOwner], [.. withChangeCallbacks]);
    }

    /// <summary>
    ///     Gets a property of the type.
    /// </summary>
    /// <param name="id">The identifier of the property.</param>
    /// <returns>The property, or <see langword="null" /> if the type has no property with this identifier.</returns>
    public Property? GetProperty(PropertyID id)
    {
        return FindMetadata(id)?.Property;
    }

    /// <summary>
    ///     Gets the default value of a property on a host of this type.
    /// </summary>
    /// <param name="property">The property.</param>
    /// <param name="host">The host.</param>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <returns>The default value.</returns>
    public T GetDefaultValue<T>(Property<T> property, PropertyHost host)
    {
        return FindMetadata(property.ID) is not PropertyMetadata<T> metadata
            ? throw Exceptions.InvalidOperation($"The property {property} is not a property of {Type.Name}.")
            : metadata.GetDefaultValue(host);
    }

    /// <summary>
    ///     Activates the properties of a host. An inactive host does not subscribe to the observed dependencies of its
    ///     properties, so their values might have changed without a notification. This method notifies each property that
    ///     has observed dependencies. The notification also reaches the properties and observers that read it. These
    ///     observers read the values again, which subscribes the host to the observed dependencies. Then this method
    ///     activates the change callbacks.
    /// </summary>
    /// <param name="host">The host, which must be active.</param>
    public void ActivateProperties(PropertyHost host)
    {
        for (Int32 index = 0; index < propertiesWithObservedDependencies.Count; index++)
            PropertyChangeNotifier.NotifyChanged(host, propertiesWithObservedDependencies[index]);

        foreach (PropertyMetadata metadata in metadataWithChangeCallbacks)
            metadata.ActivateChangeCallback(host);
    }

    /// <summary>
    ///     Gets the properties of this type that read a source property through a relation. Properties that read it only
    ///     as an observed dependency are not included, because their subscriptions notify them.
    /// </summary>
    /// <param name="source">The source property.</param>
    /// <param name="relation">What the host of the source property is to the reading host.</param>
    /// <returns>The reading properties.</returns>
    public IReadOnlyList<PropertyID> GetRelationReaders(PropertyID source, Relation relation)
    {
        return relationReaders.GetReaders(source, relation);
    }

    /// <summary>
    ///     Adds a source property that a property of this type reads through a relation, which is a relation dependency
    ///     of that property. It is stored for the type, so the same read on every host of the type needs no subscription.
    /// </summary>
    /// <param name="reader">The reading property, which is a property of this type.</param>
    /// <param name="source">The source property, which the reader depends on.</param>
    /// <param name="relation">What the host of the source property is to the reading host.</param>
    public void AddRelationSource(PropertyID reader, PropertyID source, Relation relation)
    {
        Application.ThrowIfNotOnMainThread(this);

        relationReaders.AddSource(reader, source, relation);
    }

    /// <summary>
    ///     Adds a property of this type that had an observed dependency in an evaluation on any host. The dependencies
    ///     themselves belong to the host and are kept in its <see cref="PropertyInstanceData" />.
    /// </summary>
    /// <param name="property">The property.</param>
    public void AddPropertyWithObservedDependencies(PropertyID property)
    {
        Application.ThrowIfNotOnMainThread(this);

        if (!propertiesWithObservedDependencies.Contains(property))
            propertiesWithObservedDependencies.Add(property);
    }

    /// <summary>
    ///     Gets the type and its base types, from the first subtype of <see cref="PropertyHost" /> down to the type.
    /// </summary>
    private static List<Type> GetHostTypeHierarchy(Type type)
    {
        IReadOnlyList<Type> typeAndBaseTypes = Reflections.GetTypeHierarchy(type, includeInterfaces: false);
        List<Type> hierarchy = [];

        for (Int32 index = typeAndBaseTypes.Count - 1; index >= 0; index--)
        {
            if (typeAndBaseTypes[index].IsSubclassOf(typeof(PropertyHost)))
                hierarchy.Add(typeAndBaseTypes[index]);
        }

        return hierarchy;
    }

    /// <summary>
    ///     Runs the static constructors of all types in the hierarchy. Must be called without holding the lock of
    ///     <see cref="PropertyDeclarations" />; otherwise, a class constructor running on another thread could wait for
    ///     the lock while this thread waits for that class constructor.
    /// </summary>
    private static void RunClassConstructors(List<Type> hierarchy)
    {
        foreach (Type type in hierarchy)
            RuntimeHelpers.RunClassConstructor(type.TypeHandle);
    }

    private PropertyMetadata? FindMetadata(PropertyID id)
    {
        foreach (OwnerMetadata owner in metadataByOwner)
        {
            if (owner.Owner != id.Owner)
                continue;

            return id.Index < owner.Metadata.Length ? owner.Metadata[id.Index] : null;
        }

        return null;
    }

    /// <summary>
    ///     The metadata of the properties that one type declares, indexed by the index of their
    ///     <see cref="PropertyID" />.
    /// </summary>
    private readonly record struct OwnerMetadata(UInt32 Owner, PropertyMetadata?[] Metadata)
    {
        public static OwnerMetadata Create(IReadOnlyList<Property> declared, IReadOnlyList<Type> hierarchy)
        {
            UInt32 propertyCount = 0;

            foreach (Property property in declared)
                propertyCount = Math.Max(propertyCount, property.ID.Index + 1);

            PropertyMetadata?[] metadata = new PropertyMetadata?[propertyCount];

            foreach (Property property in declared)
                metadata[property.ID.Index] = property.CreateMetadata(hierarchy);

            return new OwnerMetadata(declared[0].ID.Owner, metadata);
        }
    }
}
