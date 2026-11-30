// <copyright file="AnalyzerTools.cs" company="VoxelGame">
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
using System.Linq;
using Microsoft.CodeAnalysis;

namespace VoxelGame.Analyzers.Utilities;

/// <summary>
///     Tools for writing analyzers.
/// </summary>
public static class AnalyzerTools
{
    /// <summary>
    ///     Gets the symbol of an attribute class in a compilation.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <typeparam name="TAttribute">The attribute class.</typeparam>
    /// <returns>The symbol, or <see langword="null" /> if the compilation does not reference the attribute class.</returns>
    public static INamedTypeSymbol? GetAttributeSymbol<TAttribute>(Compilation compilation) where TAttribute : Attribute
    {
        return compilation.GetTypeByMetadataName(typeof(TAttribute).FullName ?? typeof(TAttribute).Name);
    }

    /// <summary>
    ///     Gets the data of an attribute applied to a symbol.
    /// </summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="attribute">The symbol of the attribute class.</param>
    /// <returns>The data of the first application of the attribute, or <see langword="null" /> if the symbol does not have it.</returns>
    public static AttributeData? GetAttribute(ISymbol symbol, INamedTypeSymbol attribute)
    {
        return symbol.GetAttributes().FirstOrDefault(data => SymbolEqualityComparer.Default.Equals(data.AttributeClass, attribute));
    }

    /// <summary>
    ///     Checks whether an attribute is applied to a symbol.
    /// </summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="attribute">The symbol of the attribute class.</param>
    /// <returns><see langword="true" /> if the symbol has the attribute.</returns>
    public static Boolean HasAttribute(ISymbol symbol, INamedTypeSymbol attribute)
    {
        return GetAttribute(symbol, attribute) != null;
    }
}
