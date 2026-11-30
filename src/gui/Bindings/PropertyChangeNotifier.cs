// <copyright file="PropertyChangeNotifier.cs" company="VoxelGame">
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
using VoxelGame.Toolkit.Collections;
using VoxelGame.Toolkit.Observable;

namespace VoxelGame.GUI.Bindings;

/// <summary>
///     Notifies everything affected by a change of a property on a <see cref="PropertyHost" />, in this order:
///     <list type="number">
///         <item>
///             The <see cref="PropertyInstanceData" /> of the property, which marks its observed value as outdated and
///             schedules its change callback.
///         </item>
///         <item>The host, which invalidates a visual.</item>
///         <item>The observers of the property.</item>
///         <item>The properties of the host that have a <see cref="Relation">relation dependency</see> on the property.</item>
///         <item>
///             The properties of other hosts that have a relation dependency on the property, such as those of the
///             children of the host.
///         </item>
///     </list>
///     Each notified property is notified the same way, and each property is notified at most once per change, even
///     when relation dependencies form a cycle.
/// </summary>
internal static class PropertyChangeNotifier
{
    [ThreadStatic] private static State? state;

    /// <summary>
    ///     Notifies everything affected by a change of a property. Must be called inside a transaction.
    /// </summary>
    /// <param name="host">The host of the property.</param>
    /// <param name="property">The changed property.</param>
    public static void NotifyChanged(PropertyHost host, PropertyID property)
    {
        State current = state ??= new State();

        current.Depth += 1;

        try
        {
            Notify(current.Notified, host, property);
        }
        finally
        {
            current.Depth -= 1;

            if (current.Depth == 0)
                current.Notified.Clear();
        }
    }

    private static void Notify(HashSet<(PropertyHost, PropertyID)> notified, PropertyHost host, PropertyID property)
    {
        if (!notified.Add((host, property)))
            return;

        NotifyInstanceData(host, property);
        NotifyHost(host, property);
        NotifyObservers(host, property);
        NotifyPropertiesOfHost(notified, host, property);
        NotifyPropertiesOfDependingHosts(notified, host, property);
    }

    private static void NotifyInstanceData(PropertyHost host, PropertyID property)
    {
        PropertyInstanceData? data = host.GetInstanceData(property);

        data?.MarkOutdated();
        data?.ScheduleChangeCallback();
    }

    private static void NotifyHost(PropertyHost host, PropertyID property)
    {
        host.OnPropertyChanged(property);
    }

    private static void NotifyObservers(PropertyHost host, PropertyID property)
    {
        host.NotifyObservers(property);
    }

    private static void NotifyPropertiesOfHost(HashSet<(PropertyHost, PropertyID)> notified, PropertyHost host, PropertyID property)
    {
        IReadOnlyList<PropertyID> readers = host.TypeMetadata.GetRelationReaders(property, Relation.Self);

        for (Int32 index = 0; index < readers.Count; index++)
            Notify(notified, host, readers[index]);
    }

    private static void NotifyPropertiesOfDependingHosts(HashSet<(PropertyHost, PropertyID)> notified, PropertyHost host, PropertyID property)
    {
        using PooledList<(PropertyHost Host, Relation Relation)> dependingHosts = PooledList<(PropertyHost, Relation)>.Rent();

        host.CollectDependingHosts(dependingHosts);

        foreach ((PropertyHost dependingHost, Relation relation) in dependingHosts)
        {
            IReadOnlyList<PropertyID> readers = dependingHost.TypeMetadata.GetRelationReaders(property, relation);

            for (Int32 index = 0; index < readers.Count; index++)
                Notify(notified, dependingHost, readers[index]);
        }
    }

    private sealed class State
    {
        public HashSet<(PropertyHost, PropertyID)> Notified { get; } = new(ReferenceComparer.Instance);

        public Int32 Depth { get; set; }
    }

    /// <summary>
    ///     Compares hosts by reference, so a host that overrides equality is still notified once per property.
    /// </summary>
    private sealed class ReferenceComparer : IEqualityComparer<(PropertyHost Host, PropertyID Property)>
    {
        public static ReferenceComparer Instance { get; } = new();

        public Boolean Equals((PropertyHost Host, PropertyID Property) first, (PropertyHost Host, PropertyID Property) second)
        {
            return ReferenceEquals(first.Host, second.Host) && first.Property == second.Property;
        }

        public Int32 GetHashCode((PropertyHost Host, PropertyID Property) entry)
        {
            return HashCode.Combine(RuntimeHelpers.GetHashCode(entry.Host), entry.Property);
        }
    }
}
