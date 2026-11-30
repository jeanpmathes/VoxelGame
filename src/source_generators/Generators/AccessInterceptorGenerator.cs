// <copyright file="AccessInterceptorGenerator.cs" company="VoxelGame">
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
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using VoxelGame.SourceGenerators.Utilities;

namespace VoxelGame.SourceGenerators.Generators;

/// <summary>
///     Generates the setters of two-way bindings at compile time. The generator intercepts each call to
///     <c>Binding.Access(target, getter)</c> and passes a setter generated from the getter. It reports a getter that
///     does not meet the requirements of <c>Binding.Access</c> as an error.
/// </summary>
[Generator]
public sealed class AccessInterceptorGenerator : IIncrementalGenerator
{
    /// <summary>
    ///     The ID of the diagnostic for unsupported getters.
    /// </summary>
    public const String UnsupportedExpressionDiagnosticID = "MVGG0001";

    /// <summary>
    ///     The namespace of the generated interceptors.
    /// </summary>
    public const String InterceptorNamespace = "VoxelGame.SourceGenerators.Generated";

    private const String BindingTypeName = "VoxelGame.GUI.Bindings.Binding";

    private static readonly DiagnosticDescriptor unsupportedExpression = new(
        UnsupportedExpressionDiagnosticID,
        "Unsupported two-way binding expression",
        "The getter of a two-way binding must be a chain of property accesses that ends at a writable property: {0}",
        "Usage",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValueProvider<ImmutableArray<CallModel>> calls = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => IsSyntaxTargetForGeneration(node),
                static (ctx, ct) => GetSemanticTargetForGeneration(ctx, ct))
            .WhereNotNull()
            .Collect();

