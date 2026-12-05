// <copyright file="StyleContribution.cs" company="VoxelGame">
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
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls;
using VoxelGame.Toolkit.Observable;
using VoxelGame.Toolkit.Utilities;

namespace VoxelGame.GUI.Styles;

/// <summary>
///     A setter or trigger of a style.
/// </summary>
/// <typeparam name="TControl">The type of the styled controls.</typeparam>
internal abstract class StyleContribution<TControl> where TControl : IControl
{
    /// <summary>
    ///     Gets the property this contribution provides a value for.
    /// </summary>
    /// <param name="control">The styled control.</param>
    /// <returns>The identifier of the property.</returns>
    internal abstract PropertyID GetPropertyID(TControl control);
}

/// <summary>
///     A setter or trigger of a style that provides a value of type <typeparamref name="TValue" />.
/// </summary>
/// <param name="selector">Selects the property on the styled control.</param>
/// <param name="condition">The condition under which the value is provided, or <see langword="null" /> for a setter.</param>
/// <param name="value">Computes the provided value.</param>
/// <typeparam name="TControl">The type of the styled controls.</typeparam>
/// <typeparam name="TValue">The type of the property value.</typeparam>
internal sealed class StyleContribution<TControl, TValue>(
    Func<TControl, PropertyValue<TValue>> selector,
    Func<TControl, Boolean>? condition,
    Func<TControl, TValue> value)
    : StyleContribution<TControl> where TControl : IControl
{
    /// <inheritdoc />
    internal override PropertyID GetPropertyID(TControl control)
    {
        PropertyValue<TValue> selected;

        using (Evaluation.Scope evaluation = Evaluation.Begin())
        {
            selected = selector(control);

            if (!evaluation.Dependencies.IsEmpty)
                throw Exceptions.InvalidOperation("A style selector must not read observable values, because the selected property is reused for all controls of a type.");
        }

        Property<TValue> property = selected.Property
                                    ?? throw Exceptions.InvalidOperation("A style selector must return the value of a declared property.");

        return ReferenceEquals(selected.Host, control)
            ? property.ID
            : throw Exceptions.InvalidOperation("A style selector must select a property of the styled control.");
    }

    /// <summary>
    ///     Gets the provided value, if the condition holds.
    /// </summary>
    /// <param name="control">The styled control.</param>
    /// <param name="result">The provided value.</param>
    /// <returns><see langword="true" /> if a value is provided.</returns>
    internal Boolean TryGetValue(TControl control, [MaybeNullWhen(false)] out TValue result)
    {
        if (condition != null && !condition(control))
        {
            result = default;

            return false;
        }

        result = value(control);

        return true;
    }
}
