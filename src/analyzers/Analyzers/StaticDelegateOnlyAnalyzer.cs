// <copyright file="StaticDelegateOnlyAnalyzer.cs" company="VoxelGame">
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
///     Requires arguments for parameters marked with <see cref="StaticDelegateOnlyAttribute" /> to be static.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StaticDelegateOnlyAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    ///     The ID of the diagnostic that this analyzer reports.
    /// </summary>
    public const String DiagnosticID = "MVGA0009";

    private const String Category = "Usage";

    private static readonly DiagnosticDescriptor rule = new(
        DiagnosticID,
        "Argument must be a static delegate",
        "The argument for parameter '{0}' of '{1}' must be a static delegate: pass a static lambda, a static method, or a parameter marked [StaticDelegateOnly]",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        "Parameters marked with [StaticDelegateOnly] only accept static lambdas or anonymous methods, method groups of static methods, null, or parameters that are themselves marked with [StaticDelegateOnly].");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(static start =>
        {
            INamedTypeSymbol? attribute = AnalyzerTools.GetAttributeSymbol<StaticDelegateOnlyAttribute>(start.Compilation);

            if (attribute == null)
                return;

            start.RegisterOperationAction(operationContext => AnalyzeArgument(operationContext, attribute), OperationKind.Argument);
        });
    }

    private static void AnalyzeArgument(OperationAnalysisContext context, INamedTypeSymbol attribute)
    {
        if (context.Operation is not IArgumentOperation {Parameter: {} parameter} argument)
            return;

        if (argument.ArgumentKind == ArgumentKind.DefaultValue || !IsMarked(parameter, attribute))
            return;

        if (IsStatic(argument.Value, attribute))
            return;

        String method = parameter.ContainingSymbol.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);

        context.ReportDiagnostic(Diagnostic.Create(rule, argument.Value.Syntax.GetLocation(), parameter.Name, method));
    }

    private static Boolean IsStatic(IOperation operation, INamedTypeSymbol attribute)
    {
        return operation switch
        {
            IDelegateCreationOperation creation => IsStatic(creation.Target, attribute),
            IConversionOperation conversion => IsStatic(conversion.Operand, attribute),
            IAnonymousFunctionOperation lambda => lambda.Symbol.IsStatic,
            IMethodReferenceOperation reference => reference.Method.IsStatic && reference.Instance == null,
            IParameterReferenceOperation reference => IsMarked(reference.Parameter, attribute),
            _ => IsLiterallyNull(operation)
        };
    }

    private static Boolean IsLiterallyNull(IOperation operation)
    {
        // Literally? Get it? As in, "null literal"? So funny.
        return operation.ConstantValue is {HasValue: true, Value: null};
    }

    private static Boolean IsMarked(IParameterSymbol parameter, INamedTypeSymbol attribute)
    {
        return AnalyzerTools.HasAttribute(parameter.OriginalDefinition, attribute);
    }
}
