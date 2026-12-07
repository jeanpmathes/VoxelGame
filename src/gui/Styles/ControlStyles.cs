// <copyright file="ControlStyles.cs" company="VoxelGame">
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
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls;
using VoxelGame.Toolkit.Collections;
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.GUI.Styles;

/// <summary>
///     The styles of a control: the styles of its context and its local style.
///     The local style takes precedence over the context styles, and later context styles over earlier ones.
/// </summary>
/// <typeparam name="TControl">The type of the styled control.</typeparam>
internal struct ControlStyles<TControl> where TControl : Control
{
    private IReadOnlyList<IStyle<TControl>>? contextStyles;
    private IStyle<TControl>? localStyle;

    /// <summary>
    ///     Replaces the styles, unless they are the same as the current ones, and notifies the change of each property
    ///     that the replaced or the new styles provide values for.
    /// </summary>
    /// <param name="control">The styled control.</param>
    /// <param name="newContextStyles">The styles of the context of the control.</param>
    /// <param name="newLocalStyle">The local style of the control.</param>
    public void Update(TControl control, IReadOnlyList<IStyle<TControl>> newContextStyles, IStyle<TControl>? newLocalStyle)
    {
        if (contextStyles != null && ReferenceEquals(newLocalStyle, localStyle) && AreSame(newContextStyles, contextStyles))
            return;

        using PooledList<PropertyID> properties = PooledList<PropertyID>.Rent();

        CollectStyledProperties(control, contextStyles, localStyle, properties);
        CollectStyledProperties(control, newContextStyles, newLocalStyle, properties);

        contextStyles = newContextStyles;
        localStyle = newLocalStyle;

        NotifyPropertiesChanged(control, properties.AsSpan());
    }

    /// <summary>
    ///     Gets the value the styles provide for a property of the control, if they provide one.
    /// </summary>
    /// <param name="control">The styled control.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The provided value.</param>
    /// <typeparam name="TValue">The type of the property value.</typeparam>
    /// <returns><see langword="true" /> if a style provides a value for the property.</returns>
    public readonly Boolean TryGetValue<TValue>(TControl control, Property<TValue> property, [MaybeNullWhen(false)] out TValue value)
    {
        if (localStyle != null && localStyle.TryGetValue(control, property, out value))
            return true;

        if (contextStyles != null)
        {
            for (Int32 index = contextStyles.Count - 1; index >= 0; index--)
            {
                if (contextStyles[index].TryGetValue(control, property, out value))
                    return true;
            }
        }

        value = default;

        return false;
    }

    private static void CollectStyledProperties(TControl control, IReadOnlyList<IStyle<TControl>>? styles, IStyle<TControl>? style, PooledList<PropertyID> properties)
    {
        if (styles != null)
        {
            for (Int32 index = 0; index < styles.Count; index += 1)
                styles[index].CollectStyledProperties(control, properties);
        }

        style?.CollectStyledProperties(control, properties);
    }

    private static void NotifyPropertiesChanged(TControl control, Span<PropertyID> properties)
    {
        properties.Sort();

        using ObservableTransaction.Scope transaction = ObservableTransaction.Begin();

        for (Int32 index = 0; index < properties.Length; index += 1)
        {
            if (index > 0 && properties[index] == properties[index - 1])
                continue;

            control.NotifyProperty(properties[index]);
        }
    }

    private static Boolean AreSame(IReadOnlyList<IStyle<TControl>> first, IReadOnlyList<IStyle<TControl>> second)
    {
        if (first.Count != second.Count)
            return false;

        for (Int32 index = 0; index < first.Count; index++)
        {
            if (!ReferenceEquals(first[index], second[index]))
                return false;
        }

        return true;
    }
}
