// <copyright file="LateInitializationUsageAnalyzer.cs" company="VoxelGame">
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
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using VoxelGame.Analyzers.Utilities;
using VoxelGame.Annotations.Attributes;

namespace VoxelGame.Analyzers.Analyzers;

/// <summary>
///     Warns if the <see cref="LateInitializationAttribute" /> is used incorrectly.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LateInitializationUsageAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    ///     The ID of diagnostics produced by this analyzer.
    /// </summary>
    public const String DiagnosticID = "MVGA0003";

    private const String Category = "Usage";

    /// <summary>
    ///     The rule for a property with a nullable type.
    /// </summary>
    public static readonly DiagnosticDescriptor NullableTypeRule = new(
        DiagnosticID,
        "Property with LateInitialization must not be nullable",
        "Property '{0}' is marked with LateInitialization but has a nullable type",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        "Properties marked with LateInitialization must have a non-nullable type.");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [NullableTypeRule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(static start =>
        {
            INamedTypeSymbol? attribute = AnalyzerTools.GetAttributeSymbol<LateInitializationAttribute>(start.Compilation);

            if (attribute == null)
                return;

            start.RegisterSymbolAction(symbolContext => AnalyzeProperty(symbolContext, attribute), SymbolKind.Property);
        });
    }

    private static void AnalyzeProperty(SymbolAnalysisContext context, INamedTypeSymbol attribute)
    {
        if (context.Symbol is not IPropertySymbol propertySymbol || propertySymbol.PartialDefinitionPart != null)
            return;

        if (!AnalyzerTools.HasAttribute(propertySymbol, attribute))
            return;

        if (propertySymbol.NullableAnnotation != NullableAnnotation.Annotated
            && propertySymbol.Type.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T)
            return;

        context.ReportDiagnostic(Diagnostic.Create(NullableTypeRule, propertySymbol.Locations[0], propertySymbol.Name));
    }
}
