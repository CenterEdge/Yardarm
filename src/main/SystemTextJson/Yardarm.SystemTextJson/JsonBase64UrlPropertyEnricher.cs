using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Yardarm.Enrichment;
using Yardarm.Spec;
using Yardarm.SystemTextJson.Helpers;
using Yardarm.SystemTextJson.Internal;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.SystemTextJson;

/// <summary>
/// Applies <c>JsonBase64UrlConverter</c> to <c>byte[]</c> properties whose schema uses <c>contentEncoding: base64url</c>,
/// since the default <c>byte[]</c> handling uses standard base64.
/// </summary>
public class JsonBase64UrlPropertyEnricher : IOpenApiSyntaxNodeEnricher<PropertyDeclarationSyntax, IOpenApiSchema>
{
    private readonly IOpenApiElementRegistry _elementRegistry;
    private readonly IJsonSerializationNamespace _serializationNamespace;

    public JsonBase64UrlPropertyEnricher(IOpenApiElementRegistry elementRegistry, IJsonSerializationNamespace serializationNamespace)
    {
        ArgumentNullException.ThrowIfNull(elementRegistry);
        ArgumentNullException.ThrowIfNull(serializationNamespace);

        _elementRegistry = elementRegistry;
        _serializationNamespace = serializationNamespace;
    }

    public PropertyDeclarationSyntax Enrich(PropertyDeclarationSyntax syntax, OpenApiEnrichmentContext<IOpenApiSchema> context)
    {
        if (!Base64UrlSchemaDetector.IsBase64UrlByteArray(context.Element))
        {
            return syntax;
        }

        if (!context.LocatedElement.IsJsonSchema)
        {
            // Don't enrich non-JSON schemas
            return syntax;
        }

        if (syntax.Parent?.GetElementAnnotation<IOpenApiSchema>(_elementRegistry) is null)
        {
            // We don't need to apply this to properties of request classes, only schemas
            return syntax;
        }

        var model = context.Compilation.GetSemanticModel(context.SyntaxTree);
        if (!IsByteArray(model.GetTypeInfo(syntax.Type).Type))
        {
            // Don't apply if some other process has changed the type to something other than byte[]
            return syntax;
        }

        return syntax
            .AddAttributeLists(AttributeList(SingletonSeparatedList(
                Attribute(SystemTextJsonTypes.Serialization.JsonConverterAttributeName,
                    AttributeArgumentList(SingletonSeparatedList(AttributeArgument(
                        TypeOfExpression(_serializationNamespace.JsonBase64UrlConverter))))))))
            .WithTrailingTrivia(ElasticCarriageReturnLineFeed);
    }

    private static bool IsByteArray(ITypeSymbol? type) =>
        type is IArrayTypeSymbol { Rank: 1, ElementType.SpecialType: SpecialType.System_Byte };
}
