// <copyright file="ObservableAttribute.cs" company="VoxelGame">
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

namespace VoxelGame.Annotations.Attributes;

/// <summary>
///     Marks a partial class for observable property generation by <c>ObservableGenerator</c>. The generator
///     implements every partial instance property (excluding indexers) that has a getter and a
///     <see langword="set" /> or <see langword="init" /> accessor, and implements <c>IObservable</c> unless a base
///     class already does.
///     To react to changes of a generated property, implement the partial method
///     <c>On{Name}Changed(oldValue, newValue)</c>.
///     A class that implements <c>IObservable</c> manually must provide an accessible
///     <c>NotifyProperty(PropertyID)</c> method to serve as the base class of a marked class.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ObservableAttribute : Attribute;
