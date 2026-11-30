// <copyright file="Styling.cs" company="VoxelGame">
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
using VoxelGame.Annotations.Attributes;
using VoxelGame.Core.Utilities.Resources;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls;

namespace VoxelGame.GUI.Styles;

/// <summary>
///     Creates styles.
/// </summary>
public static class Styling
{
    /// <summary>
    ///     Creates a style for a specific element type.
    /// </summary>
    /// <param name="name">The name used to form the resource identifier of the style.</param>
    /// <param name="build">Configures the setters and triggers of the style.</param>
    /// <typeparam name="T">The type of the styled controls.</typeparam>
    /// <returns>The created style.</returns>
    public static Style<T> Create<T>(String name, Action<IBuilder<T>> build) where T : IControl
    {
        Builder<T> builder = new(name);

        build(builder);

        return builder.Build();
    }

    /// <summary>
    ///     Fluent builder interface for configuring styles.
    /// </summary>
    /// <typeparam name="TControl">The control type this style targets.</typeparam>
    public interface IBuilder<out TControl> : ITriggerBuilder<TControl> where TControl : IControl
    {
        /// <summary>
        ///     Sets a property to a constant value.
        /// </summary>
        /// <param name="property">Selects the property on the styled control.</param>
        /// <param name="value">The constant value.</param>
        /// <typeparam name="TValue">The type of the property value.</typeparam>
        /// <returns>This builder for chaining.</returns>
        IBuilder<TControl> Set<TValue>([StaticDelegateOnly] Func<TControl, PropertyValue<TValue>> property, TValue value);

        /// <summary>
        ///     Sets a property to a binding.
        /// </summary>
        /// <param name="property">Selects the property on the styled control.</param>
        /// <param name="binding">The binding providing the value.</param>
        /// <typeparam name="TValue">The type of the property value.</typeparam>
        /// <returns>This builder for chaining.</returns>
        IBuilder<TControl> Set<TValue>([StaticDelegateOnly] Func<TControl, PropertyValue<TValue>> property, Binding<TValue> binding);

        /// <summary>
        ///     Sets a property to a value computed from the control.
        /// </summary>
        /// <param name="property">Selects the property on the styled control.</param>
        /// <param name="compute">Computes the value from the control.</param>
        /// <typeparam name="TValue">The type of the property value.</typeparam>
        /// <returns>This builder for chaining.</returns>
        IBuilder<TControl> Set<TValue>([StaticDelegateOnly] Func<TControl, PropertyValue<TValue>> property, [StaticDelegateOnly] Func<TControl, TValue> compute);
    }

    /// <summary>
    ///     Fluent builder interface for the triggers of a style, which follow all setters.
    /// </summary>
    /// <typeparam name="TControl">The control type this style targets.</typeparam>
    public interface ITriggerBuilder<out TControl> where TControl : IControl
    {
        /// <summary>
        ///     Adds a conditional trigger that sets a property to a constant value when a condition is met.
        /// </summary>
        /// <param name="condition">Determines whether the trigger is active.</param>
        /// <param name="property">Selects the property on the styled control.</param>
        /// <param name="value">The constant value.</param>
        /// <typeparam name="TValue">The type of the property value.</typeparam>
        /// <returns>This builder for chaining.</returns>
        ITriggerBuilder<TControl> Trigger<TValue>([StaticDelegateOnly] Func<TControl, Boolean> condition, [StaticDelegateOnly] Func<TControl, PropertyValue<TValue>> property, TValue value);

        /// <summary>
        ///     Adds a conditional trigger that sets a property to a binding when a condition is met.
        /// </summary>
        /// <param name="condition">Determines whether the trigger is active.</param>
        /// <param name="property">Selects the property on the styled control.</param>
        /// <param name="binding">The binding providing the value.</param>
        /// <typeparam name="TValue">The type of the property value.</typeparam>
        /// <returns>This builder for chaining.</returns>
        ITriggerBuilder<TControl> Trigger<TValue>([StaticDelegateOnly] Func<TControl, Boolean> condition, [StaticDelegateOnly] Func<TControl, PropertyValue<TValue>> property, Binding<TValue> binding);

        /// <summary>
        ///     Adds a conditional trigger that sets a property to a value computed from the control when a condition is met.
        /// </summary>
        /// <param name="condition">Determines whether the trigger is active.</param>
        /// <param name="property">Selects the property on the styled control.</param>
        /// <param name="compute">Computes the value from the control.</param>
        /// <typeparam name="TValue">The type of the property value.</typeparam>
        /// <returns>This builder for chaining.</returns>
        ITriggerBuilder<TControl> Trigger<TValue>([StaticDelegateOnly] Func<TControl, Boolean> condition, [StaticDelegateOnly] Func<TControl, PropertyValue<TValue>> property, [StaticDelegateOnly] Func<TControl, TValue> compute);
    }

    private sealed class Builder<TControl>(String name) : IBuilder<TControl> where TControl : IControl
    {
        private readonly String name = name;
        private readonly List<StyleContribution<TControl>> setters = [];
        private readonly List<StyleContribution<TControl>> triggers = [];

        public IBuilder<TControl> Set<TValue>([StaticDelegateOnly] Func<TControl, PropertyValue<TValue>> property, TValue value)
        {
            setters.Add(new StyleContribution<TControl, TValue>(property, condition: null, _ => value));

            return this;
        }

        public IBuilder<TControl> Set<TValue>([StaticDelegateOnly] Func<TControl, PropertyValue<TValue>> property, Binding<TValue> binding)
        {
            setters.Add(new StyleContribution<TControl, TValue>(property, condition: null, _ => binding.GetValue()));

            return this;
        }

        public IBuilder<TControl> Set<TValue>([StaticDelegateOnly] Func<TControl, PropertyValue<TValue>> property, [StaticDelegateOnly] Func<TControl, TValue> compute)
        {
            setters.Add(new StyleContribution<TControl, TValue>(property, condition: null, compute));

            return this;
        }

        public ITriggerBuilder<TControl> Trigger<TValue>([StaticDelegateOnly] Func<TControl, Boolean> condition, [StaticDelegateOnly] Func<TControl, PropertyValue<TValue>> property, TValue value)
        {
            triggers.Add(new StyleContribution<TControl, TValue>(property, condition, _ => value));

            return this;
        }

        public ITriggerBuilder<TControl> Trigger<TValue>([StaticDelegateOnly] Func<TControl, Boolean> condition, [StaticDelegateOnly] Func<TControl, PropertyValue<TValue>> property, Binding<TValue> binding)
        {
            triggers.Add(new StyleContribution<TControl, TValue>(property, condition, _ => binding.GetValue()));

            return this;
        }

        public ITriggerBuilder<TControl> Trigger<TValue>([StaticDelegateOnly] Func<TControl, Boolean> condition, [StaticDelegateOnly] Func<TControl, PropertyValue<TValue>> property, [StaticDelegateOnly] Func<TControl, TValue> compute)
        {
            triggers.Add(new StyleContribution<TControl, TValue>(property, condition, compute));

            return this;
        }

        public Style<TControl> Build()
        {
            return new Style<TControl>(setters, triggers, RID.Named<Style<TControl>>(name));
        }
    }
}
