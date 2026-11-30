// <copyright file="PropertyDeclarations.cs" company="VoxelGame">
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
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     Keeps the declarations, overrides and host callbacks of properties, and the <see cref="HostTypeMetadata" /> that
///     is built from them for each host type. Once the metadata of a type is built, the properties of the type and its
///     base types can no longer be declared, overridden or given host callbacks. The class is thread-safe.
/// </summary>
internal static class PropertyDeclarations
{
    private static readonly Lock declarationLock = new();
    private static readonly Dictionary<Type, TypeEntry> entries = [];

    /// <summary>
    ///     Declares a property for its owner type.
    /// </summary>
    /// <param name="property">The property.</param>
    /// <exception cref="InvalidOperationException">Thrown if the metadata of the owner type or a subtype exists already.</exception>
    public static void Declare(Property property)
    {
        lock (declarationLock)
        {
            ThrowIfMetadataExistsForTypeOrSubtype(property.OwnerType);
            GetEntry(property.OwnerType).Properties.Add(property);
        }
    }

    /// <summary>
    ///     Adds an override of the default value of a property for a host type.
    /// </summary>
    /// <param name="overrides">The overrides of the property.</param>
    /// <param name="hostType">The host type.</param>
    /// <param name="apply">
    ///     Creates the function that computes the default value of the host type from the function of the base
    ///     type.
    /// </param>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <exception cref="InvalidOperationException">Thrown if the metadata of the host type or a subtype exists already.</exception>
    public static void AddOverride<T>(List<(Type, Func<Func<PropertyHost, T>, Func<PropertyHost, T>>)> overrides, Type hostType, Func<Func<PropertyHost, T>, Func<PropertyHost, T>> apply)
    {
        lock (declarationLock)
        {
            ThrowIfMetadataExistsForTypeOrSubtype(hostType);
            overrides.Add((hostType, apply));
        }
    }

    /// <summary>
    ///     Adds a host callback of a property for a host type.
    /// </summary>
    /// <param name="callbacks">The host callbacks of the property.</param>
    /// <param name="hostType">The host type.</param>
    /// <param name="callback">Called with the old and the new value when the property changes.</param>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <exception cref="InvalidOperationException">Thrown if the metadata of the host type or a subtype exists already.</exception>
    public static void AddHostCallback<T>(List<(Type, Action<PropertyHost, T, T>)> callbacks, Type hostType, Action<PropertyHost, T, T> callback)
    {
        lock (declarationLock)
        {
            ThrowIfMetadataExistsForTypeOrSubtype(hostType);
            callbacks.Add((hostType, callback));
        }
    }

    /// <summary>
    ///     Gets the metadata of a host type, if it is built.
    /// </summary>
    /// <param name="type">The host type.</param>
    /// <param name="metadata">The metadata.</param>
    /// <returns><see langword="true" /> if the metadata is built.</returns>
    public static Boolean TryGetMetadata(Type type, [NotNullWhen(true)] out HostTypeMetadata? metadata)
    {
        lock (declarationLock)
        {
            metadata = entries.GetValueOrDefault(type)?.Metadata;

            return metadata != null;
        }
    }

    /// <summary>
    ///     Gets the metadata of a host type, building it if it is not built yet. The class constructors of the hierarchy
    ///     must have run, so that all declarations are known.
    /// </summary>
    /// <param name="type">The host type.</param>
    /// <param name="hierarchy">The host type and its base types that are hosts, starting with the base-most type.</param>
    /// <returns>The metadata.</returns>
    public static HostTypeMetadata GetOrCreateMetadata(Type type, IReadOnlyList<Type> hierarchy)
    {
        lock (declarationLock)
        {
            TypeEntry entry = GetEntry(type);

            if (entry.Metadata != null)
                return entry.Metadata;

            List<IReadOnlyList<Property>> declaredProperties = new(hierarchy.Count);

            foreach (Type hostType in hierarchy)
                declaredProperties.Add(GetDeclaredProperties(hostType));

            entry.Metadata = HostTypeMetadata.Create(type, hierarchy, declaredProperties);

            return entry.Metadata;
        }
    }

    private static TypeEntry GetEntry(Type type)
    {
        if (entries.TryGetValue(type, out TypeEntry? entry))
            return entry;

        entry = new TypeEntry();
        entries[type] = entry;

        return entry;
    }

    private static void ThrowIfMetadataExistsForTypeOrSubtype(Type type)
    {
        foreach ((Type other, TypeEntry entry) in entries)
        {
            if (entry.Metadata != null && type.IsAssignableFrom(other))
                throw Exceptions.InvalidOperation($"The property metadata of {other.Name} was built when one of its instances first read a property, so the properties of {type.Name} can no longer be declared, overridden or given host callbacks. Do this in a static field initializer or a static constructor.");
        }
    }

    private static IReadOnlyList<Property> GetDeclaredProperties(Type type)
    {
        return entries.TryGetValue(type, out TypeEntry? entry) ? entry.Properties : [];
    }

    /// <summary>
    ///     The declared properties of one type, and its metadata once it is built.
    /// </summary>
    private sealed class TypeEntry
    {
        public List<Property> Properties { get; } = [];

        public HostTypeMetadata? Metadata { get; set; }
    }
}
