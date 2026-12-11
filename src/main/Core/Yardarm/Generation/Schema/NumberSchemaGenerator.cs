using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Yardarm.Names;
using Yardarm.Spec;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.Generation.Schema
{
    public class NumberSchemaGenerator(
        ILocatedOpenApiElement<IOpenApiSchema> schemaElement,
        GenerationContext context,
        ITypeGenerator? parent)
        : TypeGeneratorBase<IOpenApiSchema>(schemaElement, context, parent)
    {
        private static YardarmTypeInfo? s_integer;
        private static YardarmTypeInfo Integer => s_integer ??= new YardarmTypeInfo(
            PredefinedType(Token(SyntaxKind.IntKeyword)), NameKind.Struct, isGenerated: false);

        private static YardarmTypeInfo? s_long;
        private static YardarmTypeInfo Long => s_long ??= new YardarmTypeInfo(
            PredefinedType(Token(SyntaxKind.LongKeyword)), NameKind.Struct, isGenerated: false);

        private static YardarmTypeInfo? s_uint;
        private static YardarmTypeInfo UInt => s_uint ??= new YardarmTypeInfo(
            PredefinedType(Token(SyntaxKind.UIntKeyword)), NameKind.Struct, isGenerated: false);

        private static YardarmTypeInfo? s_ulong;
        private static YardarmTypeInfo ULong => s_ulong ??= new YardarmTypeInfo(
            PredefinedType(Token(SyntaxKind.ULongKeyword)), NameKind.Struct, isGenerated: false);

        private static YardarmTypeInfo? s_short;
        private static YardarmTypeInfo Short => s_short ??= new YardarmTypeInfo(
            PredefinedType(Token(SyntaxKind.ShortKeyword)), NameKind.Struct, isGenerated: false);

        private static YardarmTypeInfo? s_ushort;
        private static YardarmTypeInfo UShort => s_ushort ??= new YardarmTypeInfo(
            PredefinedType(Token(SyntaxKind.UShortKeyword)), NameKind.Struct, isGenerated: false);

        private static YardarmTypeInfo? s_byte;
        private static YardarmTypeInfo Byte => s_byte ??= new YardarmTypeInfo(
            PredefinedType(Token(SyntaxKind.ByteKeyword)), NameKind.Struct, isGenerated: false);

        private static YardarmTypeInfo? s_sbyte;
        private static YardarmTypeInfo SByte => s_sbyte ??= new YardarmTypeInfo(
            PredefinedType(Token(SyntaxKind.SByteKeyword)), NameKind.Struct, isGenerated: false);

        private static YardarmTypeInfo? s_decimal;
        private static YardarmTypeInfo Decimal => s_decimal ??= new YardarmTypeInfo(
            PredefinedType(Token(SyntaxKind.DecimalKeyword)), NameKind.Struct, isGenerated: false);

        private static YardarmTypeInfo? s_float;
        private static YardarmTypeInfo Float => s_float ??= new YardarmTypeInfo(
            PredefinedType(Token(SyntaxKind.FloatKeyword)), NameKind.Struct, isGenerated: false);

        private static YardarmTypeInfo? s_double;
        private static YardarmTypeInfo Double => s_double ??= new YardarmTypeInfo(
            PredefinedType(Token(SyntaxKind.DoubleKeyword)), NameKind.Struct, isGenerated: false);

        public override QualifiedNameSyntax? GetTypeName() => null;

        protected override YardarmTypeInfo CreateTypeInfo() =>
            Element.Element.Format switch
            {
                "int32" or "integer" or "int" => Integer,
                "int64" => Long,
                // int8, uint8, int16 and uint16 are in the OpenAPI Format Registry. uint32 and uint64 are not,
                // but Microsoft.AspNetCore.OpenApi writes them for uint and ulong members. They apply only to
                // integer schemas, so number schemas with these formats keep generating double.
                "uint32" when Element.Element.IsType(JsonSchemaType.Integer) => UInt,
                "uint64" when Element.Element.IsType(JsonSchemaType.Integer) => ULong,
                "int16" when Element.Element.IsType(JsonSchemaType.Integer) => Short,
                "uint16" when Element.Element.IsType(JsonSchemaType.Integer) => UShort,
                "uint8" when Element.Element.IsType(JsonSchemaType.Integer) => Byte,
                "int8" when Element.Element.IsType(JsonSchemaType.Integer) => SByte,
                "byte" => Byte,
                "decimal" when Element.Element.IsType(JsonSchemaType.Number) => Decimal,
                "float" when Element.Element.IsType(JsonSchemaType.Number) => Float,
                _ when Element.Element.IsType(JsonSchemaType.Integer) => Long,
                _ when Element.Element.IsType(JsonSchemaType.Number) => Double,
                _ => DynamicSchemaGenerator.DynamicObjectTypeInfo
            };

        public override SyntaxTree? GenerateSyntaxTree() => null;

        public override IEnumerable<MemberDeclarationSyntax> Generate() => [];
    }
}
