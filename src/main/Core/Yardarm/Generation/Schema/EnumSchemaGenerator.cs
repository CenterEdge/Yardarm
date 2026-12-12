using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.DependencyInjection;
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

        public EnumSchemaGenerator(ILocatedOpenApiElement<IOpenApiSchema> schemaElement, GenerationContext context,
            ITypeGenerator? parent)
            : base(schemaElement, context, parent)
        {
        }

        public override IEnumerable<MemberDeclarationSyntax> Generate()
        {
            var fullName = (QualifiedNameSyntax) TypeInfo.Name;

            string enumName = fullName.Right.Identifier.Text;

            INameFormatter memberNameFormatter = Context.NameFormatterSelector.GetFormatter(NameKind.EnumMember);

            var namingContext = new NamingContext();

            yield return SyntaxFactory.EnumDeclaration(enumName)
                .AddElementAnnotation(Element, Context.ElementRegistry)
                .AddAttributeLists(SyntaxFactory.AttributeList().AddAttributes(CreateLiteralConverterAttribute(fullName))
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

        /// <summary>
        /// Creates the attribute which applies the generic EnumLiteralConverter, so path, query and header
        /// parameters use the <c>EnumMember</c> wire values instead of the member names.
        /// </summary>
        protected AttributeSyntax CreateLiteralConverterAttribute(NameSyntax enumTypeName)
        {
            NameSyntax literalsNamespace = SyntaxFactory.QualifiedName(
                SyntaxFactory.QualifiedName(Context.GenerationServices.GetRequiredService<IRootNamespace>().Name,
                    SyntaxFactory.IdentifierName("Serialization")),
                SyntaxFactory.IdentifierName("Literals"));

            NameSyntax converterName = SyntaxFactory.QualifiedName(
                SyntaxFactory.QualifiedName(literalsNamespace, SyntaxFactory.IdentifierName("Converters")),
                SyntaxFactory.GenericName(SyntaxFactory.Identifier("EnumLiteralConverter"),
                    SyntaxFactory.TypeArgumentList(SyntaxFactory.SingletonSeparatedList<TypeSyntax>(enumTypeName))));

            return SyntaxFactory.Attribute(SyntaxFactory.QualifiedName(literalsNamespace, SyntaxFactory.IdentifierName("LiteralConverter")))
                .AddArgumentListArguments(SyntaxFactory.AttributeArgument(SyntaxFactory.TypeOfExpression(converterName)));
        }

        protected static AttributeSyntax CreateEnumMemberAttribute(string value) =>
            SyntaxFactory.Attribute(_enumMemberName)
                .AddArgumentListArguments(
                    SyntaxFactory.AttributeArgument(
                            SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(value)))
                        .WithNameEquals(SyntaxFactory.NameEquals("Value")));
    }
}
