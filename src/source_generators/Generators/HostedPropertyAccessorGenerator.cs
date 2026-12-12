// <copyright file="HostedPropertyAccessorGenerator.cs" company="VoxelGame">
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
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using VoxelGame.Annotations.Attributes;
using VoxelGame.SourceGenerators.Utilities;

namespace VoxelGame.SourceGenerators.Generators;

/// <summary>
///     Generates the property accessors of classes marked with <see cref="GenerateHostedPropertyAccessorsAttribute" />.
/// </summary>
[Generator]
public sealed class HostedPropertyAccessorGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        String attributeName = typeof(GenerateHostedPropertyAccessorsAttribute).FullName ?? nameof(GenerateHostedPropertyAccessorsAttribute);

        IncrementalValuesProvider<ClassModel> models = context.SyntaxProvider.ForAttributeWithMetadataName(attributeName,
                static (s, _) => IsSyntaxTargetForGeneration(s),
                static (ctx, _) => GetSemanticTargetForGeneration(ctx))
            .WhereNotNull();

        context.RegisterSourceOutput(models,
            static (spc, model) => Execute(model, spc));
    }

    private static Boolean IsSyntaxTargetForGeneration(SyntaxNode node)
    {
        return node is ClassDeclarationSyntax;
    }

    private static ClassModel? GetSemanticTargetForGeneration(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetSymbol is not INamedTypeSymbol type)
            return null;

        INamedTypeSymbol? hostedProperty = HostedPropertyAccessors.GetPropertyType(context.SemanticModel.Compilation);
        EquatableArray<AccessorModel> accessors = GetAccessorModels(type, hostedProperty);

        if (accessors.Length == 0)
            return null;

        ClassDeclarationSyntax declaration = (ClassDeclarationSyntax) context.TargetNode;

        return new ClassModel(
            SyntaxTools.GetTypeChain(declaration, context.SemanticModel),
            SyntaxTools.GetNamespace(declaration),
            type.ToDisplayString(SourceCodeTools.SymbolDisplayFormat),
            accessors);
    }

    private static EquatableArray<AccessorModel> GetAccessorModels(INamedTypeSymbol type, INamedTypeSymbol? hostedProperty)
    {
        ImmutableArray<AccessorModel>.Builder accessors = ImmutableArray.CreateBuilder<AccessorModel>();

        foreach (ISymbol member in type.GetMembers())
        {
            if (member is IFieldSymbol field && HostedPropertyAccessors.TryGet(field, hostedProperty, out String name, out ITypeSymbol? valueType))
                accessors.Add(new AccessorModel(field.Name, name, valueType.ToDisplayString(SourceCodeTools.SymbolDisplayFormat)));
        }

        return [.. accessors];
    }

    private static void Execute(ClassModel model, SourceProductionContext context)
    {
        String result = GenerateSource(model);

        context.AddSource($"{NameTools.SanitizeForIO(model.DeclaringType)}_HostedPropertyAccessors.g.cs", SourceText.From(result, Encoding.UTF8));
    }

    private static String GenerateSource(ClassModel model)
    {
        StringBuilder builder = new();

        builder.AppendPreamble<HostedPropertyAccessorGenerator>().AppendNamespace(model.Namespace);

        builder.AppendNestedClass(model.Type,
            (content, indent) =>
            {
                for (Int32 index = 0; index < model.Accessors.Length; index += 1)
                {
                    if (index > 0)
                        content.AppendLine();

                    AppendAccessor(content, indent, model.Accessors[index]);
                }
            });

        return builder.ToString();
    }

    private static void AppendAccessor(StringBuilder builder, String indent, AccessorModel accessor)
    {
        builder.AppendLine($$"""
                             {{indent}}/// <inheritdoc cref="{{accessor.FieldName}}" />
                             {{indent}}public global::VoxelGame.GUI.Bindings.PropertyValue<{{accessor.ValueType}}> {{accessor.Name}}
                             {{indent}}{
                             {{indent}}    get => {{accessor.FieldName}}.Get(this);
                             {{indent}}    set => {{accessor.FieldName}}.Set(this, value);
                             {{indent}}}
                             """);
    }

    private readonly record struct ClassModel(
        ContainingType Type,
        String Namespace,
        String DeclaringType,
        EquatableArray<AccessorModel> Accessors);

    private readonly record struct AccessorModel(String FieldName, String Name, String ValueType);
}
