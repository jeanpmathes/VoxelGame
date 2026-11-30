// <copyright file="ICachingObserver.cs" company="VoxelGame">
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
///     An observer that caches the value of an observable expression. When notified of a change, it marks the cached
///     value as outdated and schedules an update with <see cref="ObservableTransaction.ScheduleUpdate" /> if it is not
///     already scheduled. Scheduled updates run after all changes of the outermost
///     <see cref="ObservableTransaction">transaction</see>.
/// </summary>
public interface ICachingObserver : IObserver
{
    /// <summary>
    ///     Recomputes the cached value. This method is called once for each time the observer was scheduled.
    ///     If the update changes observable objects, any updates scheduled for those changes also run before the
    ///     transaction ends.
    /// </summary>
    void Update();
}