        context.RegisterSourceOutput(calls,
            static (spc, source) => Execute(source, spc));
    }

    private static Boolean IsSyntaxTargetForGeneration(SyntaxNode node)
    {
        return node is InvocationExpressionSyntax
        {
            Expression: MemberAccessExpressionSyntax {Name.Identifier.ValueText: "Access"} or SimpleNameSyntax {Identifier.ValueText: "Access"},
            ArgumentList.Arguments.Count: 2
        };
    }

    private static CallModel? GetSemanticTargetForGeneration(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        InvocationExpressionSyntax invocation = (InvocationExpressionSyntax) context.Node;

        if (context.SemanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol method)
            return null;

        INamedTypeSymbol? bindingType = context.SemanticModel.Compilation.GetTypeByMetadataName(BindingTypeName);

        if (bindingType == null
            || !SymbolEqualityComparer.Default.Equals(method.ContainingType, bindingType)
            || method.Parameters is not [_, _])
            return null;

        if (method.TypeArguments[0].IsValueType)
            return null;

        if (GetArgument(invocation, method.Parameters[1]) is not {} getter)
            return null;

        List<MemberAccessExpressionSyntax>? accesses = GetPropertyAccesses(getter);
        List<AccessStep> steps = [];
        IPropertySymbol? first = null;

        String? problem = accesses == null
            ? $"'{getter}' is not a lambda whose body is a chain of property accesses on its parameter"
            : FindProblem(accesses, method, context.SemanticModel, steps, out first, cancellationToken);

        String? castType = null;
        String value = "v";

        if (problem == null && first != null && method.TypeArguments.Any(SymbolTools.UsesTypeParameter))
        {
            castType = GetTypeName(first.ContainingType, method);
            String? valueType = GetTypeName(method.TypeArguments[1], method);

            if (castType == null || valueType == null)
                problem = "The call uses a type parameter that is not a type argument of the call";
            else if (valueType != "TValue")
                value = $"global::System.Runtime.CompilerServices.Unsafe.As<TValue, {valueType}>(ref v)";
        }

        if (problem != null || accesses == null || first == null)
        {
            Location location = invocation.GetLocation();

            return new CallModel(Interceptor: null, problem ?? "", location.SourceTree?.FilePath ?? "", location.SourceSpan, location.GetLineSpan().Span);
        }

        if (context.SemanticModel.GetInterceptableLocation(invocation, cancellationToken) is not {} interceptableLocation)
            return null;

        InterceptorModel interceptor = new(
            interceptableLocation.GetInterceptsLocationAttributeSyntax(),
            method.TypeArguments[0].ToDisplayString(SourceCodeTools.SymbolDisplayFormat),
            method.TypeArguments[1].ToDisplayString(SourceCodeTools.SymbolDisplayFormat),
            castType,
            value,
            [.. steps]);

        return new CallModel(interceptor, "", "", Span: default, LineSpan: default);
    }

    private static ExpressionSyntax? GetArgument(InvocationExpressionSyntax invocation, IParameterSymbol parameter)
    {
        SeparatedSyntaxList<ArgumentSyntax> arguments = invocation.ArgumentList.Arguments;

        for (Int32 index = 0; index < arguments.Count; index++)
        {
            ArgumentSyntax argument = arguments[index];

            Boolean isMatch = argument.NameColon is {} name
                ? name.Name.Identifier.ValueText == parameter.Name
                : index == parameter.Ordinal;

            if (isMatch)
                return argument.Expression;
        }

        return null;
    }

    /// <summary>
    ///     Gets the name of a type in a generic interceptor. The interceptor has the type parameters <c>TTarget</c> and
    ///     <c>TValue</c>, so it can only name the type parameters of the calling code that are type arguments of the call.
    /// </summary>
    /// <returns>The name, or <see langword="null" /> if the interceptor cannot name the type.</returns>
    private static String? GetTypeName(ITypeSymbol type, IMethodSymbol method)
    {
        if (!SymbolTools.UsesTypeParameter(type))
            return type.ToDisplayString(SourceCodeTools.SymbolDisplayFormat);

        switch (type)
        {
            case ITypeParameterSymbol when SymbolEqualityComparer.Default.Equals(type, method.TypeArguments[0]):
                return "TTarget";

            case ITypeParameterSymbol when SymbolEqualityComparer.Default.Equals(type, method.TypeArguments[1]):
                return "TValue";

            case IArrayTypeSymbol array:
                String? element = GetTypeName(array.ElementType, method);

                return element == null ? null : $"{element}[{new String(c: ',', array.Rank - 1)}]";

            case INamedTypeSymbol named:
                String? prefix = named.ContainingType != null
                    ? GetTypeName(named.ContainingType, method) is {} container ? $"{container}." : null
                    : named.ContainingNamespace.IsGlobalNamespace
                        ? "global::"
                        : $"global::{named.ContainingNamespace.ToDisplayString()}.";

                if (prefix == null)
                    return null;

                List<String> arguments = [];

                foreach (ITypeSymbol argument in named.TypeArguments)
                {
                    if (GetTypeName(argument, method) is not {} name)
                        return null;

                    arguments.Add(name);
                }

                String identifier = SyntaxFacts.GetKeywordKind(named.Name) != SyntaxKind.None ? $"@{named.Name}" : named.Name;

                return arguments.Count == 0 ? $"{prefix}{identifier}" : $"{prefix}{identifier}<{String.Join(", ", arguments)}>";

            default:
                return null;
        }
    }

    private static List<MemberAccessExpressionSyntax>? GetPropertyAccesses(ExpressionSyntax getter)
    {
        (String? parameter, CSharpSyntaxNode? body) = getter switch
        {
            SimpleLambdaExpressionSyntax simple => (simple.Parameter.Identifier.ValueText, simple.Body),
            ParenthesizedLambdaExpressionSyntax {ParameterList.Parameters: [var single]} parenthesized => (single.Identifier.ValueText, parenthesized.Body),
            _ => (null, null)
        };

        List<MemberAccessExpressionSyntax> accesses = [];
        CSharpSyntaxNode? current = body;

        while (current is MemberAccessExpressionSyntax {RawKind: (Int32) SyntaxKind.SimpleMemberAccessExpression} access)
        {
            accesses.Insert(index: 0, access);
            current = access.Expression;
        }

        if (accesses.Count == 0 || current is not IdentifierNameSyntax identifier || identifier.Identifier.ValueText != parameter)
            return null;

        return accesses;
    }

    private static String? FindProblem(List<MemberAccessExpressionSyntax> accesses, IMethodSymbol method, SemanticModel model, List<AccessStep> steps, out IPropertySymbol? first, CancellationToken cancellationToken)
    {
        first = null;

        for (Int32 index = 0; index < accesses.Count; index++)
        {
            MemberAccessExpressionSyntax access = accesses[index];
            Boolean isLast = index == accesses.Count - 1;

            if (model.GetSymbolInfo(access, cancellationToken).Symbol is not IPropertySymbol {IsStatic: false, IsIndexer: false} property)
                return $"'{access.Name}' is not an instance property";

            first ??= property;

            if (!isLast && property.Type.IsValueType)
                return $"'{access.Name}' is an intermediate property with a value type";

            if (isLast && !model.Compilation.ClassifyConversion(method.TypeArguments[1], property.Type).IsImplicit)
                return $"'{access.Name}' cannot be assigned a value of type '{method.TypeArguments[1].ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}'";

            IMethodSymbol? accessor = isLast ? property.SetMethod : property.GetMethod;

            if (accessor is null or {IsInitOnly: true})
                return isLast ? $"'{access.Name}' is not writable" : $"'{access.Name}' is not readable";

            String identifier = access.Name.Identifier.Text;

            if (IsAccessible(property, model.Compilation) && IsAccessible(accessor, model.Compilation))
            {
                steps.Add(new AccessStep(identifier, AccessorName: null, "", ""));

                continue;
            }

            if (!CanUseUnsafeAccessor(property, model.Compilation))
                return $"'{access.Name}' is not accessible to generated code";

            steps.Add(new AccessStep(identifier,
                accessor.MetadataName,
                property.ContainingType.ToDisplayString(SourceCodeTools.SymbolDisplayFormat),
                property.Type.ToDisplayString(SourceCodeTools.SymbolDisplayFormat)));
        }

        foreach (ITypeSymbol type in method.TypeArguments)
        {
            if (SymbolTools.UsesTypeParameter(type))
                continue;

            if (!IsAccessible(type, model.Compilation))
                return $"'{type.Name}' is not accessible to generated code";
        }

        return null;
    }

    private static Boolean IsAccessible(ISymbol symbol, Compilation compilation)
    {
        return compilation.IsSymbolAccessibleWithin(symbol, compilation.Assembly);
    }

    /// <summary>
    ///     Whether generated code can use an unsafe accessor for a property that it cannot access directly. The
    ///     accessor names the declaring type and the property type, so both must be accessible. The declaring type must
    ///     be a class that is not generic.
    /// </summary>
    private static Boolean CanUseUnsafeAccessor(IPropertySymbol property, Compilation compilation)
    {
        for (INamedTypeSymbol? type = property.ContainingType; type != null; type = type.ContainingType)
        {
            if (type.IsGenericType)
                return false;
        }

        return property.ContainingType.TypeKind == TypeKind.Class
               && IsAccessible(property.ContainingType, compilation)
               && IsAccessible(property.Type, compilation)
               && !SymbolTools.UsesTypeParameter(property.Type);
    }

    private static void Execute(ImmutableArray<CallModel> calls, SourceProductionContext context)
    {
        foreach (CallModel call in calls)
        {
            if (call.Interceptor != null)
                continue;

            Location location = Location.Create(call.FilePath, call.Span, call.LineSpan);
            context.ReportDiagnostic(Diagnostic.Create(unsupportedExpression, location, call.Problem));
        }

        InterceptorModel[] interceptors = [.. calls.Select(static call => call.Interceptor).OfType<InterceptorModel>()];

        if (interceptors.Length == 0)
            return;

        context.AddSource("BindingAccess_Interceptors.g.cs", SourceText.From(GenerateSource(interceptors), Encoding.UTF8));
    }

    private static String GenerateSource(InterceptorModel[] interceptors)
    {
        StringBuilder builder = new();

        builder.AppendPreamble<AccessInterceptorGenerator>();

        builder.AppendLine($$"""
                             namespace System.Runtime.CompilerServices
                             {
                                 [global::System.AttributeUsage(global::System.AttributeTargets.Method, AllowMultiple = true)]
                                 file sealed class InterceptsLocationAttribute : global::System.Attribute
                                 {
                                     public InterceptsLocationAttribute(global::System.Int32 version, global::System.String data)
                                     {
                                         _ = version;
                                         _ = data;
                                     }
                                 }
                             }

                             namespace {{InterceptorNamespace}}
                             {
                                 file static class BindingAccessInterceptors
                                 {
                             """);

        for (Int32 index = 0; index < interceptors.Length; index++)
        {
            InterceptorModel interceptor = interceptors[index];

            if (index > 0)
                builder.AppendLine();

            AppendInterceptor(builder, interceptor, index);
        }

        builder.AppendLine("""
                               }
                           }
                           """);

        return builder.ToString();
    }

    private static void AppendInterceptor(StringBuilder builder, InterceptorModel interceptor, Int32 index)
    {
        // A call in generic code uses type parameters that the interceptor cannot name, so the interceptor is generic and casts the target.
        String setter = interceptor.CastType == null ? "x" : $"(({interceptor.CastType}) (global::System.Object) x!)";
        List<String> accessors = [];

        for (Int32 step = 0; step < interceptor.Steps.Length; step++)
        {
            AccessStep access = interceptor.Steps[step];
            Boolean isLast = step == interceptor.Steps.Length - 1;

            if (access.AccessorName == null)
            {
                setter = isLast ? $"{setter}.{access.Identifier} = {interceptor.Value}" : $"{setter}.{access.Identifier}";

                continue;
            }

            String name = $"Access{index}Accessor{step}";

            String signature = isLast
                ? $"void {name}({access.DeclaringType} target, {access.PropertyType} value)"
                : $"{access.PropertyType} {name}({access.DeclaringType} target)";

            accessors.Add($"""

                                   [global::System.Runtime.CompilerServices.UnsafeAccessor(global::System.Runtime.CompilerServices.UnsafeAccessorKind.Method, Name = "{access.AccessorName}")]
                                   private static extern {signature};
                           """);

            setter = isLast ? $"{name}({setter}, {interceptor.Value})" : $"{name}({setter})";
        }

        builder.AppendLine(interceptor.CastType == null
            ? $$"""
                        {{interceptor.Attribute}}
                        public static global::VoxelGame.GUI.Bindings.Binding<{{interceptor.ValueType}}> Access{{index}}({{interceptor.TargetType}} target, global::System.Func<{{interceptor.TargetType}}, {{interceptor.ValueType}}> getter)
                        {
                            return global::VoxelGame.GUI.Bindings.Binding.Access(target, getter, static (x, v) => {{setter}});
                        }
                """
            : $$"""
                        {{interceptor.Attribute}}
                        public static global::VoxelGame.GUI.Bindings.Binding<TValue> Access{{index}}<TTarget, TValue>(TTarget target, global::System.Func<TTarget, TValue> getter)
                            where TTarget : class
                        {
                            return global::VoxelGame.GUI.Bindings.Binding.Access(target, getter, static (x, v) => {{setter}});
                        }
                """);

        foreach (String accessor in accessors)
            builder.AppendLine(accessor);
    }

    /// <summary>
    ///     One property access of a getter.
    /// </summary>
    /// <param name="Identifier">The identifier of the property, as written.</param>
    /// <param name="AccessorName">
    ///     The metadata name of the accessor that the generated code calls through an unsafe accessor, or
    ///     <see langword="null" /> if the generated code can access the property directly.
    /// </param>
    /// <param name="DeclaringType">The type that declares the property, if an unsafe accessor is used.</param>
    /// <param name="PropertyType">The type of the property, if an unsafe accessor is used.</param>
    private readonly record struct AccessStep(String Identifier, String? AccessorName, String DeclaringType, String PropertyType);

    private readonly record struct InterceptorModel(String Attribute, String TargetType, String ValueType, String? CastType, String Value, EquatableArray<AccessStep> Steps);

    private readonly record struct CallModel(InterceptorModel? Interceptor, String Problem, String FilePath, TextSpan Span, LinePositionSpan LineSpan);
}
