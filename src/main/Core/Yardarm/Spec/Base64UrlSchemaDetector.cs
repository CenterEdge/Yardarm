using Microsoft.OpenApi;
using Yardarm.Generation.Schema;

namespace Yardarm.Spec;

/// <summary>
/// Detects schemas generated as <c>byte[]</c> values encoded as base64url.
/// </summary>
public static class Base64UrlSchemaDetector
{
    /// <summary>
    /// Returns true if the schema is generated as a <c>byte[]</c> encoded as base64url. Enums with
    /// <c>contentEncoding: base64url</c> are generated as enum types, so they are excluded. A nullable <c>oneOf</c>
    /// wrapper is generated as its non-null alternative, so that alternative is checked.
    /// </summary>
    public static bool IsBase64UrlByteArray(IOpenApiSchema schema)
    {
        if (schema.TryGetNullableUnderlyingSchema(out IOpenApiSchema? underlyingSchema))
        {
            schema = underlyingSchema;
        }

        return schema.GetBinaryContentKind() == BinaryContentKind.Base64Url
            && schema.Enum is null or { Count: 0 }
            && DefaultSchemaGeneratorFactory.GetExtensibleEnumValues(schema).Count == 0;
    }
}
