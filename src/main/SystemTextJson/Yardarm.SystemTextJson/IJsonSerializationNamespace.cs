using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.SystemTextJson;

public interface IJsonSerializationNamespace
{
    NameSyntax Name { get; }
    NameSyntax JsonBase64UrlConverter => QualifiedName(Name, IdentifierName("JsonBase64UrlConverter"));
    NameSyntax JsonDateConverter { get; }
    NameSyntax JsonTypeSerializer { get; }
    NameSyntax JsonLinesTypeSerializer { get; }
    NameSyntax UnknownDiscriminatorHandling { get; }

    InvocationExpressionSyntax GetDiscriminator(ExpressionSyntax reader, ExpressionSyntax utf8PropertyName);

    TypeSyntax JsonNamedStringEnumConverterName(TypeSyntax enumType);

    TypeSyntax JsonDiscriminatedObjectConverterName(TypeSyntax schemaType);

    TypeSyntax JsonExtensibleEnumConverterName(TypeSyntax enumType);

    TypeSyntax JsonExternallyDiscriminatedUnionConverterName(TypeSyntax schemaType);

    TypeSyntax JsonTypeUnionConverterName(TypeSyntax schemaType, TypeSyntax casesType) =>
        QualifiedName(Name, GenericName(Identifier("JsonTypeUnionConverter"),
            TypeArgumentList(SeparatedList([schemaType, casesType]))));
}
