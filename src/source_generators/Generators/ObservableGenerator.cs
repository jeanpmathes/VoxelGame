// <copyright file="ObservableGenerator.cs" company="VoxelGame">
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
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using VoxelGame.Annotations.Attributes;
using VoxelGame.SourceGenerators.Utilities;

namespace VoxelGame.SourceGenerators.Generators;

/// <summary>
///     Generates observable implementations for classes marked with <see cref="ObservableAttribute" />. It implements
///     partial instance properties (excluding indexers) that have a getter and a setter or init accessor. If no base
///     class implements <c>IObservable</c>, the generator also implements it on the class.
/// </summary>
[Generator]
public sealed class ObservableGenerator : IIncrementalGenerator
{
    private const String ObservableInterfaceName = "VoxelGame.Toolkit.Observable.IObservable";
    private const String ObservableNamespace = "global::VoxelGame.Toolkit.Observable";

    private static readonly String attributeName = typeof(ObservableAttribute).FullName ?? nameof(ObservableAttribute);

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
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
        if (context.TargetNode is not ClassDeclarationSyntax declaration || context.TargetSymbol is not INamedTypeSymbol type)
            return null;

        EquatableArray<PropertyModel> properties = type.GetMembers()
            .OfType<IPropertySymbol>()
            .Select(GetPropertyModel)
            .OfType<PropertyModel>()
            .ToEquatableArray();

        Compilation compilation = context.SemanticModel.Compilation;

