using Microsoft.OpenApi;
using Yardarm.Spec;

namespace Yardarm.Serialization;

/// <summary>
/// Determines which <c>text/plain</c> body schemas can be read and written by the client <c>PlainTextSerializer</c>.
/// </summary>
internal static class PlainTextSchemaFilter
{
    /// <summary>
    /// Returns true for primitive schemas, including enums and <c>byte[]</c> values, and raw binary schemas. A missing
    /// schema, objects, arrays, compositions and date-only strings are not supported, so they fall back to untyped
    /// <c>HttpContent</c>.
    /// </summary>
    public static bool IsSupported(IOpenApiSchema? schema)
    {
        if (schema is null)
        {
            // With no schema there is no type to serialize, so leave the body as raw HttpContent
            return false;
        }

        if (schema.TryGetNullableUnderlyingSchema(out IOpenApiSchema? underlying))
        {
            schema = underlying;
        }

        if (schema.AllOf is { Count: > 0 } || schema.AnyOf is { Count: > 0 } || schema.OneOf is { Count: > 0 })
        {
            // Compositions generate classes, even when every subschema is a string, which can't be written as text
            return false;
        }

        if (schema.IsType(JsonSchemaType.String) && schema.Format is "date" or "full-date")
        {
            // A date may generate DateTime, which needs the schema format to be written as yyyy-MM-dd.
            // PlainTextSerializer doesn't receive the schema format, so it would send a full timestamp.
            return false;
        }

        return schema.IsPrimitive || schema.GetBinaryContentKind() == BinaryContentKind.Binary;
    }
}
