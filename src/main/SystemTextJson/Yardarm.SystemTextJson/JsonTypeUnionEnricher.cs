using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Yardarm.Enrichment;
using Yardarm.Generation;
using Yardarm.SystemTextJson.Helpers;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.SystemTextJson;

/// <summary>
/// Adds a JSON converter to unions of simple types.
/// </summary>
/// <param name="jsonSerializationNamespace">Names of the JSON serialization types.</param>
public sealed class JsonTypeUnionEnricher(
    IJsonSerializationNamespace jsonSerializationNamespace)
    : IOpenApiSyntaxNodeEnricher<UnionDeclarationSyntax, IOpenApiSchema>
{
    /// <inheritdoc />
    public UnionDeclarationSyntax Enrich(UnionDeclarationSyntax target,
        OpenApiEnrichmentContext<IOpenApiSchema> context) =>
        target.IsTypeUnion()
            ? AddJsonConverter(target)
            : target;

    private UnionDeclarationSyntax AddJsonConverter(UnionDeclarationSyntax target)
    {
        IdentifierNameSyntax unionName = IdentifierName(target.Identifier);

        // The generator nests a struct which lists the cases inside the union
        StructDeclarationSyntax casesStruct = target.Members.OfType<StructDeclarationSyntax>().Single();

        TypeSyntax converterType = jsonSerializationNamespace.JsonTypeUnionConverterName(unionName,
            QualifiedName(unionName, IdentifierName(casesStruct.Identifier)));

        return target.AddAttributeLists(
            AttributeList(SingletonSeparatedList(Attribute(SystemTextJsonTypes.Serialization.JsonConverterAttributeName,
                AttributeArgumentList(
                    SingletonSeparatedList(AttributeArgument(TypeOfExpression(converterType)))))))
                .WithTrailingTrivia(ElasticCarriageReturnLineFeed));
    }
}
