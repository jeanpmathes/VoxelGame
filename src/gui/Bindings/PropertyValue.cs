// <copyright file="PropertyValue.cs" company="VoxelGame">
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
///     Represents a property value, which can be a constant value, a binding, or a reference to a property on a host
///     object.
///     Supports implicit conversion from constant values and bindings, allowing declarative property assignment syntax.
/// </summary>
/// <typeparam name="T">The type of the property value.</typeparam>
public readonly struct PropertyValue<T> : IEquatable<PropertyValue<T>>
{
    private readonly Kind kind;
    private readonly Object? target;
    private readonly PropertyHost? host;
    private readonly T? constant;

    private enum Kind
    {
        Constant,
        Binding,
        BoundToHost
    }

    /// <summary>
    ///     Creates a property value holding a constant value.
    /// </summary>
    /// <param name="value">The constant value.</param>
    public PropertyValue(T value)
    {
        constant = value;

        kind = Kind.Constant;
        target = null;
        host = null;
    }

    /// <summary>
    ///     Creates a property value holding a binding.
    /// </summary>
    /// <param name="binding">The binding.</param>
    public PropertyValue(Binding<T> binding)
    {
        target = binding;

        kind = Kind.Binding;
        host = null;
        constant = default;
    }

    /// <summary>
    ///     Creates a property value referencing an existing property on a host object.
    /// </summary>
    /// <param name="property">The property metadata.</param>
    /// <param name="host">The host backing object.</param>
    public PropertyValue(Property<T> property, PropertyHost host)
    {
        target = property;
        this.host = host;

        kind = Kind.BoundToHost;
        constant = default;
    }

    /// <summary>
    ///     The current effective value.
    /// </summary>
    public T Value => kind switch
    {
        Kind.BoundToHost => Property!.GetValue(host!),
        Kind.Constant => constant!,
        Kind.Binding => Binding != null ? Binding.GetValue() : default!,
        _ => default!
    };

    /// <summary>
    ///     Whether this value represents a binding.
    /// </summary>
    public Boolean IsBinding => kind == Kind.Binding;

    /// <summary>
    ///     Whether this value represents a constant value.
    /// </summary>
    public Boolean IsConstant => kind == Kind.Constant;

    /// <summary>
    ///     Whether this value represents an accessor bound to a host object.
    /// </summary>
    public Boolean IsBoundToHost => kind == Kind.BoundToHost;

    /// <summary>
    ///     The binding, if this instance represents one.
    /// </summary>
    public Binding<T>? Binding => kind == Kind.Binding ? (Binding<T>?) target : null;

    /// <summary>
    ///     The property descriptor, if this instance represents a property reference bound to a host.
    /// </summary>
    public Property<T>? Property => kind == Kind.BoundToHost ? (Property<T>?) target : null;

    /// <summary>
    ///     The host of the property, if this instance represents a property reference bound to a host.
    /// </summary>
    internal PropertyHost? Host => kind == Kind.BoundToHost ? host : null;

    /// <summary>
    ///     The constant value, if this instance represents one.
    /// </summary>
    public T? Constant => kind == Kind.Constant ? constant : default;

    /// <summary>
    ///     Implicit conversion from a constant value to a <see cref="PropertyValue{T}" />.
    /// </summary>
    public static implicit operator PropertyValue<T>(T value)
    {
        return new PropertyValue<T>(value);
    }

    /// <summary>
    ///     Implicit conversion from a binding to a <see cref="PropertyValue{T}" />.
    /// </summary>
    public static implicit operator PropertyValue<T>(Binding<T> binding)
    {
        return new PropertyValue<T>(binding);
    }

    #region EQUATABLE

    /// <inheritdoc />
    public Boolean Equals(PropertyValue<T> other)
    {
        if (kind != other.kind)
            return false;

        return kind switch
        {
            Kind.Constant => EqualityComparer<T?>.Default.Equals(constant, other.constant),
            Kind.Binding => ReferenceEquals(target, other.target),
            Kind.BoundToHost => ReferenceEquals(target, other.target) && ReferenceEquals(host, other.host),
            _ => true
        };
    }

    /// <inheritdoc />
    public override Boolean Equals(Object? obj)
    {
        return obj is PropertyValue<T> other && Equals(other);
    }

    /// <inheritdoc />
    public override Int32 GetHashCode()
    {
        return kind switch
        {
            Kind.Constant => HashCode.Combine(kind, constant),
            Kind.Binding => HashCode.Combine(kind, target),
            Kind.BoundToHost => HashCode.Combine(kind, target, host),
            _ => 0
        };
    }

    /// <summary>
    ///     Compares two <see cref="PropertyValue{T}" /> instances for equality.
    /// </summary>
    /// <param name="left">The left instance.</param>
    /// <param name="right">The right instance.</param>
    /// <returns><see langword="true" /> if both instances are equal; otherwise, <see langword="false" />.</returns>
    public static Boolean operator ==(PropertyValue<T> left, PropertyValue<T> right)
    {
        return left.Equals(right);
    }

    /// <summary>
    ///     Compares two <see cref="PropertyValue{T}" /> instances for inequality.
    /// </summary>
    /// <param name="left">The left instance.</param>
    /// <param name="right">The right instance.</param>
    /// <returns><see langword="true" /> if instances are not equal; otherwise, <see langword="false" />.</returns>
    public static Boolean operator !=(PropertyValue<T> left, PropertyValue<T> right)
    {
        return !left.Equals(right);
    }

    #endregion EQUATABLE
}

/// <summary>
///     Helper methods for creating <see cref="PropertyValue{T}" /> instances with type inference.
/// </summary>
public static class PropertyValue
{
    /// <summary>
    ///     Creates a property value with a constant value.
    /// </summary>
    /// <param name="value">The constant value.</param>
    /// <typeparam name="T">The type of the property value.</typeparam>
    /// <returns>The created property value.</returns>
    public static PropertyValue<T> From<T>(T value)
    {
        return new PropertyValue<T>(value);
    }

    /// <summary>
    ///     Creates a property value with a binding.
    /// </summary>
    /// <param name="binding">The binding.</param>
    /// <typeparam name="T">The type of the property value.</typeparam>
    /// <returns>The created property value.</returns>
    public static PropertyValue<T> FromBinding<T>(Binding<T> binding)
    {
        return new PropertyValue<T>(binding);
    }
}
