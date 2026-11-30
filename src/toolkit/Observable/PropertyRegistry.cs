// <copyright file="PropertyRegistry.cs" company="VoxelGame">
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
using System.Threading;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.Toolkit.Observable;

/// <summary>
///     Assigns a unique <see cref="PropertyID" /> to each observable property across all types. Register each property
///     once, typically in a static field of the type that owns it. This class is thread-safe.
/// </summary>
public static class PropertyRegistry
{
    private const String IndexerName = "Item[]";

    private static readonly Lock registryLock = new();

    private static readonly List<Owner> owners = [];
    private static readonly Dictionary<Type, Owner> ownersByType = [];

    /// <summary>
    ///     Registers the elements of a collection type as one property named <c>Item[]</c>, matching the convention of
    ///     <see cref="System.ComponentModel.INotifyPropertyChanged" />.
    /// </summary>
    /// <typeparam name="TOwner">The type owning the elements.</typeparam>
    /// <returns>The identifier of the property.</returns>
    public static PropertyID RegisterIndexer<TOwner>() where TOwner : class, IObservable
    {
        return Register<TOwner>(IndexerName);
    }

    /// <summary>
    ///     Registers an observable property of the owner type.
    /// </summary>
    /// <param name="name">The name of the property, used in messages and the debugger.</param>
    /// <typeparam name="TOwner">The type owning the property.</typeparam>
    /// <returns>The identifier of the property.</returns>
    public static PropertyID Register<TOwner>(String name) where TOwner : class, IObservable
    {
        return Register(typeof(TOwner), name);
    }

    /// <summary>
    ///     Registers an observable property of the owner type.
    /// </summary>
    /// <param name="owner">The type owning the property.</param>
    /// <param name="name">The name of the property, used in messages and the debugger.</param>
    /// <returns>The identifier of the property.</returns>
    private static PropertyID Register(Type owner, String name)
    {
        lock (registryLock)
        {
            if (!ownersByType.TryGetValue(owner, out Owner? entry))
            {
                entry = new Owner((UInt32) (owners.Count + 1), owner);

                ownersByType[owner] = entry;
                owners.Add(entry);
            }

            entry.Names.Add(name);

            return new PropertyID(entry.Number, (UInt32) (entry.Names.Count - 1));
        }
    }

    /// <summary>
    ///     Gets a readable name for a property made of its owner type and property name, such as
    ///     <c>Control.IsVisible</c>.
    /// </summary>
    /// <param name="propertyID">The identifier of the property.</param>
    /// <returns>
    ///     The readable name, or the raw owner and index numbers such as <c>#3.1</c> if the property is not registered.
    /// </returns>
    internal static String ToString(PropertyID propertyID)
    {
        lock (registryLock)
        {
            Owner? owner = propertyID.Owner > 0 && propertyID.Owner <= owners.Count ? owners[(Int32) (propertyID.Owner - 1)] : null;

            if (owner != null && propertyID.Index < owner.Names.Count)
                return $"{Reflections.GetName(owner.Type)}.{owner.Names[(Int32) propertyID.Index]}";
        }

        return $"#{propertyID.Owner}.{propertyID.Index}";
    }

    private sealed class Owner(UInt32 number, Type type)
    {
        public UInt32 Number { get; } = number;

        public Type Type { get; } = type;

        public List<String> Names { get; } = [];
    }
}
