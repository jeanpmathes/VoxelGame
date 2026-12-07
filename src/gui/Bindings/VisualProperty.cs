// <copyright file="VisualProperty.cs" company="VoxelGame">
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
using VoxelGame.Annotations.Attributes;
using VoxelGame.GUI.Visuals;
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     Utility class for declaring properties of visuals.
/// </summary>
public static class VisualProperty
{
    /// <summary>
    ///     Declares a visual property with a constant default value.
    /// </summary>
    /// <typeparam name="TValue">The type of the property value.</typeparam>
    /// <typeparam name="TVisual">The visual type declaring the property.</typeparam>
    /// <param name="name">The property name.</param>
    /// <param name="defaultValue">The constant default value.</param>
    /// <param name="invalidation">The invalidation of the visual that a change of the property causes.</param>
    /// <param name="onChanged">Optional callback invoked with the old and new value when the property changes.</param>
    /// <param name="alwaysCache">Whether the property is always cached. See <see cref="Property{T}.IsAlwaysCached" />.</param>
    /// <returns>The declared property definition.</returns>
    [StaticInitializationOnly]
    public static VisualProperty<TValue, TVisual> Declare<TValue, TVisual>(
        String name,
        TValue defaultValue,
        Invalidation invalidation = Invalidation.None,
        [StaticDelegateOnly] Action<TVisual, TValue, TValue>? onChanged = null,
        Boolean? alwaysCache = null)
        where TVisual : Visual
    {
        return new VisualProperty<TValue, TVisual>(PropertyRegistry.Register<TVisual>(name), name, _ => defaultValue, invalidation, onChanged, alwaysCache);
    }

    /// <summary>
    ///     Declares a visual property with a computed default value.
    /// </summary>
    /// <typeparam name="TValue">The type of the property value.</typeparam>
    /// <typeparam name="TVisual">The visual type declaring the property.</typeparam>
    /// <param name="name">The property name.</param>
    /// <param name="computeDefault">Function computing the default value from the visual.</param>
    /// <param name="invalidation">The invalidation of the visual that a change of the property causes.</param>
    /// <param name="onChanged">Optional callback invoked with the old and new value when the property changes.</param>
    /// <param name="alwaysCache">Whether the property is always cached. See <see cref="Property{T}.IsAlwaysCached" />.</param>
    /// <returns>The declared property definition.</returns>
    [StaticInitializationOnly]
    public static VisualProperty<TValue, TVisual> Declare<TValue, TVisual>(
        String name,
        [StaticDelegateOnly] Func<TVisual, TValue> computeDefault,
        Invalidation invalidation = Invalidation.None,
        [StaticDelegateOnly] Action<TVisual, TValue, TValue>? onChanged = null,
        Boolean? alwaysCache = null)
        where TVisual : Visual
    {
        return new VisualProperty<TValue, TVisual>(PropertyRegistry.Register<TVisual>(name), name, computeDefault, invalidation, onChanged, alwaysCache);
    }
}

/// <summary>
///     A property of visuals, declared on the visual type <typeparamref name="TVisual" /> with the methods of
///     <see cref="VisualProperty" />.
///     A change of the property invalidates the visual as configured by <see cref="Invalidation" />.
/// </summary>
/// <typeparam name="TValue">The type of the property value.</typeparam>
/// <typeparam name="TVisual">The visual type declaring the property.</typeparam>
public sealed class VisualProperty<TValue, TVisual> : Property<TValue, TVisual>, IVisualProperty
    where TVisual : Visual
{
    internal VisualProperty(
        PropertyID id,
        String name,
        Func<TVisual, TValue> computeDefault,
        Invalidation invalidation,
        Action<TVisual, TValue, TValue>? onChanged,
        Boolean? alwaysCache)
        : base(id, name, computeDefault, coerce: null, onChanged, alwaysCache)
    {
        Invalidation = invalidation;
    }

    /// <summary>
    ///     The invalidation of the visual that a change of this property causes.
    /// </summary>
    public Invalidation Invalidation { get; }
}

/// <summary>
///     A property of visuals of any value type. See <see cref="VisualProperty{TValue, TVisual}" />.
/// </summary>
internal interface IVisualProperty
{
    /// <summary>
    ///     The invalidation of the visual that a change of this property causes.
    /// </summary>
    Invalidation Invalidation { get; }
}
