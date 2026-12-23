using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Yardarm.Spec;

namespace Yardarm.Generation.Schema;

public class DefaultSchemaGeneratorFactory(GenerationContext context) : ITypeGeneratorFactory<IOpenApiSchema>
{
    public virtual int Priority => 1000;

    private ObjectFactory<ExternallyDiscriminatedUnionSchemaGenerator> ExternallyDiscriminatedUnionFactory => field ??=
        ActivatorUtilities.CreateFactory<ExternallyDiscriminatedUnionSchemaGenerator>([ typeof(ILocatedOpenApiElement<IOpenApiSchema>), typeof(GenerationContext), typeof(ITypeGenerator) ]);

    private ObjectFactory<TypeUnionSchemaGenerator> TypeUnionFactory => field ??=
        ActivatorUtilities.CreateFactory<TypeUnionSchemaGenerator>([typeof(ILocatedOpenApiElement<IOpenApiSchema>), typeof(GenerationContext), typeof(ITypeGenerator)]);

    private ObjectFactory<EnumSchemaGenerator> EnumFactory => field ??=
        ActivatorUtilities.CreateFactory<EnumSchemaGenerator>([typeof(ILocatedOpenApiElement<IOpenApiSchema>), typeof(GenerationContext), typeof(ITypeGenerator)]);

    private ObjectFactory<ExtensibleEnumSchemaGenerator> ExtensibleEnumFactory => field ??=
        ActivatorUtilities.CreateFactory<ExtensibleEnumSchemaGenerator>([typeof(ILocatedOpenApiElement<IOpenApiSchema>), typeof(ITypeGenerator), typeof(List<string>)]);

    public virtual ITypeGenerator Create(ILocatedOpenApiElement<IOpenApiSchema> element, ITypeGenerator? parent)
    {
        if (context.Options.ExternallyDiscriminatedUnions
            && ExternallyDiscriminatedUnionSchemaGenerator.IsEligible(element, context.TypeGeneratorRegistry))
        {
            return GetExternallyDiscriminatedUnionGenerator(element, parent);
        }

        if (TypeUnionSchemaGenerator.TryGetReferencedTypeUnion(element.Element, context, out IOpenApiSchema? reference))
        {
            // The referenced union is generated independently
            return new TypeInfoAliasGenerator(
                context.TypeGeneratorRegistry.Get(reference.CreateRoot(reference.GetReferenceId()!)), parent);
        }

        if (TypeUnionSchemaGenerator.IsTypeUnion(element.Element, context))
        {
            return GetTypeUnionGenerator(element, parent);
        }

        if (element.Element.AllOf is { Count: > 0 })
        {
            return new AllOfSchemaGenerator(element, context, parent);
        }

        if (element.Element.OneOf is { Count: > 0 })
        {
            return new OneOfSchemaGenerator(element, context, parent);
        }

        return element.Element switch
        {
            _ when element.Element.IsType(JsonSchemaType.Object)
                   && element.Element.AllowsUndeclaredProperties
                   && (element.Element.Properties is null or { Count: 0 })
                   && (element.Element.AnyOf is null or { Count: 0 }) => GetDictionaryGenerator(element, parent),
            _ when element.Element.IsType(JsonSchemaType.Object) => GetObjectGenerator(element, parent),
            _ when element.Element.IsType(JsonSchemaType.String) => GetStringGenerator(element, parent),
            _ when element.Element.IsType(JsonSchemaType.Number) || element.Element.IsType(JsonSchemaType.Integer) => GetNumberGenerator(element, parent),
            _ when element.Element.IsType(JsonSchemaType.Boolean) => GetBooleanGenerator(element),
            _ when element.Element.IsType(JsonSchemaType.Array) => GetArrayGenerator(element, parent),
            // Raw binary in OpenAPI 3.1 has no type
            _ when element.Element.GetBinaryContentKind() == BinaryContentKind.Binary => GetStringGenerator(element, parent),
            _ => new DynamicSchemaGenerator(element, context, parent)
        };
    }

    protected virtual ITypeGenerator GetArrayGenerator(ILocatedOpenApiElement<IOpenApiSchema> element, ITypeGenerator? parent) =>
        new ArraySchemaGenerator(element, context, parent);

    protected virtual ITypeGenerator GetBooleanGenerator(ILocatedOpenApiElement<IOpenApiSchema> element) =>
        BooleanSchemaGenerator.Instance;

    protected virtual ITypeGenerator GetNumberGenerator(ILocatedOpenApiElement<IOpenApiSchema> element, ITypeGenerator? parent) =>
        new NumberSchemaGenerator(element, context, parent);

    protected virtual ITypeGenerator GetObjectGenerator(ILocatedOpenApiElement<IOpenApiSchema> element, ITypeGenerator? parent) =>
        new ObjectSchemaGenerator(element, context, parent);

    protected virtual ITypeGenerator GetExternallyDiscriminatedUnionGenerator(ILocatedOpenApiElement<IOpenApiSchema> element, ITypeGenerator? parent) =>
        ExternallyDiscriminatedUnionFactory(context.GenerationServices, [element, context, parent]);

    protected virtual ITypeGenerator GetTypeUnionGenerator(ILocatedOpenApiElement<IOpenApiSchema> element, ITypeGenerator? parent) =>
        TypeUnionFactory(context.GenerationServices, [element, context, parent]);

    protected virtual ITypeGenerator GetStringGenerator(ILocatedOpenApiElement<IOpenApiSchema> element, ITypeGenerator? parent)
    {
        if (element.Element.Enum is { Count: > 0 })
        {
            return EnumFactory(context.GenerationServices, [element, context, parent]);
        }

        List<string> values = GetExtensibleEnumValues(element.Element);
        if (values.Count > 0)
        {
            return ExtensibleEnumFactory.Invoke(context.GenerationServices, [element, parent, values]);
        }

        return new StringSchemaGenerator(element, context, parent);
    }

    /// <summary>
    /// Gets the string values of the <c>x-extensible-enum</c> extension. A string schema is generated as an
    /// extensible enum only if there is at least one value.
    /// </summary>
    internal static List<string> GetExtensibleEnumValues(IOpenApiSchema schema)
    {
        List<string> values = [];

        if (schema.Extensions?.TryGetValue("x-extensible-enum", out IOpenApiExtension? extension) == true
            && extension is JsonNodeExtension { Node: JsonArray { Count: > 0 } array })
        {
            foreach (JsonValue value in array.OfType<JsonValue>())
            {
                if (value.TryGetValue<string>(out var stringValue) && stringValue is not null)
                {
                    values.Add(stringValue);
                }
            }
        }

        return values;
    }

    protected virtual ITypeGenerator GetDictionaryGenerator(ILocatedOpenApiElement<IOpenApiSchema> element, ITypeGenerator? parent) =>
        new DictionarySchemaGenerator(element, context, parent);
}
