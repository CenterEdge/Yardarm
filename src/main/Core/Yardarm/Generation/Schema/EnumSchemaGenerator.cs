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
            string converterName = enumName + "LiteralConverter";

            INameFormatter memberNameFormatter = Context.NameFormatterSelector.GetFormatter(NameKind.EnumMember);

            var namingContext = new NamingContext();

            List<EnumMemberDeclarationSyntax> members = [];
            List<(string MemberName, string WireValue)> wireValues = [];
            foreach (JsonValue value in Schema.Enum!.OfType<JsonValue>())
            {
                EnumMemberDeclarationSyntax? member = CreateEnumMember(Element, value, memberNameFormatter, namingContext);
                if (member is null)
                {
                    continue;
                }

                members.Add(member);

                if (value.TryGetValue<string>(out var stringValue) && stringValue is not null)
                {
                    wireValues.Add((member.Identifier.ValueText, stringValue));
                }
            }

            yield return SyntaxFactory.EnumDeclaration(enumName)
                .AddElementAnnotation(Element, Context.ElementRegistry)
                .AddAttributeLists(SyntaxFactory.AttributeList().AddAttributes(
                        SyntaxFactory.Attribute(SyntaxFactory.QualifiedName(LiteralsNamespace, SyntaxFactory.IdentifierName("LiteralConverter")))
                            .AddArgumentListArguments(SyntaxFactory.AttributeArgument(
                                SyntaxFactory.TypeOfExpression(SyntaxFactory.IdentifierName(converterName)))))
                    .WithTrailingTrivia(SyntaxFactory.ElasticCarriageReturnLineFeed))
                .AddModifiers(SyntaxFactory.Token(SyntaxKind.PublicKeyword))
                .AddMembers(members.ToArray());

            yield return CreateLiteralConverter(fullName, converterName, wireValues);
        }

        /// <summary>
        /// Creates a literal converter which maps the enum members to and from their wire values without reflection,
        /// so path, query and header parameters use the values from the OpenAPI specification.
        /// </summary>
        protected virtual ClassDeclarationSyntax CreateLiteralConverter(NameSyntax enumTypeName, string converterName,
            IReadOnlyList<(string MemberName, string WireValue)> wireValues)
        {
            NameSyntax baseTypeName = SyntaxFactory.QualifiedName(
                SyntaxFactory.QualifiedName(LiteralsNamespace, SyntaxFactory.IdentifierName("Converters")),
                SyntaxFactory.GenericName(SyntaxFactory.Identifier("EnumLiteralConverter"),
                    SyntaxFactory.TypeArgumentList(SyntaxFactory.SingletonSeparatedList<TypeSyntax>(enumTypeName))));

            ExpressionSyntax nullLiteral = SyntaxFactory.LiteralExpression(SyntaxKind.NullLiteralExpression);

            // Member to wire value
            SwitchExpressionArmSyntax[] writeArms =
            [
                ..wireValues.Select(p => SyntaxFactory.SwitchExpressionArm(
                    SyntaxFactory.ConstantPattern(SyntaxFactory.MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                        enumTypeName, SyntaxFactory.IdentifierName(p.MemberName))),
                    SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(p.WireValue)))),
                SyntaxFactory.SwitchExpressionArm(SyntaxFactory.DiscardPattern(), nullLiteral)
            ];

            // Wire value to member, skipping duplicate wire values which would be unreachable
            HashSet<string> seenWireValues = [];
            SwitchExpressionArmSyntax[] readArms =
            [
                ..wireValues
                    .Where(p => seenWireValues.Add(p.WireValue))
                    .Select(p => SyntaxFactory.SwitchExpressionArm(
                        SyntaxFactory.ConstantPattern(
                            SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(p.WireValue))),
                        SyntaxFactory.MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                            enumTypeName, SyntaxFactory.IdentifierName(p.MemberName)))),
                SyntaxFactory.SwitchExpressionArm(SyntaxFactory.DiscardPattern(), nullLiteral)
            ];

            MethodDeclarationSyntax getWireValue = SyntaxFactory.MethodDeclaration(
                    SyntaxFactory.NullableType(SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.StringKeyword))),
                    "GetWireValue")
                .AddModifiers(SyntaxFactory.Token(SyntaxKind.ProtectedKeyword), SyntaxFactory.Token(SyntaxKind.OverrideKeyword))
                .AddParameterListParameters(SyntaxFactory.Parameter(SyntaxFactory.Identifier("value")).WithType(enumTypeName))
                .WithExpressionBody(SyntaxFactory.ArrowExpressionClause(SyntaxFactory.SwitchExpression(
                    SyntaxFactory.IdentifierName("value"),
                    SyntaxFactory.SeparatedList(writeArms))))
                .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken));

            MethodDeclarationSyntax parseWireValue = SyntaxFactory.MethodDeclaration(
                    SyntaxFactory.NullableType(enumTypeName),
                    "ParseWireValue")
                .AddModifiers(SyntaxFactory.Token(SyntaxKind.ProtectedKeyword), SyntaxFactory.Token(SyntaxKind.OverrideKeyword))
                .AddParameterListParameters(SyntaxFactory.Parameter(SyntaxFactory.Identifier("value"))
                    .WithType(SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.StringKeyword))))
                .WithExpressionBody(SyntaxFactory.ArrowExpressionClause(SyntaxFactory.SwitchExpression(
                    SyntaxFactory.IdentifierName("value"),
                    SyntaxFactory.SeparatedList(readArms))))
                .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken));

            return SyntaxFactory.ClassDeclaration(converterName)
                .AddModifiers(SyntaxFactory.Token(SyntaxKind.InternalKeyword), SyntaxFactory.Token(SyntaxKind.SealedKeyword))
                .AddBaseListTypes(SyntaxFactory.SimpleBaseType(baseTypeName))
                .AddMembers(getWireValue, parseWireValue);
        }

        private NameSyntax LiteralsNamespace => field ??= SyntaxFactory.QualifiedName(
            SyntaxFactory.QualifiedName(Context.GenerationServices.GetRequiredService<IRootNamespace>().Name,
                SyntaxFactory.IdentifierName("Serialization")),
            SyntaxFactory.IdentifierName("Literals"));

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

        protected static AttributeSyntax CreateEnumMemberAttribute(string value) =>
            SyntaxFactory.Attribute(_enumMemberName)
                .AddArgumentListArguments(
                    SyntaxFactory.AttributeArgument(
                            SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(value)))
                        .WithNameEquals(SyntaxFactory.NameEquals("Value")));
    }
}
