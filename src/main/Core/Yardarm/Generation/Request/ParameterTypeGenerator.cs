using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Yardarm.Names;
using Yardarm.Spec;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.Generation.Request
{
    public class ParameterTypeGenerator : TypeGeneratorBase<IOpenApiParameter>
    {
        public ParameterTypeGenerator(ILocatedOpenApiElement<IOpenApiParameter> element, GenerationContext context,
            ITypeGenerator? parent) : base(element, context, parent)
        {
        }

        public override QualifiedNameSyntax GetTypeName()
        {
            INameFormatter formatter = Context.NameFormatterSelector.GetFormatter(NameKind.Class);
            NameSyntax ns = Context.NamespaceProvider.GetNamespace(Element);

            return QualifiedName(ns, IdentifierName(formatter.Format(Element.Key)));
        }

        public override IEnumerable<MemberDeclarationSyntax> Generate()
        {
            string className = ((QualifiedNameSyntax)TypeInfo.Name).Right.Identifier.ValueText;

            var schema = Element.GetSchemaOrDefault();
            if (schema.IsReference)
            {
                // References don't generate members
                return [];
            }

            var members = Context.TypeGeneratorRegistry.Get(schema).Generate().ToArray();
            if (members.Length == 0)
            {
                // If there are no nested schemas we don't need the parent parameter class either
                return [];
            }

            ClassDeclarationSyntax declaration = ClassDeclaration(
                attributeLists: default,
                modifiers: TokenList(Token(SyntaxKind.PublicKeyword)),
                Identifier(className),
                typeParameterList: default,
                baseList: default,
                constraintClauses: default,
                members: List(members))
                .AddElementAnnotation(Element, Context.ElementRegistry)
                .AddGeneratorAnnotation(this);

            return [declaration];
        }

        public override QualifiedNameSyntax GetChildName<TChild>(ILocatedOpenApiElement<TChild> child,
            NameKind nameKind)
        {
            INameFormatter formatter = Context.NameFormatterSelector.GetFormatter(nameKind);

            if (Element.Parent is ILocatedOpenApiElement<OpenApiOperation> && Parent is not null)
            {
                // An inline operation parameter has no type of its own. Its schema's members are
                // declared nested in the request class, so name them relative to that class.
                return QualifiedName((NameSyntax)Parent.TypeInfo.Name, IdentifierName(
                    formatter.Format(Element.Key + "-Model")));
            }

            return QualifiedName((NameSyntax)TypeInfo.Name, IdentifierName(
                formatter.Format(child.Key + "-Model")));
        }
    }
}
