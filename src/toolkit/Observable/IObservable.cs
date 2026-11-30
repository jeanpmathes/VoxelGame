// <copyright file="IObservable.cs" company="VoxelGame">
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

using VoxelGame.Annotations.Attributes;

namespace VoxelGame.Toolkit.Observable;

/// <summary>
///     An object whose properties can be observed. Observers subscribe to a property and are notified when it changes.
///     The observable system consists of four parts:
///     <list type="bullet">
///         <item>
///             <description>
///                 Observable objects, which implement this interface. Each observable property has a
///                 <see cref="PropertyID" /> from <see cref="PropertyRegistry" />. Reading an observable property
///                 reports the read to <see cref="Tracker" />, and changing it notifies its observers.
///                 Implementations can delegate subscription management to <see cref="ObservableState" />.
///             </description>
///         </item>
///         <item>
///             <description>
///                 Observable expressions, which compute a value from observable objects, such as the expression of a
///                 binding. The <see cref="Dependency">dependencies</see> of an expression are the properties it reads
///                 during evaluation, recorded by <see cref="Tracker" />. Evaluating an expression must not modify
///                 observable objects.
///             </description>
///         </item>
///         <item>
///             <description>
///                 <see cref="IObserver">Observers</see>, which subscribe to the dependencies of an expression and are
///                 notified when one of them changes.
///             </description>
///         </item>
///         <item>
///             <description>
///                 <see cref="ObservableTransaction">Transactions</see>, which defer observer updates until the
///                 outermost transaction ends.
///             </description>
///         </item>
///     </list>
///     Applying <see cref="ObservableAttribute" /> generates the implementation of this interface. A hand-written
///     implementation used as the base class of a class with that attribute must provide an accessible
///     <c>NotifyProperty(PropertyID)</c> method for the generated property setters to call.
/// </summary>
public interface IObservable
{
    /// <summary>
    ///     Subscribes an observer to changes of a property. An observer subscribed twice is notified twice per change. An
    ///     observer subscribed during a notification of the property is not notified of that change.
    /// </summary>
    /// <param name="property">The property to observe.</param>
    /// <param name="observer">The observer to notify when the property changes.</param>
    void Subscribe(PropertyID property, IObserver observer);

    /// <summary>
    ///     Removes one subscription of an observer to a property. This method does nothing if the observer is not
    ///     subscribed. An observer unsubscribed during a notification of the property can still be notified of that change.
    /// </summary>
    /// <param name="property">The observed property.</param>
    /// <param name="observer">The observer to remove.</param>
    void Unsubscribe(PropertyID property, IObserver observer);
}
