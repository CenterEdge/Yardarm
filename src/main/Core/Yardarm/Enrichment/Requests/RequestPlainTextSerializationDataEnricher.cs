using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Yardarm.Generation;
using Yardarm.Generation.MediaType;
using Yardarm.Generation.Request;
using Yardarm.Names;
using Yardarm.Serialization;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.Enrichment.Requests;

/// <summary>
/// Sets the <c>SerializationData</c> of a <c>text/plain</c> request class to pass the schema format, such as
/// <c>date</c>, to the <c>PlainTextSerializer</c>.
/// </summary>
public class RequestPlainTextSerializationDataEnricher : IOpenApiSyntaxNodeEnricher<ClassDeclarationSyntax, IOpenApiMediaType>
{
    private readonly ISerializerSelector _serializerSelector;
    private readonly ISerializationNamespace _serializationNamespace;

    public RequestPlainTextSerializationDataEnricher(ISerializerSelector serializerSelector,
        ISerializationNamespace serializationNamespace)
    {
        ArgumentNullException.ThrowIfNull(serializerSelector);
        ArgumentNullException.ThrowIfNull(serializationNamespace);

        _serializerSelector = serializerSelector;
        _serializationNamespace = serializationNamespace;
    }

    public ClassDeclarationSyntax Enrich(ClassDeclarationSyntax target,
        OpenApiEnrichmentContext<IOpenApiMediaType> context)
    {
        if (target.GetGeneratorAnnotation() != typeof(RequestMediaTypeGenerator))
        {
            return target;
        }

        ExpressionSyntax? serializationData = PlainTextSerializationDataGenerator.Generate(
            _serializerSelector, _serializationNamespace, context.LocatedElement);
        if (serializationData is null)
        {
            return target;
        }

        PropertyDeclarationSyntax? serializationDataProperty = target.Members
            .OfType<PropertyDeclarationSyntax>()
            .FirstOrDefault(p =>
                p.Identifier.ValueText == SerializationDataPropertyGenerator.SerializationDataPropertyName);
        if (serializationDataProperty is null)
        {
            return target;
        }

        // Replace the arrow function with a get accessor and an initializer, so the data is created once
        PropertyDeclarationSyntax newProperty = serializationDataProperty
            .WithExpressionBody(null)
            .WithAccessorList(AccessorList(SingletonList(
                AccessorDeclaration(SyntaxKind.GetAccessorDeclaration)
                    .WithSemicolonToken(Token(SyntaxKind.SemicolonToken)))))
            .WithInitializer(EqualsValueClause(serializationData))
            .WithSemicolonToken(Token(SyntaxKind.SemicolonToken));

        return target.ReplaceNode(serializationDataProperty, newProperty);
    }
}
