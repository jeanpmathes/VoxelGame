// <copyright file="PropertyMetadata.cs" company="VoxelGame">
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

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     The base class of <see cref="PropertyMetadata{T}" />, without the type of the value.
/// </summary>
internal abstract class PropertyMetadata(Property property)
{
    /// <summary>
    ///     The property.
    /// </summary>
    public Property Property { get; } = property;

    /// <summary>
    ///     Whether the host type has a change callback for the property.
    /// </summary>
    public abstract Boolean HasChangeCallback { get; }

    /// <summary>
    ///     Reads the current value of the property on a host, so that the change callback is called with that value as
    ///     the old value when the property next changes.
    /// </summary>
    /// <param name="host">The host, which must be active.</param>
    public abstract void ActivateChangeCallback(PropertyHost host);
}

/// <summary>
///     The metadata of a property for one host type. It holds the default value and the change callback of the
///     property. Both include the overrides and host callbacks of the host type and its base types.
/// </summary>
/// <typeparam name="T">The type of the property value.</typeparam>
internal sealed class PropertyMetadata<T>(Property<T> property, Func<PropertyHost, T> getDefaultValue, Action<PropertyHost, T, T>? changeCallback)
    : PropertyMetadata(property)
{
    /// <inheritdoc />
    public override Boolean HasChangeCallback => changeCallback != null;

    /// <summary>
    ///     Creates the metadata of a property for a host type. The overrides and host callbacks of the types in the
    ///     hierarchy are applied in order, so an override of a subtype receives the default value of its base type.
    /// </summary>
    /// <param name="property">The property.</param>
    /// <param name="defaultValue">The default value of the type that declares the property.</param>
    /// <param name="overrides">
    ///     The overrides of the default value, with the type each was added for. Each override creates the function
    ///     that computes the default value from the function of the base type.
    /// </param>
    /// <param name="hostCallbacks">The host callbacks, with the type each was added for.</param>
    /// <param name="hierarchy">The host type and its base types that are hosts, starting with the base-most type.</param>
    /// <returns>The metadata.</returns>
    public static PropertyMetadata<T> Create(
        Property<T> property,
        Func<PropertyHost, T> defaultValue,
        IReadOnlyList<(Type Type, Func<Func<PropertyHost, T>, Func<PropertyHost, T>> Apply)> overrides,
        IReadOnlyList<(Type Type, Action<PropertyHost, T, T> Callback)> hostCallbacks,
        IReadOnlyList<Type> hierarchy)
    {
        Func<PropertyHost, T> defaultValueOfType = defaultValue;
        Action<PropertyHost, T, T>? changeCallbackOfType = null;

        foreach (Type type in hierarchy)
        {
            foreach ((Type overrideType, Func<Func<PropertyHost, T>, Func<PropertyHost, T>> apply) in overrides)
            {
                if (overrideType == type)
                    defaultValueOfType = apply(defaultValueOfType);
            }

            foreach ((Type callbackType, Action<PropertyHost, T, T> callback) in hostCallbacks)
            {
                if (callbackType == type)
                    changeCallbackOfType += callback;
            }
        }

        return new PropertyMetadata<T>(property, defaultValueOfType, changeCallbackOfType);
    }

    /// <summary>
    ///     Gets the default value of the property on a host.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <returns>The default value.</returns>
    public T GetDefaultValue(PropertyHost host)
    {
        return getDefaultValue(host);
    }

    /// <inheritdoc />
    public override void ActivateChangeCallback(PropertyHost host)
    {
        if (changeCallback != null)
            host.GetOrCreateInstanceData(property).ActivateChangeCallback(changeCallback);
    }
}
