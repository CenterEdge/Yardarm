using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Yardarm.Names;
using Yardarm.Spec;

namespace Yardarm.Generation.Schema
{
    public class EnumSchemaGenerator : SchemaGeneratorBase
    {
        private static readonly NameSyntax _enumMemberName =
            SyntaxFactory.ParseName("System.Runtime.Serialization.EnumMember");

        protected override NameKind NameKind => NameKind.Enum;

        protected ISerializationNamespace SerializationNamespace { get; }

        public EnumSchemaGenerator(ILocatedOpenApiElement<IOpenApiSchema> schemaElement, GenerationContext context,
            ITypeGenerator? parent, ISerializationNamespace serializationNamespace)
            : base(schemaElement, context, parent)
        {
            ArgumentNullException.ThrowIfNull(serializationNamespace);

            SerializationNamespace = serializationNamespace;
        }

        public override IEnumerable<MemberDeclarationSyntax> Generate()
        {
            var fullName = (QualifiedNameSyntax) TypeInfo.Name;

            string enumName = fullName.Right.Identifier.Text;

            INameFormatter memberNameFormatter = Context.NameFormatterSelector.GetFormatter(NameKind.EnumMember);

            var namingContext = new NamingContext();

            yield return SyntaxFactory.EnumDeclaration(enumName)
                .AddElementAnnotation(Element, Context.ElementRegistry)
                .AddAttributeLists(SyntaxFactory.AttributeList().AddAttributes(LiteralConverterAttribute(fullName))
                    .WithTrailingTrivia(SyntaxFactory.ElasticCarriageReturnLineFeed))
                .AddModifiers(SyntaxFactory.Token(SyntaxKind.PublicKeyword))
                .AddMembers(Schema.Enum!
                    .OfType<JsonValue>()
                    .Select(p => CreateEnumMember(Element, p, memberNameFormatter, namingContext))
                    .Where(p => p != null)
                    .Select(p => p!)
                    .ToArray());
        }

        protected virtual EnumMemberDeclarationSyntax? CreateEnumMember(
            ILocatedOpenApiElement<IOpenApiSchema> schemaElement,
            JsonValue value,
            INameFormatter nameFormatter,
            NamingContext namingContext)
        {
            if (!value.TryGetValue<string>(out var stringValue) || stringValue is null)
            {
                return null;
            }

            string memberName = namingContext.RegisterName(nameFormatter.Format(stringValue));

            return SyntaxFactory.EnumMemberDeclaration(memberName)
                .AddAttributeLists(SyntaxFactory.AttributeList().AddAttributes(
                    CreateEnumMemberAttribute(stringValue))
                    .WithTrailingTrivia(SyntaxFactory.ElasticCarriageReturnLineFeed));
        }

        // Applies the generic EnumLiteralConverter so path, query and header parameters use the EnumMember wire values
        private AttributeSyntax LiteralConverterAttribute(TypeSyntax enumType) =>
            SyntaxFactory.Attribute(SerializationNamespace.LiteralConverterAttribute)
                .AddArgumentListArguments(SyntaxFactory.AttributeArgument(
                    SyntaxFactory.TypeOfExpression(SerializationNamespace.EnumLiteralConverter(enumType))));

        protected static AttributeSyntax CreateEnumMemberAttribute(string value) =>
            SyntaxFactory.Attribute(_enumMemberName)
                .AddArgumentListArguments(
                    SyntaxFactory.AttributeArgument(
                            SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(value)))
                        .WithNameEquals(SyntaxFactory.NameEquals("Value")));
    }
}
