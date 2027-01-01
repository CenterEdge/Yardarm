using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.Names
{
    // ReSharper disable InconsistentNaming
    public interface ISerializationNamespace : IKnownNamespace
    {
        NameSyntax HeaderSerializer { get; }
        NameSyntax PlainTextSerializer =>
            QualifiedName(Name, IdentifierName("PlainTextSerializer"));
        NameSyntax PlainTextSerializationData =>
            QualifiedName(Name, IdentifierName("PlainTextSerializationData"));
        NameSyntax LiteralConverterAttribute { get; }
        NameSyntax LiteralSchemaFormat =>
            QualifiedName(QualifiedName(Name, IdentifierName("Literals")), IdentifierName("LiteralSchemaFormat"));
        NameSyntax ISerializationData { get; }
        NameSyntax ITypeSerializer { get; }
        NameSyntax ITypeSerializerRegistry { get; }
        NameSyntax MultipartFieldDetails { get; }
        NameSyntax MultipartFormDataSerializer { get; }
        NameSyntax PathSegmentStyle { get; }
        NameSyntax PathSegmentSerializer { get; }
        NameSyntax QueryStringBuilder { get; }
        NameSyntax TypeSerializerRegistryExtensions { get; }
        NameSyntax UnknownMediaTypeException { get; }

        NameSyntax EnumLiteralConverter(TypeSyntax enumType);
        NameSyntax ExtensibleEnumLiteralConverter(TypeSyntax enumType);
        NameSyntax MultipartFormDataSerializationData(TypeSyntax type);
        NameSyntax MultipartPropertyInfo(TypeSyntax type);
        NameSyntax ITypeUnion(TypeSyntax unionType) =>
            QualifiedName(QualifiedName(Name, IdentifierName("Literals")),
                GenericName(Identifier("ITypeUnion"),
                    TypeArgumentList(SingletonSeparatedList(unionType))));
        NameSyntax TypeUnionLiteralConverter(TypeSyntax unionType) =>
            QualifiedName(
                QualifiedName(QualifiedName(Name, IdentifierName("Literals")), IdentifierName("Converters")),
                GenericName(Identifier("TypeUnionLiteralConverter"),
                    TypeArgumentList(SingletonSeparatedList(unionType))));
    }
}