        return new ClassModel(
            SyntaxTools.GetTypeChain(declaration, context.SemanticModel),
            SyntaxTools.GetNamespace(declaration),
            type.ToDisplayString(SourceCodeTools.SymbolDisplayFormat),
            !HasObservableBase(type, compilation.GetTypeByMetadataName(attributeName), compilation.GetTypeByMetadataName(ObservableInterfaceName)),
            type.IsSealed,
            properties);
    }

    private static PropertyModel? GetPropertyModel(IPropertySymbol property)
    {
        if (property.IsStatic
            || property.IsIndexer
            || !property.IsPartialDefinition
            || property.PartialImplementationPart != null
            || !property.ExplicitInterfaceImplementations.IsEmpty
            || property.GetMethod == null
            || property.SetMethod == null)
            return null;

        if (property.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not PropertyDeclarationSyntax declaration)
            return null;

        String modifiers = String.Join(" ",
            declaration.Modifiers
                .Where(static modifier => !modifier.IsKind(SyntaxKind.PartialKeyword))
                .Select(static modifier => modifier.Text));

        return new PropertyModel(
            property.Name,
            declaration.Identifier.Text,
            property.Type.ToDisplayString(SourceCodeTools.SymbolDisplayFormat),
            modifiers,
            GetAccessorAccessibility(property, property.GetMethod),
            GetAccessorAccessibility(property, property.SetMethod),
            property.SetMethod.IsInitOnly);
    }

    private static String GetAccessorAccessibility(IPropertySymbol property, IMethodSymbol accessor)
    {
        return accessor.DeclaredAccessibility != property.DeclaredAccessibility
            ? $"{SyntaxFacts.GetText(accessor.DeclaredAccessibility)} "
            : "";
    }

    private static Boolean HasObservableInterface(ITypeSymbol type, INamedTypeSymbol? observableInterface)
    {
        if (observableInterface == null)
            return false;

        foreach (INamedTypeSymbol implemented in type.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(implemented, observableInterface))
                return true;
        }

        return false;
    }

    private static Boolean HasObservableBase(INamedTypeSymbol type, INamedTypeSymbol? observableAttribute, INamedTypeSymbol? observableInterface)
    {
        if (type.BaseType != null && HasObservableInterface(type.BaseType, observableInterface))
            return true;

        for (INamedTypeSymbol? current = type.BaseType; current != null; current = current.BaseType)
        {
            if (SymbolTools.HasAttribute(current, observableAttribute))
                return true;
        }

        return false;
    }

    private static void Execute(ClassModel model, SourceProductionContext context)
    {
        if (model is {ImplementsObservable: false, Properties.Length: 0})
            return;

        String result = GenerateSource(model);

        context.AddSource($"{NameTools.SanitizeForIO(model.DeclaringType)}_Observable.g.cs", SourceText.From(result, Encoding.UTF8));
    }

    private static String GenerateSource(ClassModel model)
    {
        StringBuilder builder = new();

        builder.AppendPreamble<ObservableGenerator>().AppendNamespace(model.Namespace);

        ContainingType type = model.ImplementsObservable ? AddInterface(model.Type) : model.Type;

        builder.AppendNestedClass(type,
            (content, indent) =>
            {
                foreach (PropertyModel property in model.Properties)
                    content.AppendLine($"{indent}private static readonly {ObservableNamespace}.PropertyID {GetIdentifierName(property)} = {ObservableNamespace}.PropertyRegistry.Register<{model.DeclaringType}>(nameof({property.Identifier}));");

                foreach (PropertyModel property in model.Properties)
                {
                    content.AppendLine();
                    AppendProperty(content, indent, property);
                }

                if (!model.ImplementsObservable)
                    return;

                if (model.Properties.Length > 0)
                    content.AppendLine();

                AppendImplementation(content, indent, model.IsSealed);
            });

        return builder.ToString();
    }

    private static ContainingType AddInterface(ContainingType type)
    {
        return type.Child != null
            ? type with {Child = AddInterface(type.Child)}
            : type with {TypeParameters = $"{type.TypeParameters} : {ObservableNamespace}.IObservable"};
    }

    private static String GetIdentifierName(PropertyModel property)
    {
        return $"@{NameTools.ConvertPascalCaseToCamelCase(property.Name)}PropertyID";
    }

    private static void AppendProperty(StringBuilder builder, String indent, PropertyModel property)
    {
        String id = GetIdentifierName(property);
        String modifiers = String.IsNullOrEmpty(property.Modifiers) ? "" : $"{property.Modifiers} ";
        String setKeyword = property.IsInit ? "init" : "set";

        builder.AppendLine($$"""
                             {{indent}}{{modifiers}}partial {{property.Type}} {{property.Identifier}}
                             {{indent}}{
                             {{indent}}    {{property.GetAccessibility}}get
                             {{indent}}    {
                             {{indent}}        {{ObservableNamespace}}.Tracker.Track(this, {{id}});

                             {{indent}}        return field;
                             {{indent}}    }

                             {{indent}}    {{property.SetAccessibility}}{{setKeyword}}
                             {{indent}}    {
                             {{indent}}        {{ObservableNamespace}}.Tracker.ThrowIfEvaluating();

                             {{indent}}        if (global::System.Collections.Generic.EqualityComparer<{{property.Type}}>.Default.Equals(field, value))
                             {{indent}}            return;

                             {{indent}}        {{property.Type}} oldValue = field;
                             {{indent}}        field = value;

                             {{indent}}        using {{ObservableNamespace}}.ObservableTransaction.Scope transaction = {{ObservableNamespace}}.ObservableTransaction.Begin();

                             {{indent}}        On{{property.Name}}Changed(oldValue, value);
                             {{indent}}        NotifyProperty({{id}});
                             {{indent}}    }
                             {{indent}}}

                             {{indent}}partial void On{{property.Name}}Changed({{property.Type}} oldValue, {{property.Type}} newValue);
                             """);
    }

    private static void AppendImplementation(StringBuilder builder, String indent, Boolean isSealed)
    {
        String helperAccessibility = isSealed ? "private" : "protected";

        builder.AppendLine($$"""
                             {{indent}}private {{ObservableNamespace}}.ObservableState? @observableState;

                             {{indent}}/// <inheritdoc />
                             {{indent}}public void Subscribe({{ObservableNamespace}}.PropertyID property, {{ObservableNamespace}}.IObserver observer)
                             {{indent}}{
                             {{indent}}    {{ObservableNamespace}}.ObservableState.Subscribe(ref @observableState, property, observer);
                             {{indent}}}

                             {{indent}}/// <inheritdoc />
                             {{indent}}public void Unsubscribe({{ObservableNamespace}}.PropertyID property, {{ObservableNamespace}}.IObserver observer)
                             {{indent}}{
                             {{indent}}    {{ObservableNamespace}}.ObservableState.Unsubscribe(ref @observableState, property, observer);
                             {{indent}}}

                             {{indent}}/// <summary>
                             {{indent}}///     Notifies observers that an observable property has changed.
                             {{indent}}/// </summary>
                             {{indent}}/// <param name="propertyID">The property identifier.</param>
                             {{indent}}{{helperAccessibility}} void NotifyProperty({{ObservableNamespace}}.PropertyID propertyID)
                             {{indent}}{
                             {{indent}}    @observableState?.Notify(this, propertyID);
                             {{indent}}}
                             """);
    }

    private readonly record struct ClassModel(
        ContainingType Type,
        String Namespace,
        String DeclaringType,
        Boolean ImplementsObservable,
        Boolean IsSealed,
        EquatableArray<PropertyModel> Properties);

    private readonly record struct PropertyModel(
        String Name,
        String Identifier,
        String Type,
        String Modifiers,
        String GetAccessibility,
        String SetAccessibility,
        Boolean IsInit);
}
