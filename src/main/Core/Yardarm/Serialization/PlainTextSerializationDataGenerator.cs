using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Yardarm.Helpers;
using Yardarm.Names;
using Yardarm.Spec;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.Serialization;

/// <summary>
/// Builds the <c>PlainTextSerializationData</c> which passes the schema format and content encoding of a
/// <c>text/plain</c> body to the client <c>PlainTextSerializer</c>, so values such as dates and base64url
/// <c>byte[]</c> are written and read the same as parameters.
/// </summary>
internal static class PlainTextSerializationDataGenerator
{
    /// <summary>
    /// Returns an expression creating the serialization data, or <c>null</c> if the media type isn't serialized by
    /// the <c>PlainTextSerializer</c> or its schema has neither a format nor a content encoding the client needs.
    /// </summary>
    public static ExpressionSyntax? Generate(ISerializerSelector serializerSelector,
        ISerializationNamespace serializationNamespace, ILocatedOpenApiElement<IOpenApiMediaType> mediaType)
    {
        if (serializerSelector.Select(mediaType) is not { Descriptor.SerializerType: { } serializerType }
            || !serializerType.IsEquivalentTo(serializationNamespace.PlainTextSerializer))
        {
            return null;
        }

        IOpenApiSchema? schema = mediaType.Element.Schema;
        if (schema is not null && schema.TryGetNullableUnderlyingSchema(out IOpenApiSchema? underlying))
        {
            schema = underlying;
        }

        string? format = string.IsNullOrEmpty(schema?.Format) ? null : schema!.Format;
        string? contentEncoding = LiteralSchemaFormatGenerator.GetContentEncoding(schema);
        if (format is null && contentEncoding is null)
        {
            return null;
        }

        // new PlainTextSerializationData { Format = "...", ContentEncoding = "..." }
        return ObjectCreationExpression(serializationNamespace.PlainTextSerializationData)
            .WithInitializer(InitializerExpression(
                SyntaxKind.ObjectInitializerExpression,
                SeparatedList<ExpressionSyntax>(
                [
                    .. CreateAssignment("Format", format),
                    .. CreateAssignment("ContentEncoding", contentEncoding)
                ])));
    }

    private static ExpressionSyntax[] CreateAssignment(string propertyName, string? value) =>
        value is null
            ? []
            :
            [
                AssignmentExpression(
                    SyntaxKind.SimpleAssignmentExpression,
                    IdentifierName(propertyName),
                    SyntaxHelpers.StringLiteral(value))
            ];
}
