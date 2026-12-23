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
        NameSyntax TypeUnionCaseKind =>
            QualifiedName(QualifiedName(Name, IdentifierName("Literals")), IdentifierName("TypeUnionCaseKind"));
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
        NameSyntax ITypeUnionCases(TypeSyntax unionType) =>
            QualifiedName(QualifiedName(Name, IdentifierName("Literals")),
                GenericName(Identifier("ITypeUnionCases"),
                    TypeArgumentList(SingletonSeparatedList(unionType))));
        NameSyntax TypeUnionCase(TypeSyntax unionType) =>
            QualifiedName(QualifiedName(Name, IdentifierName("Literals")),
                GenericName(Identifier("TypeUnionCase"),
                    TypeArgumentList(SingletonSeparatedList(unionType))));
        NameSyntax TypeUnionCase(TypeSyntax unionType, TypeSyntax caseType) =>
            QualifiedName(QualifiedName(Name, IdentifierName("Literals")),
                GenericName(Identifier("TypeUnionCase"),
                    TypeArgumentList(SeparatedList([unionType, caseType]))));
        NameSyntax TypeUnionLiteralConverter(TypeSyntax unionType, TypeSyntax casesType) =>
            QualifiedName(
                QualifiedName(QualifiedName(Name, IdentifierName("Literals")), IdentifierName("Converters")),
                GenericName(Identifier("TypeUnionLiteralConverter"),
                    TypeArgumentList(SeparatedList([unionType, casesType]))));
    }
}
