// <copyright file="GeneratePropertyInterfaceAttribute.cs" company="VoxelGame">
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
using JetBrains.Annotations;

namespace VoxelGame.Annotations.Attributes;

/// <summary>
///     Marks a partial interface for member generation by <c>PropertyInterfaceGenerator</c>, allowing a class to be
///     used through the interface. The generator adds the following members declared on the class or its base classes:
///     <list type="bullet">
///         <item>
///             hosted property accessors, if the declaring class is marked with
///             <see cref="GenerateHostedPropertyAccessorsAttribute" />;
///         </item>
///         <item>public instance properties with a public getter, excluding indexers and ref-returning properties.</item>
///     </list>
///     Each generated member gets the public accessors of the class member. Members whose type uses a type parameter of
///     their declaring class are omitted, as are members already present on the interface or its base interfaces. The
///     class must implement the interface itself.
/// </summary>
/// <param name="type">
///     The class to take members from. For a generic class, pass the unbound type, such as
///     <c>typeof(Button&lt;&gt;)</c>.
/// </param>
[MeansImplicitUse(ImplicitUseTargetFlags.WithMembers)]
[AttributeUsage(AttributeTargets.Interface)]
public sealed class GeneratePropertyInterfaceAttribute(Type type) : Attribute
{
    /// <summary>
    ///     Gets the class to take members from.
    /// </summary>
    public Type Type { get; } = type;
}
