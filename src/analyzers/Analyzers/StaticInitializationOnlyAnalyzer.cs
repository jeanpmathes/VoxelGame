// <copyright file="StaticInitializationOnlyAnalyzer.cs" company="VoxelGame">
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
///     Requires calls of methods marked with <see cref="StaticInitializationOnlyAttribute" /> to happen during static
///     initialization.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StaticInitializationOnlyAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    ///     The ID of the diagnostic that this analyzer reports.
    /// </summary>
    public const String DiagnosticID = "MVGA0011";

    private const String Category = "Usage";

    private static readonly DiagnosticDescriptor rule = new(
        DiagnosticID,
        "Method must be called during static initialization",
        "'{0}' must be called in a static constructor, in the initializer of a static field or static property, or in a method marked [StaticInitializationOnly]",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        "Methods marked with [StaticInitializationOnly] declare something that must exist before the first instance of a type is used. Calls in lambdas and local functions do not count, because they can run later.");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(static start =>
        {
            INamedTypeSymbol? attribute = AnalyzerTools.GetAttributeSymbol<StaticInitializationOnlyAttribute>(start.Compilation);

            if (attribute == null)
                return;

            start.RegisterOperationAction(operationContext => AnalyzeInvocation(operationContext, attribute), OperationKind.Invocation);
            start.RegisterOperationAction(operationContext => AnalyzeMethodReference(operationContext, attribute), OperationKind.MethodReference);
        });
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context, INamedTypeSymbol attribute)
    {
        if (context.Operation is not IInvocationOperation invocation)
            return;

        IMethodSymbol target = (invocation.TargetMethod.ReducedFrom ?? invocation.TargetMethod).OriginalDefinition;

        if (!AnalyzerTools.HasAttribute(target, attribute))
            return;

        if (!IsInLambdaOrLocalFunction(invocation) && IsStaticInitializer(context.ContainingSymbol, attribute))
            return;

        String method = target.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);

        context.ReportDiagnostic(Diagnostic.Create(rule, invocation.Syntax.GetLocation(), method));
    }

    private static void AnalyzeMethodReference(OperationAnalysisContext context, INamedTypeSymbol attribute)
    {
        if (context.Operation is not IMethodReferenceOperation reference || reference.Parent is INameOfOperation)
            return;

        IMethodSymbol target = (reference.Method.ReducedFrom ?? reference.Method).OriginalDefinition;

        if (!AnalyzerTools.HasAttribute(target, attribute))
            return;

        String method = target.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);

        context.ReportDiagnostic(Diagnostic.Create(rule, reference.Syntax.GetLocation(), method));
    }

    private static Boolean IsInLambdaOrLocalFunction(IOperation operation)
    {
        for (IOperation? current = operation.Parent; current != null; current = current.Parent)
        {
            if (current is IAnonymousFunctionOperation or ILocalFunctionOperation)
                return true;
        }

        return false;
    }

    private static Boolean IsStaticInitializer(ISymbol member, INamedTypeSymbol attribute)
    {
        return member switch
        {
            IMethodSymbol {MethodKind: MethodKind.StaticConstructor} => true,
            IMethodSymbol {MethodKind: MethodKind.Ordinary} method => AnalyzerTools.HasAttribute(method, attribute),
            IFieldSymbol {IsStatic: true} => true,
            IPropertySymbol {IsStatic: true} => true,
            _ => false
        };
    }
}
