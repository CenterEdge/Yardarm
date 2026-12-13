using System;
using Microsoft.OpenApi;

namespace Yardarm.Spec;

/// <summary>
/// Extension methods for working with the JSON Schema <c>contentEncoding</c> and <c>contentMediaType</c>
/// keywords on IOpenApiSchema.
/// </summary>
internal static class OpenApiSchemaContentExtensions
{
    extension(IOpenApiSchema schema)
    {
        /// <summary>
        /// Gets the JSON Schema <c>contentEncoding</c> keyword, if any.
        /// </summary>
        public string? ContentEncoding => (schema as IOpenApiSchemaMissingProperties)?.ContentEncoding;

        /// <summary>
        /// Gets the JSON Schema <c>contentMediaType</c> keyword, if any.
        /// </summary>
        public string? ContentMediaType => (schema as IOpenApiSchemaMissingProperties)?.ContentMediaType;

        /// <summary>
        /// Gets how a schema represents binary content.
        /// </summary>
        /// <remarks>
        /// <para>For a <c>string</c> schema, in order of precedence:</para>
        /// <list type="number">
        /// <item><c>contentEncoding: base64</c> is <see cref="BinaryContentKind.Base64"/> and
        /// <c>contentEncoding: base64url</c> is <see cref="BinaryContentKind.Base64Url"/>, regardless of
        /// <c>format</c>. Other encodings are ignored.</item>
        /// <item>Legacy <c>format: byte</c> is <see cref="BinaryContentKind.Base64"/>.</item>
        /// <item>Legacy <c>format: binary</c> is <see cref="BinaryContentKind.Binary"/>.</item>
        /// </list>
        /// <para>
        /// A <c>string</c> with <c>contentMediaType</c> and no encoding is text, not binary. OpenAPI 3.1 describes
        /// raw binary as a schema with no <c>type</c>, no <c>contentEncoding</c> and optionally
        /// <c>contentMediaType</c>, which is <see cref="BinaryContentKind.Binary"/>.
        /// </para>
        /// </remarks>
        public BinaryContentKind GetBinaryContentKind()
        {
            if (schema.IsType(JsonSchemaType.String))
            {
                string? contentEncoding = schema.ContentEncoding;
                if (string.Equals(contentEncoding, "base64", StringComparison.OrdinalIgnoreCase))
                {
                    return BinaryContentKind.Base64;
                }

                if (string.Equals(contentEncoding, "base64url", StringComparison.OrdinalIgnoreCase))
                {
                    return BinaryContentKind.Base64Url;
                }

                return schema.Format switch
                {
                    "byte" => BinaryContentKind.Base64,
                    "binary" => BinaryContentKind.Binary,
                    _ => BinaryContentKind.None
                };
            }

            return IsRawBinary(schema) ? BinaryContentKind.Binary : BinaryContentKind.None;
        }
    }

    // Raw binary in OpenAPI 3.1 has no type. Require contentMediaType so that an empty schema, which allows
    // any JSON value, is not treated as binary.
    private static bool IsRawBinary(IOpenApiSchema schema) =>
        schema.Type is null
        && schema.ContentMediaType is not null
        && schema.ContentEncoding is null
        && schema.AllOf is null or { Count: 0 }
        && schema.AnyOf is null or { Count: 0 }
        && schema.OneOf is null or { Count: 0 }
        && schema.Properties is null or { Count: 0 };
}
