// <copyright file="HostedPropertyAccessors.cs" company="VoxelGame">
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
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;

namespace VoxelGame.SourceGenerators.Utilities;

/// <summary>
///     Determines the hosted property accessors that are generated for the property fields of a class. A property field is
///     a
///     static field that holds a hosted property, meaning its type is or derives from
///     <c>VoxelGame.GUI.Bindings.Property&lt;T&gt;</c>, and whose name ends with <c>Property</c>.
/// </summary>
public static class HostedPropertyAccessors
{
    /// <summary>
    ///     The suffix of the names of property fields.
    /// </summary>
    public const String FieldSuffix = "Property";

    private const String PropertyMetadataName = "VoxelGame.GUI.Bindings.Property`1";

    /// <summary>
    ///     Gets the hosted property base type from a compilation.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>
    ///     The unbound <c>VoxelGame.GUI.Bindings.Property&lt;T&gt;</c> symbol, or <see langword="null" /> if the
    ///     compilation does not contain it.
    /// </returns>
    public static INamedTypeSymbol? GetPropertyType(Compilation compilation)
    {
        return compilation.GetTypeByMetadataName(PropertyMetadataName);
    }

    /// <summary>
    ///     Gets the accessor of a field, if it is a property field.
    /// </summary>
    /// <param name="field">The field.</param>
    /// <param name="propertyType">
    ///     The unbound <c>VoxelGame.GUI.Bindings.Property&lt;T&gt;</c> symbol, or <see langword="null" /> if the
    ///     compilation does not contain it.
    /// </param>
    /// <param name="accessorName">
    ///     The name of the accessor, which is the name of the field without the suffix, starting with an uppercase
    ///     letter.
    /// </param>
    /// <param name="valueType">The type of the property value.</param>
    /// <returns><see langword="true" /> if the field is a property field.</returns>
    public static Boolean TryGet(IFieldSymbol field, INamedTypeSymbol? propertyType, out String accessorName, [NotNullWhen(true)] out ITypeSymbol? valueType)
    {
        accessorName = "";
        valueType = null;

        if (propertyType == null || !field.IsStatic || field.Name.Length <= FieldSuffix.Length || !field.Name.EndsWith(FieldSuffix, StringComparison.Ordinal))
            return false;

        if (GetValueType(field.Type, propertyType) is not {} type)
            return false;

        accessorName = NameTools.ConvertCamelCaseToPascalCase(field.Name[..^FieldSuffix.Length]);
        valueType = type;

        return true;
    }

    private static ITypeSymbol? GetValueType(ITypeSymbol fieldType, INamedTypeSymbol propertyType)
    {
        for (INamedTypeSymbol? current = fieldType as INamedTypeSymbol; current != null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, propertyType))
                return current.TypeArguments[0];
        }

        return null;
    }
}
