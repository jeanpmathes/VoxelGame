// <copyright file="PropertyInterfaceGenerator.cs" company="VoxelGame">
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
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using VoxelGame.Annotations.Attributes;
using VoxelGame.SourceGenerators.Utilities;

namespace VoxelGame.SourceGenerators.Generators;

/// <summary>
///     Generates the members of partial interfaces marked with <see cref="GeneratePropertyInterfaceAttribute" />.
/// </summary>
[Generator]
public sealed class PropertyInterfaceGenerator : IIncrementalGenerator
{
    private static readonly String interfaceAttributeName = typeof(GeneratePropertyInterfaceAttribute).FullName ?? nameof(GeneratePropertyInterfaceAttribute);
    private static readonly String accessorsAttributeName = typeof(GenerateHostedPropertyAccessorsAttribute).FullName ?? nameof(GenerateHostedPropertyAccessorsAttribute);

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<InterfaceModel> models = context.SyntaxProvider.ForAttributeWithMetadataName(interfaceAttributeName,
                static (s, _) => IsSyntaxTargetForGeneration(s),
                static (ctx, _) => GetSemanticTargetForGeneration(ctx))
            .WhereNotNull();

        context.RegisterSourceOutput(models,
            static (spc, model) => Execute(model, spc));
    }

    private static Boolean IsSyntaxTargetForGeneration(SyntaxNode node)
    {
        return node is InterfaceDeclarationSyntax;
    }

    private static InterfaceModel? GetSemanticTargetForGeneration(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetSymbol is not INamedTypeSymbol {TypeKind: TypeKind.Interface} @interface
            || context.Attributes.Length == 0
            || GetImplementingClass(context.Attributes[0]) is not {} implementingClass)
            return null;

        KnownTypes knownTypes = new(
            context.SemanticModel.Compilation.GetTypeByMetadataName(interfaceAttributeName),
            context.SemanticModel.Compilation.GetTypeByMetadataName(accessorsAttributeName),
            HostedPropertyAccessors.GetPropertyType(context.SemanticModel.Compilation));

        HashSet<String> existingNames = GetExistingMemberNames(@interface, knownTypes);
        List<MemberModel> members = [];

        foreach (MemberModel member in GetMemberModels(implementingClass, knownTypes))
        {
            if (existingNames.Add(member.Name))
                members.Add(member);
        }

        if (members.Count == 0)
            return null;

        InterfaceDeclarationSyntax declaration = (InterfaceDeclarationSyntax) context.TargetNode;

        return new InterfaceModel(
            SyntaxTools.GetTypeChain(declaration, context.SemanticModel),
            SyntaxTools.GetNamespace(declaration),
            @interface.ToDisplayString(SourceCodeTools.SymbolDisplayFormat),
            [.. members]);
    }

    /// <summary>
    ///     Gets the names of members already present on the interface or its base interfaces. Because members generated
    ///     for a base interface are not yet part of the compilation, they are determined the same way as for the
    ///     interface itself.
    /// </summary>
    private static HashSet<String> GetExistingMemberNames(INamedTypeSymbol @interface, KnownTypes knownTypes)
    {
        HashSet<String> names = [];

        foreach (ISymbol member in @interface.GetMembers())
            names.Add(member.Name);

        foreach (INamedTypeSymbol baseInterface in @interface.AllInterfaces)
        {
            foreach (ISymbol member in baseInterface.GetMembers())
                names.Add(member.Name);

            if (SymbolTools.GetAttribute(baseInterface, knownTypes.Interface) is not {} attribute
                || GetImplementingClass(attribute) is not {} implementingClass)
                continue;

            foreach (MemberModel member in GetMemberModels(implementingClass, knownTypes))
                names.Add(member.Name);
        }

        return names;
    }

    private static INamedTypeSymbol? GetImplementingClass(AttributeData attribute)
    {
        return attribute.ConstructorArguments is [{Value: INamedTypeSymbol {TypeKind: TypeKind.Class} implementingClass}]
            ? implementingClass.OriginalDefinition
            : null;
    }

    private static List<MemberModel> GetMemberModels(INamedTypeSymbol implementingClass, KnownTypes knownTypes)
    {
        List<MemberModel> members = [];

        for (INamedTypeSymbol? current = implementingClass;
             current != null && current.SpecialType != SpecialType.System_Object;
             current = current.BaseType?.OriginalDefinition)
        {
            Boolean hasAccessors = SymbolTools.HasAttribute(current, knownTypes.Accessors);

            foreach (ISymbol member in current.GetMembers())
            {
                MemberModel? model = member switch
                {
                    IFieldSymbol field when hasAccessors => GetAccessorModel(field, knownTypes.HostedProperty),
                    IPropertySymbol property => GetPropertyModel(property),
                    _ => null
                };

                if (model != null)
                    members.Add(model.Value);
            }
        }

        return members;
    }

    private static MemberModel? GetAccessorModel(IFieldSymbol field, INamedTypeSymbol? hostedProperty)
    {
        if (!HostedPropertyAccessors.TryGet(field, hostedProperty, out String name, out ITypeSymbol? valueType) || SymbolTools.UsesTypeParameter(valueType))
            return null;

        return new MemberModel(
            name,
            $"global::VoxelGame.GUI.Bindings.PropertyValue<{valueType.ToDisplayString(SourceCodeTools.SymbolDisplayFormat)}>",
            "get; set;",
            GetDocumentationReference(field));
    }

    private static MemberModel? GetPropertyModel(IPropertySymbol property)
    {
        if (property.IsStatic
            || property.IsIndexer
            || property.RefKind != RefKind.None
            || property.DeclaredAccessibility != Accessibility.Public
            || property.GetMethod is not {DeclaredAccessibility: Accessibility.Public}
            || SymbolTools.UsesTypeParameter(property.Type))
            return null;

        String accessors = property.SetMethod switch
        {
            {DeclaredAccessibility: Accessibility.Public, IsInitOnly: true} => "get; init;",
            {DeclaredAccessibility: Accessibility.Public} => "get; set;",
            _ => "get;"
        };

        return new MemberModel(
            property.Name,
            property.Type.ToDisplayString(SourceCodeTools.SymbolDisplayFormat),
            accessors,
            GetDocumentationReference(property));
    }

    private static String GetDocumentationReference(ISymbol member)
    {
        return $"{NameTools.SanitizeForDocumentationReference(member.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))}.{member.Name}";
    }

    private static void Execute(InterfaceModel model, SourceProductionContext context)
    {
        String result = GenerateSource(model);

        context.AddSource($"{NameTools.SanitizeForIO(model.DeclaringType)}_PropertyInterface.g.cs", SourceText.From(result, Encoding.UTF8));
    }

    private static String GenerateSource(InterfaceModel model)
    {
        StringBuilder builder = new();

        builder.AppendPreamble<PropertyInterfaceGenerator>().AppendNamespace(model.Namespace);

        builder.AppendNestedClass(model.Type,
            (content, indent) =>
            {
                for (Int32 index = 0; index < model.Members.Length; index += 1)
                {
                    if (index > 0)
                        content.AppendLine();

                    AppendMember(content, indent, model.Members[index]);
                }
            });

        return builder.ToString();
    }

    private static void AppendMember(StringBuilder builder, String indent, MemberModel member)
    {
        builder.AppendLine($$"""
                             {{indent}}/// <inheritdoc cref="{{member.DocumentationReference}}" />
                             {{indent}}{{member.Type}} {{member.Name}} { {{member.Accessors}} }
                             """);
    }

    private readonly record struct KnownTypes(INamedTypeSymbol? Interface, INamedTypeSymbol? Accessors, INamedTypeSymbol? HostedProperty);

    private readonly record struct InterfaceModel(
        ContainingType Type,
        String Namespace,
        String DeclaringType,
        EquatableArray<MemberModel> Members);

    private readonly record struct MemberModel(String Name, String Type, String Accessors, String DocumentationReference);
}
