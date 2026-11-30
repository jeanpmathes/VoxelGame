// <copyright file="HostedPropertyFieldAnalyzer.cs" company="VoxelGame">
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

namespace VoxelGame.Analyzers.Analyzers;

/// <summary>
///     Warns if a field that holds a hosted property is not declared like one. Such a field must be static and readonly,
///     its name must end with <c>Property</c>, and it must be either protected, or private in a sealed class.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class HostedPropertyFieldAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    ///     The ID of diagnostics produced by this analyzer.
    /// </summary>
    public const String DiagnosticID = "MVGA0010";

    private const String Category = "Usage";
    private const String Title = "Hosted property fields must be declared correctly";
    private const String Description = "Fields that hold hosted properties must be static and readonly, end with 'Property', and be protected, or private in sealed classes.";

    private const String HostedPropertyMetadataName = "VoxelGame.GUI.Bindings.Property`1";
    private const String PropertyHostMetadataName = "VoxelGame.GUI.Bindings.PropertyHost";
    private const String Suffix = "Property";

    /// <summary>
    ///     The rule for a field that is not static and readonly.
    /// </summary>
    public static readonly DiagnosticDescriptor NotStaticReadonlyRule = new(
        DiagnosticID,
        Title,
        "Field '{0}' holds a hosted property but is not static and readonly",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        Description);

    /// <summary>
    ///     The rule for a field whose name does not end with the suffix.
    /// </summary>
    public static readonly DiagnosticDescriptor MissingSuffixRule = new(
        DiagnosticID,
        Title,
        "Field '{0}' holds a hosted property; its name must be a property name followed by 'Property'",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        Description);

    /// <summary>
    ///     The rule for a field in a class that is not sealed, if the field is not protected.
    /// </summary>
    public static readonly DiagnosticDescriptor NotProtectedRule = new(
        DiagnosticID,
        Title,
        "Field '{0}' holds a hosted property but is not protected",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        Description);

    /// <summary>
    ///     The rule for a field in a sealed class, if the field is not private.
    /// </summary>
    public static readonly DiagnosticDescriptor NotPrivateRule = new(
        DiagnosticID,
        Title,
        "Field '{0}' holds a hosted property and must be private because its class is sealed",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        Description);

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [NotStaticReadonlyRule, MissingSuffixRule, NotProtectedRule, NotPrivateRule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(static start =>
        {
            INamedTypeSymbol? hostedProperty = start.Compilation.GetTypeByMetadataName(HostedPropertyMetadataName);
            INamedTypeSymbol? propertyHost = start.Compilation.GetTypeByMetadataName(PropertyHostMetadataName);

            if (hostedProperty == null || propertyHost == null)
                return;

            start.RegisterSymbolAction(symbolContext => AnalyzeField(symbolContext, hostedProperty, propertyHost), SymbolKind.Field);
        });
    }

    private static void AnalyzeField(SymbolAnalysisContext context, INamedTypeSymbol hostedProperty, INamedTypeSymbol propertyHost)
    {
        if (context.Symbol is not IFieldSymbol field
            || field.IsImplicitlyDeclared
            || !DerivesFrom(field.ContainingType, propertyHost)
            || !HoldsHostedProperty(field, hostedProperty))
            return;

        if (!field.IsStatic || !field.IsReadOnly)
            Report(context, field, NotStaticReadonlyRule);

        if (field.Name.Length <= Suffix.Length || !field.Name.EndsWith(Suffix, StringComparison.Ordinal))
            Report(context, field, MissingSuffixRule);

        if (field.ContainingType.IsSealed)
        {
            if (field.DeclaredAccessibility != Accessibility.Private)
                Report(context, field, NotPrivateRule);
        }
        else if (field.DeclaredAccessibility != Accessibility.Protected)
        {
            Report(context, field, NotProtectedRule);
        }
    }

    private static Boolean DerivesFrom(INamedTypeSymbol? type, INamedTypeSymbol baseType)
    {
        for (INamedTypeSymbol? current = type; current != null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, baseType))
                return true;
        }

        return false;
    }

    private static Boolean HoldsHostedProperty(IFieldSymbol field, INamedTypeSymbol hostedProperty)
    {
        for (INamedTypeSymbol? current = field.Type as INamedTypeSymbol; current != null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, hostedProperty))
                return true;
        }

        return false;
    }

    private static void Report(SymbolAnalysisContext context, ISymbol field, DiagnosticDescriptor rule)
    {
        context.ReportDiagnostic(Diagnostic.Create(rule, field.Locations[0], field.Name));
    }
}
