using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Yardarm.Helpers;
using Yardarm.Names;
using Yardarm.Spec;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.Generation.Schema;

/// <summary>
/// Generates a C# union for a schema which allows more than one primitive type, either as a <c>oneOf</c> or as an
/// array of types.
/// </summary>
/// <remarks>
/// For example, <code>{"oneOf":[{"type":"string","format":"uuid"},{"type":"integer"}]}</code> is generated as
/// <code>public union PetId(System.Guid, long)</code>
/// </remarks>
internal class TypeUnionSchemaGenerator(
    ILocatedOpenApiElement<IOpenApiSchema> schemaElement,
    GenerationContext context,
    ITypeGenerator? parent,
    ISerializationNamespace serializationNamespace)
    : SchemaGeneratorBase(schemaElement, context, parent)
{
    /// <summary>
    /// Name of the nested struct which lists the union cases for the converters. The leading underscores avoid a conflict
    /// with the name of the union.
    /// </summary>
    public const string UnionCasesName = "__UnionCases";

    private const string FactoryParameterName = "value";

    // Order of JsonSchemaType flags, since an array of types is parsed to flags and loses its original order
    private static readonly JsonSchemaType[] s_primitiveTypes =
    [
        JsonSchemaType.String,
        JsonSchemaType.Integer,
        JsonSchemaType.Number,
        JsonSchemaType.Boolean
    ];

    protected override NameKind NameKind => NameKind.Struct;

    /// <summary>
    /// Returns true if the given schema is generated as a type union.
    /// </summary>
    /// <remarks>
    /// To be eligible, every alternative other than null must be a primitive with a distinct C# type. Alternatives may be
    /// references to component schemas, including enums. Alternatives which require generating a nested type, such as
    /// inline enums, and binary content are not supported.
    /// </remarks>
    public static bool IsTypeUnion(IOpenApiSchema schema, GenerationContext context) =>
        context.Options.TypeUnions
        && (TryGetCases(schema, context, out _) || TryGetReferencedTypeUnion(schema, context, out _));

    /// <summary>
    /// Returns true if the given schema is generated as a type union and allows null.
    /// </summary>
    public static bool IsNullableTypeUnion(IOpenApiSchema schema, GenerationContext context)
    {
        if (!IsTypeUnion(schema.TryGetNullableUnderlyingSchema(out IOpenApiSchema? underlying) ? underlying : schema, context))
        {
            return false;
        }

        IOpenApiSchema union = TryGetReferencedTypeUnion(schema, context, out IOpenApiSchema? reference) ? reference : schema;

        return union.Nullable || union.OneOf?.Any(p => (p.Type & JsonSchemaType.Null) != 0) == true;
    }

    /// <summary>
    /// Gets the reference to a type union from an <c>allOf</c> which contains nothing else.
    /// </summary>
    /// <remarks>
    /// OpenAPI 3.0 ignores any siblings of a <c>$ref</c>, so this is a common way to add a description to a reference.
    /// A union can't be inherited, so the schema is the union itself rather than a type derived from it.
    /// </remarks>
    public static bool TryGetReferencedTypeUnion(IOpenApiSchema schema, GenerationContext context,
        [NotNullWhen(true)] out IOpenApiSchema? reference)
    {
        reference = null;

        if (!context.Options.TypeUnions
            || schema.AllOf is not [IOpenApiReferenceHolder and IOpenApiSchema referenced]
            || schema.OneOf is { Count: > 0 }
            || schema.AnyOf is { Count: > 0 }
            || schema.Properties is { Count: > 0 }
            || !TryGetCases(
                referenced.TryGetNullableUnderlyingSchema(out IOpenApiSchema? underlying) ? underlying : referenced,
                context, out _))
        {
            return false;
        }

        reference = referenced;
        return true;
    }

    /// <inheritdoc />
    public override QualifiedNameSyntax? GetTypeName()
    {
        QualifiedNameSyntax? name = base.GetTypeName();

        // Unions have a Value property, and a member can't have the same name as its type
        return name?.Right.Identifier.ValueText == "Value"
            ? name.WithRight(IdentifierName("ValueModel"))
            : name;
    }

    public override IEnumerable<MemberDeclarationSyntax> Generate()
    {
        if (!TryGetCases(Schema, Context, out List<UnionCase>? cases))
        {
            ThrowHelpers.ThrowInvalidOperationException($"Schema '{Element.Key}' is not eligible to be a type union.");
        }

        SimpleNameSyntax unionName = ((QualifiedNameSyntax)TypeInfo.Name).Right;

        NameSyntax converterName = serializationNamespace.TypeUnionLiteralConverter(unionName,
            QualifiedName(unionName, IdentifierName(UnionCasesName)));

        yield return UnionDeclaration(
            attributeLists: SingletonList(AttributeList(SingletonSeparatedList(
                Attribute(
                    serializationNamespace.LiteralConverterAttribute,
                    AttributeArgumentList(SingletonSeparatedList(AttributeArgument(TypeOfExpression(converterName))))))
                ).WithTrailingTrivia(ElasticCarriageReturnLineFeed)),
            modifiers: TokenList(Token(SyntaxKind.PublicKeyword)),
            keyword: Token(SyntaxKind.UnionKeyword),
            identifier: Identifier(unionName.Identifier.ValueText),
            typeParameterList: null,
            parameterList: ParameterList(SeparatedList(cases.Select(p => Parameter(
                attributeLists: default,
                modifiers: default,
                type: p.TypeName,
                identifier: MissingToken(SyntaxKind.IdentifierToken),
                @default: null)))),
            baseList: null,
            constraintClauses: default,
            openBraceToken: Token(SyntaxKind.OpenBraceToken),
            members: SingletonList<MemberDeclarationSyntax>(CreateUnionCasesStruct(unionName, cases)),
            closeBraceToken: Token(SyntaxKind.CloseBraceToken),
            semicolonToken: default)
            .AddElementAnnotation(Element, Context.ElementRegistry)
            .AddGeneratorAnnotation(this);
    }

    private StructDeclarationSyntax CreateUnionCasesStruct(SimpleNameSyntax unionName, List<UnionCase> cases)
    {
        TypeSyntax arrayType = ArrayType(
            serializationNamespace.TypeUnionCase(unionName),
            SingletonList(ArrayRankSpecifier(SingletonSeparatedList<ExpressionSyntax>(OmittedArraySizeExpression()))));

        // OrderBy is a stable sort, so cases of the same rank remain in schema order
        IEnumerable<ExpressionSyntax> caseExpressions = cases
            .OrderBy(p => p.ReadRank)
            .Select(p => CreateCaseExpression(unionName, p));

        // This must be a struct to support Native AOT, see the remarks on ITypeUnionCases in the client
        return StructDeclaration(
            attributeLists: default,
            modifiers: TokenList(Token(SyntaxKind.InternalKeyword), Token(SyntaxKind.ReadOnlyKeyword)),
            identifier: Identifier(UnionCasesName),
            typeParameterList: null,
            baseList: BaseList(SingletonSeparatedList<BaseTypeSyntax>(
                SimpleBaseType(serializationNamespace.ITypeUnionCases(unionName)))),
            constraintClauses: default,
            members: SingletonList<MemberDeclarationSyntax>(PropertyDeclaration(
                attributeLists: default,
                modifiers: TokenList(Token(SyntaxKind.PublicKeyword)),
                type: arrayType,
                explicitInterfaceSpecifier: null,
                identifier: Identifier("Cases"),
                accessorList: null,
                expressionBody: ArrowExpressionClause(CollectionExpression(SeparatedList<CollectionElementSyntax>(
                    caseExpressions.Select(ExpressionElement)))),
                initializer: null,
                semicolonToken: Token(SyntaxKind.SemicolonToken))));
    }

    private ObjectCreationExpressionSyntax CreateCaseExpression(SimpleNameSyntax unionName, UnionCase unionCase) =>
        ObjectCreationExpression(
            serializationNamespace.TypeUnionCase(unionName, unionCase.TypeName),
            ArgumentList(SeparatedList(
            [
                Argument(MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                    serializationNamespace.TypeUnionCaseKind,
                    IdentifierName(unionCase.JsonKind))),
                Argument(SyntaxHelpers.StringLiteral(unionCase.Schema.Format)),
                Argument(SimpleLambdaExpression(
                    attributeLists: default,
                    modifiers: TokenList(Token(SyntaxKind.StaticKeyword)),
                    parameter: Parameter(Identifier(FactoryParameterName)),
                    block: null,
                    expressionBody: ObjectCreationExpression(
                        unionName,
                        ArgumentList(SingletonSeparatedList(Argument(IdentifierName(FactoryParameterName)))),
                        initializer: null)))
            ])),
            initializer: null);

    private static bool TryGetCases(IOpenApiSchema schema, GenerationContext context,
        [NotNullWhen(true)] out List<UnionCase>? cases)
    {
        cases = null;

        // This must complete before getting type names below. Getting the type of an ineligible alternative, such as a
        // reference to a schema which refers back to this one, could recurse infinitely.
        if (!TryGetAlternatives(schema, out List<IOpenApiSchema>? alternatives))
        {
            return false;
        }

        var result = new List<UnionCase>(alternatives.Count);
        foreach (IOpenApiSchema alternative in alternatives)
        {
            // Primitives don't use the parent, and trying to resolve the parent while it is being created would recurse
            // infinitely, so treat inline schemas as a root element
            TypeSyntax typeName = context.TypeGeneratorRegistry.Get(
                alternative.CreateRoot(alternative.GetReferenceId() ?? "case")).TypeInfo.Name;

            // Can't use a HashSet because the hash codes of equivalent TypeSyntax objects don't match
            if (result.Exists(p => p.TypeName.IsEquivalentTo(typeName)))
            {
                return false;
            }

            result.Add(new UnionCase(typeName, alternative));
        }

        cases = result;
        return true;
    }

    /// <summary>
    /// Gets the alternatives of a schema, excluding null, if there are at least two and all of them are supported.
    /// </summary>
    private static bool TryGetAlternatives(IOpenApiSchema schema, [NotNullWhen(true)] out List<IOpenApiSchema>? alternatives)
    {
        alternatives = null;

        if (schema.AllOf is { Count: > 0 }
            || schema.AnyOf is { Count: > 0 }
            || schema.Properties is { Count: > 0 }
            || schema.UndeclaredPropertiesSchema is not null
            || schema.Discriminator is not null
            || schema.Enum is { Count: > 0 }
            || DefaultSchemaGeneratorFactory.GetExtensibleEnumValues(schema).Count > 0)
        {
            return false;
        }

        List<IOpenApiSchema> result;
        if (schema.OneOf is { Count: > 0 } oneOf)
        {
            result = [.. oneOf.Where(p => p.Type != JsonSchemaType.Null)];

            if (schema.Type is { } parentType && !result.TrueForAll(p => IsAllowedBy(p, parentType)))
            {
                return false;
            }
        }
        else if (schema.Type is { } types)
        {
            types &= ~JsonSchemaType.Null;

            if ((types & ~s_primitiveTypes.Aggregate((x, y) => x | y)) != 0 || schema.ContentEncoding is not null)
            {
                return false;
            }

            // The format applies to whichever types it is defined for, and is ignored for the others
            result =
            [
                .. s_primitiveTypes
                    .Where(p => (types & p) != 0)
                    .Select(p => new OpenApiSchema { Type = p, Format = schema.Format })
            ];
        }
        else
        {
            return false;
        }

        if (result.Count < 2 || !result.TrueForAll(IsSupportedAlternative))
        {
            return false;
        }

        alternatives = result;
        return true;
    }

    private static bool IsAllowedBy(IOpenApiSchema alternative, JsonSchemaType parentType)
    {
        if ((parentType & JsonSchemaType.Number) != 0)
        {
            // Integers are also numbers
            parentType |= JsonSchemaType.Integer;
        }

        return alternative.Type is { } type && (type & ~JsonSchemaType.Null & ~parentType) == 0;
    }

    private static bool IsSupportedAlternative(IOpenApiSchema schema) =>
        schema.IsPrimitive
        && schema.AllOf is null or { Count: 0 }
        && schema.AnyOf is null or { Count: 0 }
        && schema.OneOf is null or { Count: 0 }
        && schema.GetBinaryContentKind() == BinaryContentKind.None
        // An inline enum would require generating a nested type
        && (schema is IOpenApiReferenceHolder
            || (schema.Enum is null or { Count: 0 }
                && DefaultSchemaGeneratorFactory.GetExtensibleEnumValues(schema).Count == 0));

    private sealed class UnionCase(TypeSyntax typeName, IOpenApiSchema schema)
    {
        public TypeSyntax TypeName { get; } = typeName;

        public IOpenApiSchema Schema { get; } = schema;

        /// <summary>
        /// Name of the member of the TypeUnionCaseKind enum in the generated SDK.
        /// </summary>
        public string JsonKind { get; } =
            schema.IsType(JsonSchemaType.String) ? "String"
            : schema.IsType(JsonSchemaType.Boolean) ? "Boolean"
            : "Number";

        /// <summary>
        /// Order in which cases are tried when reading a value. Types which accept fewer values are first, since
        /// otherwise the types which also accept those values would always be chosen.
        /// </summary>
        public int ReadRank { get; } =
            typeName is PredefinedTypeSyntax predefinedType
                ? predefinedType.Keyword.Kind() switch
                {
                    SyntaxKind.BoolKeyword => 0,
                    SyntaxKind.SByteKeyword => 1,
                    SyntaxKind.ByteKeyword => 2,
                    SyntaxKind.ShortKeyword => 3,
                    SyntaxKind.UShortKeyword => 4,
                    SyntaxKind.IntKeyword => 5,
                    SyntaxKind.UIntKeyword => 6,
                    SyntaxKind.LongKeyword => 7,
                    SyntaxKind.ULongKeyword => 8,
                    // Floating point types are ordered from the most to the least precise
                    SyntaxKind.DecimalKeyword => 9,
                    SyntaxKind.DoubleKeyword => 10,
                    SyntaxKind.FloatKeyword => 11,
                    // Any value is a valid string
                    _ => 16
                }
                : schema switch
                {
                    { Enum.Count: > 0 } => 12,
                    // An extensible enum also accepts any string, but is more descriptive
                    _ when DefaultSchemaGeneratorFactory.GetExtensibleEnumValues(schema).Count > 0 => 15,
                    { Format: "uri" } => 14,
                    // Other formats, such as Guid or DateTimeOffset
                    _ => 13
                };
    }
}
