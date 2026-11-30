// <copyright file="EnumUtilityGenerator.cs" company="VoxelGame">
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
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using VoxelGame.SourceGenerators.Utilities;

namespace VoxelGame.SourceGenerators.Generators;

/// <summary>
///     Generates helpful utilities for enums.
/// </summary>
[Generator]
public class EnumUtilityGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<EnumModel> models = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (s, _) => IsSyntaxTargetForGeneration(s),
                static (ctx, _) => GetSemanticTargetForGeneration(ctx))
            .WhereNotNull();

        context.RegisterSourceOutput(models,
            static (spc, source) => Execute(source, spc));
    }

    private static Boolean IsSyntaxTargetForGeneration(SyntaxNode node)
    {
        return node is EnumDeclarationSyntax;
    }

    private static EnumModel? GetSemanticTargetForGeneration(GeneratorSyntaxContext context)
    {
        return GetEnumModel(context.SemanticModel, (EnumDeclarationSyntax) context.Node);
    }

    private static EnumModel? GetEnumModel(SemanticModel semanticModel, MemberDeclarationSyntax declarationSyntax)
    {
        if (ModelExtensions.GetDeclaredSymbol(semanticModel, declarationSyntax) is not INamedTypeSymbol enumSymbol)
            return null;

        if (enumSymbol.DeclaredAccessibility is not Accessibility.Public and not Accessibility.Internal)
            return null;

        String accessibility = SyntaxFacts.GetText(enumSymbol.DeclaredAccessibility);

        ContainingType? containingType = SyntaxTools.GetContainingType(declarationSyntax, semanticModel);
        String @namespace = SyntaxTools.GetNamespace(declarationSyntax);
        String name = enumSymbol.ToDisplayString(SourceCodeTools.SymbolDisplayFormat);

        if (GetNumberOfGenericNestingLevels(containingType) > 1)
            return null;

        ImmutableArray<ISymbol> members = enumSymbol.GetMembers();
        List<EnumMember> memberModel = new(members.Length);

        foreach (ISymbol member in members)
            if (member is IFieldSymbol {ConstantValue: {} value})
                memberModel.Add(new EnumMember(member.Name, IntegerConstant.From(enumSymbol.EnumUnderlyingType, value)));

        Boolean isFlag = false;

        foreach (AttributeData attribute in enumSymbol.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() != typeof(FlagsAttribute).FullName) continue;

            isFlag = true;

            break;
        }

        return new EnumModel(containingType, @namespace, accessibility, name, isFlag, memberModel);
    }

    private static Int32 GetNumberOfGenericNestingLevels(ContainingType? containingType)
    {
        Int32 levels = 0;

        while (containingType != null)
        {
            if (containingType.TypeParameters != null)
                levels++;

            containingType = containingType.Child;
        }

        return levels;
    }

    private static void Execute(EnumModel value, SourceProductionContext context)
    {
        String result = GenerateSourceCode(value);

        context.AddSource($"{NameTools.SanitizeForIO(value.Name)}_EnumUtility.g.cs", SourceText.From(result, Encoding.UTF8));
    }

    private static String GenerateSourceCode(EnumModel model)
    {
        StringBuilder builder = new();

        builder.AppendPreamble<EnumUtilityGenerator>().AppendNamespace(model.Namespace);

        (String? typeParameters, String? constraints) = GetTypeParameterAndConstraints(model.ContainingType);

        builder.Append($$"""
                         /// <summary />
                         public static partial class EnumExtensions
                         {
                             /// <summary>
                             /// A faster alternative to <see cref="global::System.Object.ToString"/> for the enum <see cref="{{NameTools.SanitizeForDocumentationReference(model.Name)}}"/>.
                             /// </summary>
                             {{model.Accessibility}} static global::System.String ToStringFast{{typeParameters}}(this {{model.Name}} value) {{constraints}}
                                 => value switch
                                 {

                         """);

        HashSet<IntegerConstant> coveredForSwitch = [];

        foreach (EnumMember member in model.Members)
        {
            if (!coveredForSwitch.Add(member.Value)) continue;

            builder.Append($"""
                                        {model.Name}.{member.Name} => nameof({model.Name}.{member.Name}),

                            """);
        }

        builder.Append($$"""

                                     _ => {{(model.IsFlag ? $"FormatFlags{typeParameters}(value)" : "value.ToString()")}}
                                 };
                         """);

        if (model.IsFlag)
        {
            builder.Append($$"""

                                 private static global::System.String FormatFlags{{typeParameters}}({{model.Name}} value) {{constraints}}
                                 {
                                     global::System.UInt64 remaining = unchecked((global::System.UInt64)value);
                                     global::System.UInt64 current = 0UL;
                                     
                                     if (remaining == 0UL)
                                         return "0";
                                         
                                     global::System.Text.StringBuilder sb = new();
                                     global::System.Boolean first = true;
                             """);

            HashSet<IntegerConstant> coveredForFlag = [];

            foreach (EnumMember member in model.Members)
            {
                if (!member.Value.IsFlag) continue;
                if (!coveredForFlag.Add(member.Value)) continue;

                builder.Append($$"""
                                         
                                         
                                         current = unchecked((global::System.UInt64){{model.Name}}.{{member.Name}});
                                         if ((remaining & current) == current)
                                         {    
                                             remaining &= ~current;
                                             
                                             if (!first) sb.Append(", ");
                                             first = false;
                                             
                                             sb.Append(nameof({{model.Name}}.{{member.Name}}));
                                         }
                                 """);
            }

            builder.Append(value: """
                                                
                                                
                                          return remaining == 0UL ? sb.ToString() : value.ToString();
                                      }
                                  """);
        }

        builder.Append(value: """

                              }

                              """);

        return builder.ToString();
    }

    private static (String? typeParameters, String? constraints) GetTypeParameterAndConstraints(ContainingType? containingType)
    {
        while (containingType != null)
        {
            if (containingType.TypeParameters != null)
                return (containingType.TypeParameters, containingType.Constraints);

            containingType = containingType.Child;
        }

        return (null, null);
    }

    private readonly record struct EnumMember(String Name, IntegerConstant Value);

    private readonly record struct EnumModel(ContainingType? ContainingType, String Namespace, String Accessibility, String Name, Boolean IsFlag, EquatableArray<EnumMember> Members)
    {
        public EnumModel(ContainingType? containingType, String @namespace, String accessibility, String name, Boolean isFlag, List<EnumMember> members)
            : this(containingType, @namespace, accessibility, name, isFlag, members.ToEquatableArray()) {}
    }
}
