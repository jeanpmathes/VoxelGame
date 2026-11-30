// <copyright file="StaticDelegateOnlyAttribute.cs" company="VoxelGame">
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
///     Marks a delegate parameter whose arguments must be static, so that they capture no state. Callers must pass a
///     <see langword="static" /> lambda or anonymous method, a method group of a static method,
///     <see langword="null" />, or a parameter that is itself marked with this attribute. The
///     <c>StaticDelegateOnlyAnalyzer</c> reports any other argument as an error.
/// </summary>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class StaticDelegateOnlyAttribute : Attribute;
