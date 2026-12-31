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
        if (!TryGetCases(Schema, Context, out List<TypeSyntax>? cases))
        {
            ThrowHelpers.ThrowInvalidOperationException($"Schema '{Element.Key}' is not eligible to be a type union.");
        }

        SimpleNameSyntax unionName = ((QualifiedNameSyntax)TypeInfo.Name).Right;

        NameSyntax converterName = serializationNamespace.TypeUnionLiteralConverter(unionName);

        yield return UnionDeclaration(
            attributeLists: SingletonList(AttributeList(SingletonSeparatedList(
                Attribute(
                    serializationNamespace.LiteralConverterAttribute,
                    AttributeArgumentList(SeparatedList(
                    [
                        AttributeArgument(TypeOfExpression(converterName)),
                        // Preserves the constructors of the union, which the converters use to find its cases, for Native AOT
                        AttributeArgument(
                            NameEquals(IdentifierName("ConvertedType")),
                            nameColon: null,
                            TypeOfExpression(unionName))
                    ]))))
                ).WithTrailingTrivia(ElasticCarriageReturnLineFeed)),
            modifiers: TokenList(Token(SyntaxKind.PublicKeyword)),
            keyword: Token(SyntaxKind.UnionKeyword),
            identifier: Identifier(unionName.Identifier.ValueText),
            typeParameterList: null,
            parameterList: ParameterList(SeparatedList(cases.Select(p => Parameter(
                attributeLists: default,
                modifiers: default,
                type: p,
                identifier: MissingToken(SyntaxKind.IdentifierToken),
                @default: null)))),
            baseList: null,
            constraintClauses: default,
            openBraceToken: default,
            members: default,
            closeBraceToken: default,
            semicolonToken: Token(SyntaxKind.SemicolonToken))
            .AddElementAnnotation(Element, Context.ElementRegistry)
            .AddGeneratorAnnotation(this);
    }

    private static bool TryGetCases(IOpenApiSchema schema, GenerationContext context,
        [NotNullWhen(true)] out List<TypeSyntax>? cases)
    {
        cases = null;

        // This must complete before getting type names below. Getting the type of an ineligible alternative, such as a
        // reference to a schema which refers back to this one, could recurse infinitely.
        if (!TryGetAlternatives(schema, out List<IOpenApiSchema>? alternatives))
        {
            return false;
        }

        var result = new List<TypeSyntax>(alternatives.Count);
        foreach (IOpenApiSchema alternative in alternatives)
        {
            // Primitives don't use the parent, and trying to resolve the parent while it is being created would recurse
            // infinitely, so treat inline schemas as a root element
            TypeSyntax typeName = context.TypeGeneratorRegistry.Get(
                alternative.CreateRoot(alternative.GetReferenceId() ?? "case")).TypeInfo.Name;

            // Can't use a HashSet because the hash codes of equivalent TypeSyntax objects don't match
            if (result.Exists(p => p.IsEquivalentTo(typeName)))
            {
                return false;
            }

            result.Add(typeName);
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
}
