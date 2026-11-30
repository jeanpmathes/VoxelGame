// <copyright file="GenerateMeasureUsageAnalyzer.cs" company="VoxelGame">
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
///     Warns when <see cref="GenerateMeasureAttribute" /> is applied to an invalid property.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GenerateMeasureUsageAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    ///     The diagnostic identifier for invalid attribute usage.
    /// </summary>
    public const String DiagnosticID = "MVGA0007";

    private const String Category = "Usage";
    private const String Title = "GenerateMeasure can only be applied to unit properties";
    private const String Description = "Properties marked with GenerateMeasure must be static properties of type Unit.";
    private const String UnitMetadataName = "VoxelGame.Core.Utilities.Units.Unit";

    /// <summary>
    ///     The rule for a property that is not static.
    /// </summary>
    public static readonly DiagnosticDescriptor NotStaticRule = new(
        DiagnosticID,
        Title,
        "Property '{0}' is marked with GenerateMeasure but is not static",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        Description);

    /// <summary>
    ///     The rule for a property whose type is not a unit.
    /// </summary>
    public static readonly DiagnosticDescriptor WrongTypeRule = new(
        DiagnosticID,
        Title,
        "Property '{0}' is marked with GenerateMeasure but its type is not VoxelGame.Core.Utilities.Units.Unit",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        Description);

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [NotStaticRule, WrongTypeRule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(static start =>
        {
            INamedTypeSymbol? attribute = AnalyzerTools.GetAttributeSymbol<GenerateMeasureAttribute>(start.Compilation);

            if (attribute == null)
                return;

            INamedTypeSymbol? unitType = start.Compilation.GetTypeByMetadataName(UnitMetadataName);

            start.RegisterSymbolAction(symbolContext => AnalyzeProperty(symbolContext, attribute, unitType), SymbolKind.Property);
        });
    }

    private static void AnalyzeProperty(SymbolAnalysisContext context, INamedTypeSymbol attribute, INamedTypeSymbol? unitType)
    {
        if (context.Symbol is not IPropertySymbol propertySymbol || !AnalyzerTools.HasAttribute(propertySymbol, attribute))
            return;

        Location location = propertySymbol.Locations[0];

        if (!propertySymbol.IsStatic)
            context.ReportDiagnostic(Diagnostic.Create(NotStaticRule, location, propertySymbol.Name));

        if (unitType == null || !SymbolEqualityComparer.Default.Equals(propertySymbol.Type, unitType))
            context.ReportDiagnostic(Diagnostic.Create(WrongTypeRule, location, propertySymbol.Name));
    }
}
