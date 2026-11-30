// <copyright file="ConstructibleUsageAnalyzer.cs" company="VoxelGame">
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
///     Warns if the <see cref="ConstructibleAttribute" /> is used incorrectly.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ConstructibleUsageAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    ///     The ID of diagnostics produced by this analyzer.
    /// </summary>
    public const String DiagnosticID = "MVGA0006";

    private const String Category = "Usage";
    private const String Title = "Constructible constructors must be valid";
    private const String Description = "Constructible constructors must use supported kinds of parameters.";

    /// <summary>
    ///     The rule for a constructor without parameters.
    /// </summary>
    public static readonly DiagnosticDescriptor NoParametersRule = new(
        DiagnosticID,
        Title,
        "Constructor '{0}' is marked with Constructible but does not declare any parameters",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        Description);

    /// <summary>
    ///     The rule for a constructor with ref, in or out parameters.
    /// </summary>
    public static readonly DiagnosticDescriptor RefInOutParametersRule = new(
        DiagnosticID,
        Title,
        "Constructor '{0}' is marked with Constructible but uses ref, in or out parameters",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        Description);

    /// <summary>
    ///     The rule for a constructor with default parameter values.
    /// </summary>
    public static readonly DiagnosticDescriptor DefaultParameterValuesRule = new(
        DiagnosticID,
        Title,
        "Constructor '{0}' is marked with Constructible but specifies default parameter values",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        Description);

    /// <summary>
    ///     The rule for a constructor with a params parameter.
    /// </summary>
    public static readonly DiagnosticDescriptor ParamsParameterRule = new(
        DiagnosticID,
        Title,
        "Constructor '{0}' is marked with Constructible but uses a params parameter",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        Description);

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [NoParametersRule, RefInOutParametersRule, DefaultParameterValuesRule, ParamsParameterRule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(static start =>
        {
            INamedTypeSymbol? attribute = AnalyzerTools.GetAttributeSymbol<ConstructibleAttribute>(start.Compilation);

            if (attribute == null)
                return;

            start.RegisterSymbolAction(symbolContext => AnalyzeConstructor(symbolContext, attribute), SymbolKind.Method);
        });
    }

    private static void AnalyzeConstructor(SymbolAnalysisContext context, INamedTypeSymbol attribute)
    {
        if (context.Symbol is not IMethodSymbol {MethodKind: MethodKind.Constructor} constructorSymbol)
            return;

        if (!AnalyzerTools.HasAttribute(constructorSymbol, attribute))
            return;

        Location location = constructorSymbol.Locations[0];
        ImmutableArray<IParameterSymbol> parameters = constructorSymbol.Parameters;

        if (parameters.Length == 0)
        {
            Report(context, location, constructorSymbol, NoParametersRule);

            return;
        }

        foreach (IParameterSymbol parameter in parameters)
        {
            if (parameter.RefKind != RefKind.None)
            {
                Report(context, location, constructorSymbol, RefInOutParametersRule);

                return;
            }

            if (parameter.HasExplicitDefaultValue)
            {
                Report(context, location, constructorSymbol, DefaultParameterValuesRule);

                return;
            }

            if (parameter.IsParams)
            {
                Report(context, location, constructorSymbol, ParamsParameterRule);

                return;
            }
        }
    }

    private static void Report(SymbolAnalysisContext context, Location location, ISymbol constructorSymbol, DiagnosticDescriptor rule)
    {
        Diagnostic diagnostic = Diagnostic.Create(rule, location, constructorSymbol.ToDisplayString());
        context.ReportDiagnostic(diagnostic);
    }
}
