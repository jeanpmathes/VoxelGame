// <copyright file="VariableOnlyAnalyzer.cs" company="VoxelGame">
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
using Microsoft.CodeAnalysis.Operations;
using VoxelGame.Analyzers.Utilities;
using VoxelGame.Annotations.Attributes;

namespace VoxelGame.Analyzers.Analyzers;

/// <summary>
///     Reports arguments that break the rule of <see cref="VariableOnlyAttribute" />.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class VariableOnlyAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    ///     The ID of the diagnostic that this analyzer reports.
    /// </summary>
    public const String DiagnosticID = "MVGA0012";

    private const String Category = "Usage";

    private static readonly DiagnosticDescriptor rule = new(
        DiagnosticID,
        "Argument must be a variable",
        "The argument for parameter '{0}' of '{1}' must be a local variable, a parameter, or 'this'",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        "Parameters marked with [VariableOnly] only accept local variables, parameters, or 'this'.");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(static start =>
        {
            INamedTypeSymbol? attribute = AnalyzerTools.GetAttributeSymbol<VariableOnlyAttribute>(start.Compilation);

            if (attribute == null)
                return;

            start.RegisterOperationAction(operationContext => AnalyzeArgument(operationContext, attribute), OperationKind.Argument);
        });
    }

    private static void AnalyzeArgument(OperationAnalysisContext context, INamedTypeSymbol attribute)
    {
        if (context.Operation is not IArgumentOperation {Parameter: {} parameter} argument)
            return;

        if (argument.ArgumentKind == ArgumentKind.DefaultValue || !AnalyzerTools.HasAttribute(parameter.OriginalDefinition, attribute))
            return;

        if (IsVariable(argument.Value))
            return;

        String method = parameter.ContainingSymbol.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);

        context.ReportDiagnostic(Diagnostic.Create(rule, argument.Value.Syntax.GetLocation(), parameter.Name, method));
    }

    private static Boolean IsVariable(IOperation operation)
    {
        return operation switch
        {
            ILocalReferenceOperation => true,
            IParameterReferenceOperation => true,
            IInstanceReferenceOperation {ReferenceKind: InstanceReferenceKind.ContainingTypeInstance} => true,

            // Example: Run(local) // Where Run([VariableOnly] Object target) and local is a struct
            // Becomes  Conversion(LocalReference(local))
            // The compiler passes local as a conversion so we need to check the operand to extract the variable.
            // A user-defined conversion uses an operator method which would therefore not be a direct variable usage.
            IConversionOperation {OperatorMethod: null} conversion => IsVariable(conversion.Operand),

            // Example: local?.Watch() // Where Watch([VariableOnly] this)
            // Becomes  ConditionalAccess(LocalReference(local), Invocation(Watch, ConditionalAccessInstance))
            // The compiler passes local?. as a conditional access so we need to find the outer conditional access to extract the variable.
            IConditionalAccessInstanceOperation instance => GetConditionalAccess(instance) is {} access && IsVariable(access.Operation),

            _ => false
        };
    }

    private static IConditionalAccessOperation? GetConditionalAccess(IConditionalAccessInstanceOperation instance)
    {
        for (IOperation? current = instance.Parent; current != null; current = current.Parent)
        {
            if (current is IConditionalAccessOperation access)
                return access;
        }

        return null;
    }
}
