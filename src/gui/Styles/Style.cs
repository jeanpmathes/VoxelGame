// <copyright file="Style.cs" company="VoxelGame">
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
using VoxelGame.Core.Utilities.Resources;
using VoxelGame.GUI.Bindings;
using VoxelGame.GUI.Controls;
using VoxelGame.Toolkit.Collections;
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.GUI.Styles;

/// <summary>
///     Base class of all styles.
/// </summary>
/// <param name="identifier">The resource identifier of the style.</param>
public abstract class Style(RID identifier) : IResource
{
    /// <summary>
    ///     The element type targeted by this style.
    /// </summary>
    public abstract Type StyledType { get; }

    /// <inheritdoc />
    public RID Identifier { get; } = identifier;

    /// <inheritdoc />
    public ResourceType Type => ResourceTypes.Style;

    #region DISPOSABLE

    /// <summary>
    ///     Override to define disposal.
    /// </summary>
    protected virtual void Dispose(Boolean disposing) {}

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    ///     Finalizer.
    /// </summary>
    ~Style()
    {
        Dispose(false);
    }

    #endregion DISPOSABLE
}

/// <summary>
///     A style for controls of type <typeparamref name="T" />, created with <see cref="Styling.Create{T}" />.
///     Within this style, triggers take precedence over setters, and later setters or triggers over earlier ones. A
///     setter of a style with higher precedence wins over a trigger of this style.
/// </summary>
/// <typeparam name="T">The type of the styled controls.</typeparam>
public sealed class Style<T> : Style, IStyle<T> where T : IControl
{
    /// <summary>
    ///     The setters, then the triggers, each in the order they were added.
    /// </summary>
    private readonly StyleContribution<T>[] contributions;

    /// <summary>
    ///     One <see cref="ContributionsByProperty" /> for each runtime type of the styled controls. The types need their
    ///     own because a property of a generic control has a different identifier for each closed type.
    /// </summary>
    private readonly Dictionary<Type, ContributionsByProperty> contributionsByType = [];

    internal Style(List<StyleContribution<T>> setters, List<StyleContribution<T>> triggers, RID identifier) : base(identifier)
    {
        contributions = [.. setters, .. triggers];
    }

    /// <inheritdoc />
    public override Type StyledType => typeof(T);

    /// <inheritdoc />
    public void CollectStyledProperties(T element, PooledList<PropertyID> properties)
    {
        properties.AddRange(GetContributionsByProperty(element).Properties.AsSpan());
    }

    /// <inheritdoc />
    public Boolean TryGetValue<TValue>(T element, Property<TValue> property, [MaybeNullWhen(false)] out TValue value)
    {
        ContributionsByProperty contributionsByProperty = GetContributionsByProperty(element);
        Int32 index = contributionsByProperty.Properties.AsSpan().BinarySearch(property.ID);

        if (index >= 0)
            return TryGetValueOfLastActiveContribution(contributionsByProperty.Contributions[index], element, out value);

        value = default;

        return false;
    }

    /// <summary>
    ///     Gets the value of the last contribution whose condition holds. The conditions of the contributions before it
    ///     are not evaluated, so they do not become dependencies of the property.
    /// </summary>
    private static Boolean TryGetValueOfLastActiveContribution<TValue>(StyleContribution<T>[] candidates, T element, [MaybeNullWhen(false)] out TValue value)
    {
        for (Int32 index = candidates.Length - 1; index >= 0; index--)
        {
            if (candidates[index] is StyleContribution<T, TValue> typed && typed.TryGetValue(element, out value))
                return true;
        }

        value = default;

        return false;
    }

    private ContributionsByProperty GetContributionsByProperty(T element)
    {
        Type type = element.GetType();

        if (contributionsByType.TryGetValue(type, out ContributionsByProperty? existing))
            return existing;

        ContributionsByProperty created = BuildContributionsByProperty(element);
        contributionsByType[type] = created;

        return created;
    }

    private ContributionsByProperty BuildContributionsByProperty(T element)
    {
        SortedDictionary<PropertyID, List<StyleContribution<T>>> grouped = [];

        foreach (StyleContribution<T> contribution in contributions)
        {
            PropertyID property = contribution.GetPropertyID(element);

            if (!grouped.TryGetValue(property, out List<StyleContribution<T>>? list))
            {
                list = [];
                grouped[property] = list;
            }

            list.Add(contribution);
        }

        PropertyID[] properties = new PropertyID[grouped.Count];
        StyleContribution<T>[][] contributionsOfProperties = new StyleContribution<T>[grouped.Count][];
        Int32 index = 0;

        foreach ((PropertyID property, List<StyleContribution<T>> list) in grouped)
        {
            properties[index] = property;
            contributionsOfProperties[index] = [.. list];
            index += 1;
        }

        return new ContributionsByProperty(properties, contributionsOfProperties);
    }

    /// <summary>
    ///     The contributions of a style for one runtime type of the styled controls, grouped by property.
    /// </summary>
    /// <param name="Properties">The properties the style contributes to, sorted by identifier.</param>
    /// <param name="Contributions">For each property, its contributions in the order they were added.</param>
    private sealed record ContributionsByProperty(PropertyID[] Properties, StyleContribution<T>[][] Contributions);
}
