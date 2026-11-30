// <copyright file="SymbolTools.cs" company="VoxelGame">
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
using Microsoft.CodeAnalysis;

namespace VoxelGame.SourceGenerators.Utilities;

/// <summary>
///     Tools to inspect symbols.
/// </summary>
public static class SymbolTools
{
    /// <summary>
    ///     Gets an attribute of a symbol.
    /// </summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="attributeClass">
    ///     The class of the attribute, or <see langword="null" /> if the compilation does not have it.
    /// </param>
    /// <returns>The first attribute of the class, or <see langword="null" /> if the symbol has none.</returns>
    public static AttributeData? GetAttribute(ISymbol symbol, INamedTypeSymbol? attributeClass)
    {
        if (attributeClass == null)
            return null;

        foreach (AttributeData attribute in symbol.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeClass))
                return attribute;
        }

        return null;
    }

    /// <summary>
    ///     Checks whether a symbol has an attribute.
    /// </summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="attributeClass">
    ///     The class of the attribute, or <see langword="null" /> if the compilation does not have it.
    /// </param>
    /// <returns><see langword="true" /> if the symbol has the attribute.</returns>
    public static Boolean HasAttribute(ISymbol symbol, INamedTypeSymbol? attributeClass)
    {
        return GetAttribute(symbol, attributeClass) != null;
    }

    /// <summary>
    ///     Checks whether a type uses a type parameter, for example <c>T</c> or <c>List&lt;T&gt;</c>.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true" /> if the type uses a type parameter.</returns>
    public static Boolean UsesTypeParameter(ITypeSymbol type)
    {
        switch (type)
        {
            case ITypeParameterSymbol:
                return true;

            case IArrayTypeSymbol array:
                return UsesTypeParameter(array.ElementType);

            case IPointerTypeSymbol pointer:
                return UsesTypeParameter(pointer.PointedAtType);

            case IFunctionPointerTypeSymbol functionPointer:
                if (UsesTypeParameter(functionPointer.Signature.ReturnType))
                    return true;

                foreach (IParameterSymbol parameter in functionPointer.Signature.Parameters)
                {
                    if (UsesTypeParameter(parameter.Type))
                        return true;
                }

                return false;

            case INamedTypeSymbol named:
                foreach (ITypeSymbol argument in named.TypeArguments)
                {
                    if (UsesTypeParameter(argument))
                        return true;
                }

                return named.ContainingType != null && UsesTypeParameter(named.ContainingType);

            default:
                return false;
        }
    }
}
