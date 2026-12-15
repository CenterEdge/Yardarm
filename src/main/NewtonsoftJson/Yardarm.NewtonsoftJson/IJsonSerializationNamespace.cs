using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.NewtonsoftJson;

public interface IJsonSerializationNamespace
{
    NameSyntax Name { get; }
    NameSyntax Base64UrlConverter => QualifiedName(Name, IdentifierName("Base64UrlConverter"));
    NameSyntax DiscriminatorConverter { get; }
    NameSyntax DynamicAdditionalPropertiesDictionary { get; }
    NameSyntax JsonTypeSerializer { get; }
    NameSyntax NullableDynamicAdditionalPropertiesDictionary { get; }
    public NameSyntax OpenApiDateConverter { get; }

    TypeSyntax AdditionalPropertiesDictionary(TypeSyntax valueType);

    TypeSyntax JsonExtensibleEnumConverterName(TypeSyntax enumType);

    TypeSyntax JsonExternallyDiscriminatedUnionConverterName(TypeSyntax schemaType);
}
