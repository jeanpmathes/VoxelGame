// <copyright file="ValueSemanticsUsageAnalyzer.cs" company="VoxelGame">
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
///     Analyzes the usage of the <see cref="ValueSemanticsAttribute" />.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ValueSemanticsUsageAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    ///     The ID of diagnostics produced by this analyzer.
    /// </summary>
    public const String DiagnosticID = "MVGA0008";

    private const String Category = "Usage";

    private static readonly DiagnosticDescriptor rule = new(
        DiagnosticID,
        "ValueSemantics usage invalid",
        "Type '{0}' is marked with [ValueSemantics] but contains property '{1}', which is not supported",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        "The ValueSemantics attribute can only be applied to structs with no properties.");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(static start =>
        {
            INamedTypeSymbol? attribute = AnalyzerTools.GetAttributeSymbol<ValueSemanticsAttribute>(start.Compilation);

            if (attribute == null)
                return;

            start.RegisterSymbolAction(symbolContext => AnalyzeStruct(symbolContext, attribute), SymbolKind.NamedType);
        });
    }

    private static void AnalyzeStruct(SymbolAnalysisContext context, INamedTypeSymbol attribute)
    {
        if (context.Symbol is not INamedTypeSymbol {TypeKind: TypeKind.Struct, IsRecord: false} typeSymbol || !AnalyzerTools.HasAttribute(typeSymbol, attribute))
            return;

        foreach (IPropertySymbol member in typeSymbol.GetMembers().OfType<IPropertySymbol>())
            context.ReportDiagnostic(Diagnostic.Create(rule, member.Locations[0], typeSymbol.Name, member.Name));
    }
}
