// <copyright file="StaticInitializationOnlyAttribute.cs" company="VoxelGame">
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
///     Marks a method that must only be called during the static initialization of a type, because what it registers
///     must exist before the first instance of the type is used. Callers must call it in a static constructor, in the
///     initializer of a static field or static property, or in a method that is itself marked with this attribute. A
///     call in a lambda or local function does not count, because it can run later. The
///     <c>StaticInitializationOnlyAnalyzer</c> reports any other call as an error.
/// </summary>
[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class StaticInitializationOnlyAttribute : Attribute;
