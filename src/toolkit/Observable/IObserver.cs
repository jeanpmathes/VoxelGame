// <copyright file="IObserver.cs" company="VoxelGame">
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

namespace VoxelGame.Toolkit.Observable;

/// <summary>
///     An object that is notified when an observable <see cref="PropertyID">property</see> that it is
///     <see cref="IObservable.Subscribe">subscribed</see> to changes. To cache the value of an observable expression,
///     implement <see cref="ICachingObserver" />.
/// </summary>
public interface IObserver
{
    /// <summary>
    ///     Notifies this observer immediately after an observed property changes, inside a
    ///     <see cref="ObservableTransaction">transaction</see>. More changes can follow in the same transaction. This
    ///     method must not throw, because the change is already applied and remaining observers would not be notified.
    /// </summary>
    /// <param name="source">The observable object whose property changed.</param>
    /// <param name="property">The property that changed.</param>
    void OnChanged(IObservable source, PropertyID property);
}
