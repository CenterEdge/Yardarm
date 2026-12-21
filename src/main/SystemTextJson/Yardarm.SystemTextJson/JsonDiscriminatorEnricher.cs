using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Yardarm.Enrichment;
using Yardarm.Generation;
using Yardarm.SystemTextJson.Helpers;
using Yardarm.SystemTextJson.Internal;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.SystemTextJson;

public class JsonDiscriminatorEnricher : IOpenApiSyntaxNodeEnricher<InterfaceDeclarationSyntax, IOpenApiSchema>,
    IOpenApiSyntaxNodeEnricher<ClassDeclarationSyntax, IOpenApiSchema>
{
    protected GenerationContext GenerationContext { get; }
    protected ITypeGeneratorRegistry<IOpenApiSchema> TypeGeneratorRegistry { get; }

    public JsonDiscriminatorEnricher(GenerationContext generationContext,
        [FromKeyedServices(DiscriminatorConverterTypeGenerator.GeneratorCategory)] ITypeGeneratorRegistry<IOpenApiSchema> typeGeneratorRegistry)
    {
        ArgumentNullException.ThrowIfNull(generationContext);
        ArgumentNullException.ThrowIfNull(typeGeneratorRegistry);

        GenerationContext = generationContext;
        TypeGeneratorRegistry = typeGeneratorRegistry;
    }

    // Both implemented interfaces enrich IOpenApiSchema, so resolve the ambiguous default implementation.
    IReadOnlyList<Type> IOpenApiSyntaxNodeEnricher.ElementTypes { get; } = [typeof(IOpenApiSchema)];

    public InterfaceDeclarationSyntax Enrich(InterfaceDeclarationSyntax target,
        OpenApiEnrichmentContext<IOpenApiSchema> context) =>
        SchemaHelper.IsPolymorphic(context.Element) && context.LocatedElement.IsJsonSchema
            ? (InterfaceDeclarationSyntax) AddJsonConverter(target, context)
            : target;

    public ClassDeclarationSyntax Enrich(ClassDeclarationSyntax target,
        OpenApiEnrichmentContext<IOpenApiSchema> context) =>
        SchemaHelper.IsPolymorphic(context.Element) && context.LocatedElement.IsJsonSchema
            ? (ClassDeclarationSyntax) AddJsonConverter(target, context)
            : target;

    protected virtual TypeDeclarationSyntax AddJsonConverter(TypeDeclarationSyntax target,
        OpenApiEnrichmentContext<IOpenApiSchema> context)
    {
        var converter = TypeGeneratorRegistry.Get(context.LocatedElement);

        var attributes = new List<AttributeListSyntax>
        {
            AttributeList(SingletonSeparatedList(Attribute(SystemTextJsonTypes.Serialization.JsonConverterAttributeName,
                AttributeArgumentList(
                    SingletonSeparatedList(AttributeArgument(TypeOfExpression(converter.TypeInfo.Name)))))))
                .WithTrailingTrivia(ElasticCarriageReturnLineFeed),
            AttributeList(SingletonSeparatedList(Attribute(SystemTextJsonTypes.Serialization.JsonPolymorphicAttributeName)))
                .WithTrailingTrivia(ElasticCarriageReturnLineFeed)
        };

        // Add JsonDerivedType attributes. This ensures that anytime this type is included on a JsonSerializerContext
        // all of the derived types are also included. This, in turn, allows the JsonConverter to serialize the
        // derived types.
        foreach (var (_, derivedType) in SchemaHelper.GetDiscriminatorMappings(GenerationContext, context.LocatedElement))
        {
            attributes.Add(AttributeList(SingletonSeparatedList(
                    Attribute(SystemTextJsonTypes.Serialization.JsonDerivedTypeAttributeName,
                        AttributeArgumentList(SeparatedList(
                        [
                            AttributeArgument(TypeOfExpression(derivedType))
                        ])))))
                .WithTrailingTrivia(ElasticCarriageReturnLineFeed));
        }

        return target.AddAttributeLists([.. attributes]);
    }
}
