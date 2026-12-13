using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Yardarm.Helpers;
using Yardarm.Names;
using Yardarm.Spec;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.Generation.Schema;

public class StringSchemaGenerator(
    ILocatedOpenApiElement<IOpenApiSchema> schemaElement,
    GenerationContext context,
    ITypeGenerator? parent)
    : TypeGeneratorBase<IOpenApiSchema>(schemaElement, context, parent)
{
    private static YardarmTypeInfo? s_string;
    private static YardarmTypeInfo String => s_string ??= new YardarmTypeInfo(
        PredefinedType(Token(SyntaxKind.StringKeyword)), isGenerated: false);

    private static YardarmTypeInfo? s_dateOnly;
    private static YardarmTypeInfo DateOnly => s_dateOnly ??= new YardarmTypeInfo(
        QualifiedName(IdentifierName("System"), IdentifierName("DateOnly")), isGenerated: false);

    private static YardarmTypeInfo? s_dateTime;
    private static YardarmTypeInfo DateTime => s_dateTime ??= new YardarmTypeInfo(
        QualifiedName(IdentifierName("System"), IdentifierName("DateTime")), isGenerated: false);

    private static YardarmTypeInfo? s_dateTimeOffset;
    private static YardarmTypeInfo DateTimeOffset => s_dateTimeOffset ??= new YardarmTypeInfo(
        QualifiedName(IdentifierName("System"), IdentifierName("DateTimeOffset")), isGenerated: false);

    private static YardarmTypeInfo? s_timeOnly;
    private static YardarmTypeInfo TimeOnly => s_timeOnly ??= new YardarmTypeInfo(
        QualifiedName(IdentifierName("System"), IdentifierName("TimeOnly")), isGenerated: false);

    private static YardarmTypeInfo? s_timeSpan;
    private static YardarmTypeInfo TimeSpan => s_timeSpan ??= new YardarmTypeInfo(
        QualifiedName(IdentifierName("System"), IdentifierName("TimeSpan")), isGenerated: false);

    private static YardarmTypeInfo? s_guid;
    private static YardarmTypeInfo Guid => s_guid ??= new YardarmTypeInfo(
        QualifiedName(IdentifierName("System"), IdentifierName("Guid")), isGenerated: false);

    private static YardarmTypeInfo? s_uri;
    private static YardarmTypeInfo Uri => s_uri ??= new YardarmTypeInfo(
        QualifiedName(IdentifierName("System"), IdentifierName("Uri")), isGenerated: false);

    private static YardarmTypeInfo? s_byteArray;
    private static YardarmTypeInfo ByteArray => s_byteArray ??= new YardarmTypeInfo(
        ArrayType(PredefinedType(Token(SyntaxKind.ByteKeyword)),
            SingletonList(ArrayRankSpecifier(
                SingletonSeparatedList<ExpressionSyntax>(OmittedArraySizeExpression())))),
        isGenerated: false);

    private static YardarmTypeInfo? s_binary;
    private static YardarmTypeInfo Binary => s_binary ??= new YardarmTypeInfo(
        WellKnownTypes.System.IO.Stream.Name, isGenerated: false);

    public override QualifiedNameSyntax? GetTypeName() => null;

    protected override YardarmTypeInfo CreateTypeInfo() =>
        Element.Element.GetBinaryContentKind() switch
        {
            BinaryContentKind.Base64 => ByteArray,
            BinaryContentKind.Binary => Binary,
            // The default JSON byte[] converters use standard base64, not the URL-safe alphabet.
            // https://github.com/CenterEdge/Yardarm/issues/401
            BinaryContentKind.Base64Url => String,
            _ => Element.Element.Format switch
            {
                "date" or "full-date" => Context.Options.LegacyDateTimeHandling ? DateTime : DateOnly,
                "partial-time" => Context.Options.LegacyDateTimeHandling ? TimeSpan : TimeOnly,
                "date-span" => TimeSpan,
                "date-time" => DateTimeOffset,
                "uuid" => Guid,
                "uri" => Uri,
                _ => String
            }
        };

    public override SyntaxTree? GenerateSyntaxTree() => null;

    public override IEnumerable<MemberDeclarationSyntax> Generate() => [];
}
