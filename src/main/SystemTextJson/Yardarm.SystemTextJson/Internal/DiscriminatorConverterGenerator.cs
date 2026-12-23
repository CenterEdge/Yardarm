using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Yardarm.Generation;
using Yardarm.Generation.Operation;
using Yardarm.Names;
using Yardarm.Spec;

namespace Yardarm.SystemTextJson.Internal;

internal class DiscriminatorConverterGenerator(
    OpenApiDocument document,
    [FromKeyedServices(DiscriminatorConverterTypeGenerator.GeneratorCategory)] ITypeGeneratorRegistry<IOpenApiSchema> converterTypeGeneratorRegistry,
    ITypeGeneratorRegistry<IOpenApiSchema> schemaTypeGeneratorRegistry,
    IOperationNameProvider operationNameProvider) : ISyntaxTreeGenerator
{
    public IEnumerable<SyntaxTree> Generate()
    {
        var schemas = document
            .GetAllSchemasExcludingOperationsWithoutNames(operationNameProvider)
            .UnwrapUnderlyingNullableSchemas()
            .Where(schema => schema.Element is not IOpenApiReferenceHolder
                && SchemaHelper.IsPolymorphic(schema.Element)
                // Schemas generated as unions have their own converters
                && schemaTypeGeneratorRegistry.Get(schema).TypeInfo.Kind != NameKind.Struct);

        foreach (var schema in schemas)
        {
            var converterGenerator = converterTypeGeneratorRegistry.Get(schema);

            var syntaxTree = converterGenerator.GenerateSyntaxTree();
            if (syntaxTree != null)
            {
                yield return syntaxTree;
            }
        }
    }
}
