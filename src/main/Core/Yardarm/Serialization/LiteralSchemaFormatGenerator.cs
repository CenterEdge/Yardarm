using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Yardarm.Helpers;
using Yardarm.Names;
using Yardarm.Spec;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.Serialization;

/// <summary>
/// Builds the <c>LiteralSchemaFormat</c> argument passed to the client <c>LiteralSerializer</c> and the helpers built
/// on it, carrying the schema <c>format</c> and <c>contentEncoding</c>.
/// </summary>
/// <remarks>
/// A string converts implicitly to <c>LiteralSchemaFormat</c>, so a schema with no content encoding generates only a
/// string literal, the same as before content encodings were supported.
/// </remarks>
internal static class LiteralSchemaFormatGenerator
{
    /// <summary>
    /// The <c>contentEncoding</c> passed to the client for <c>byte[]</c> values encoded as base64url.
    /// </summary>
    public const string Base64UrlContentEncoding = "base64url";

    /// <summary>
    /// Gets the content encoding to pass to the client for values of this schema, or <c>null</c> if the client needs
    /// none. Only <c>byte[]</c> values from <c>contentEncoding: base64url</c> need one: standard base64 is the
    /// default for <c>byte[]</c>, and other encodings aren't generated as <c>byte[]</c>.
    /// </summary>
    public static string? GetContentEncoding(IOpenApiSchema? schema) =>
        schema is not null && Base64UrlSchemaDetector.IsBase64UrlByteArray(schema)
            ? Base64UrlContentEncoding
            : null;

    /// <summary>
    /// Generates the <c>LiteralSchemaFormat</c> for values of this schema.
    /// </summary>
    public static ExpressionSyntax Generate(ISerializationNamespace serializationNamespace, IOpenApiSchema? schema) =>
        Generate(serializationNamespace, schema?.Format, GetContentEncoding(schema));

    /// <summary>
    /// Generates a <c>LiteralSchemaFormat</c>: a string literal if there is no content encoding, otherwise
    /// <c>new LiteralSchemaFormat(format, contentEncoding)</c>.
    /// </summary>
    public static ExpressionSyntax Generate(ISerializationNamespace serializationNamespace, string? format,
        string? contentEncoding) =>
        contentEncoding is null
            ? SyntaxHelpers.StringLiteral(format)
            : ObjectCreationExpression(serializationNamespace.LiteralSchemaFormat)
                .WithArgumentList(ArgumentList(SeparatedList(
                [
                    Argument(SyntaxHelpers.StringLiteral(format)),
                    Argument(SyntaxHelpers.StringLiteral(contentEncoding))
                ])));
}
