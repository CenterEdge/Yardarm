using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Newtonsoft.Json;
using Yardarm.Enrichment;
using Yardarm.Enrichment.Schema;
using Yardarm.Generation;
using Yardarm.Helpers;
using Yardarm.Spec;
using Yardarm.SystemTextJson.Helpers;
using Yardarm.SystemTextJson.Internal;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.SystemTextJson;

/// <summary>
/// Updates additional properties members with the <see cref="JsonExtensionDataAttribute" />.
/// </summary>
/// <remarks>
/// This enriches class declarations rather than compilation units. Compilation units are only annotated with the
/// element of their root type, so schemas nested within other types, such as inline request and response body
/// schemas, are not reachable from a compilation unit enricher.
/// </remarks>
public class JsonAdditionalPropertiesEnricher : IOpenApiSyntaxNodeEnricher<ClassDeclarationSyntax, IOpenApiSchema>
{
    public Type[] ExecuteAfter { get; } =
    [
        typeof(AdditionalPropertiesEnricher)
    ];

    public ClassDeclarationSyntax Enrich(ClassDeclarationSyntax target,
        OpenApiEnrichmentContext<IOpenApiSchema> context)
    {
        if (!context.LocatedElement.IsJsonSchema)
        {
            return target;
        }

        // Only direct members, nested schema classes are enriched separately
        var members = target.Members
            .OfType<PropertyDeclarationSyntax>()
            .Where(p => p.GetSpecialMemberAnnotation() == SpecialMembers.AdditionalProperties)
            .ToArray();

        if (members.Length == 0)
        {
            return target;
        }

        // A member that shadows an inherited dictionary with "new" exists only to give the dictionary a different
        // value type. This enricher rewrites every value type to object or object?, so the shadowing member adds no
        // type information. System.Text.Json also rejects more than one JsonExtensionData member in a class
        // hierarchy (SYSLIB1035), even when one hides the other. Remove it and keep the inherited dictionary as the
        // single extension data member. The inherited dictionary's nullability annotation applies to the derived
        // type as well.
        var shadowingMembers = members.Where(IsShadowing).ToArray();
        if (shadowingMembers.Length > 0)
        {
            target = target.RemoveNodes(shadowingMembers, SyntaxRemoveOptions.KeepNoTrivia)!;
            members = target.Members
                .OfType<PropertyDeclarationSyntax>()
                .Where(p => p.GetSpecialMemberAnnotation() == SpecialMembers.AdditionalProperties)
                .ToArray();
        }

        target = target.TrackNodes((IEnumerable<PropertyDeclarationSyntax>) members);

        return members.Aggregate(target,
            (current, member) => current.ReplaceNode(current.GetCurrentNode(member)!, AddAttribute(member)));
    }

    private static bool IsShadowing(PropertyDeclarationSyntax property) =>
        property.Modifiers.Any(SyntaxKind.NewKeyword);

    private static PropertyDeclarationSyntax AddAttribute(PropertyDeclarationSyntax property)
    {
        var dictionaryType = property.Type;

        if (dictionaryType is QualifiedNameSyntax qualifiedName)
        {
            dictionaryType = qualifiedName.Right;
        }

        if (dictionaryType is not GenericNameSyntax genericName || genericName.TypeArgumentList.Arguments.Count != 2)
        {
            // Don't mutate
            return property;
        }

        if (!SyntaxHelpers.IsObject(genericName.TypeArgumentList.Arguments[1], out var isNullable))
        {
            // System.Text.Json requires dictionary values be JsonElement or object, so replace the types with object.
            // We don't want to use JsonElement because it's very difficult to build those dynamically.
            // We could use JsonObject instead of a dictionary, but there is currently an issue in System.Text.Json which prevents this
            // https://github.com/dotnet/runtime/issues/60560

            TypeSyntax valueType = PredefinedType(Token(SyntaxKind.ObjectKeyword));
            if (isNullable)
            {
                valueType = NullableType(valueType);
            }

            var newDictionaryType = WellKnownTypes.System.Collections.Generic.DictionaryT.Name(
                genericName.TypeArgumentList.Arguments[0],
                valueType);

            var interfaceType = WellKnownTypes.System.Collections.Generic.IDictionaryT.Name(
                genericName.TypeArgumentList.Arguments[0],
                valueType);

            property = property
                .WithType(interfaceType)
                .WithInitializer(EqualsValueClause(ObjectCreationExpression(
                    newDictionaryType,
                    ArgumentList(),
                    null)))
                .WithSemicolonToken(Token(SyntaxKind.SemicolonToken));
        }

        return property
            // We must have a setter for JsonExtensionData to work with System.Text.Json
            .WithAccessorList(AccessorList(property.AccessorList!.Accessors.Add(
                AccessorDeclaration(
                    SyntaxKind.SetAccessorDeclaration,
                    default,
                    default,
                    Token(SyntaxKind.SetKeyword),
                    null,
                    null,
                    Token(SyntaxKind.SemicolonToken)))))
            // Add the JsonExtensionData attribute
            .AddAttributeLists(AttributeList(SingletonSeparatedList(
            Attribute(SystemTextJsonTypes.Serialization.JsonExtensionDataAttributeName)))
                .WithTrailingTrivia(ElasticCarriageReturnLineFeed));
    }
}
