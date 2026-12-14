using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Yardarm.Helpers;
using Yardarm.Names;
using Yardarm.Spec;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.Serialization;

/// <summary>
/// Builds the <c>PlainTextSerializationData</c> which passes the schema format of a <c>text/plain</c> body to the
/// client <c>PlainTextSerializer</c>, so values such as dates are written and read the same as parameters.
/// </summary>
internal static class PlainTextSerializationDataGenerator
{
    /// <summary>
    /// Returns an expression creating the serialization data, or <c>null</c> if the media type isn't serialized by
    /// the <c>PlainTextSerializer</c> or its schema has no format.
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

        if (string.IsNullOrEmpty(schema?.Format))
        {
            return null;
        }

        // new PlainTextSerializationData { Format = "..." }
        return ObjectCreationExpression(serializationNamespace.PlainTextSerializationData)
            .WithInitializer(InitializerExpression(
                SyntaxKind.ObjectInitializerExpression,
                SingletonSeparatedList<ExpressionSyntax>(AssignmentExpression(
                    SyntaxKind.SimpleAssignmentExpression,
                    IdentifierName("Format"),
                    SyntaxHelpers.StringLiteral(schema.Format)))));
    }
}
