using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Yardarm.Helpers;
using Yardarm.Names;
using Yardarm.Spec;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.Generation.Schema
{
    internal class ObjectSchemaGenerator : SchemaGeneratorBase
    {
        protected override NameKind NameKind => NameKind.Class;

        public ObjectSchemaGenerator(ILocatedOpenApiElement<IOpenApiSchema> schemaElement, GenerationContext context,
            ITypeGenerator? parent)
            : base(schemaElement, context, parent)
        {
        }

        public override IEnumerable<MemberDeclarationSyntax> Generate()
        {
            var classNameAndNamespace = (QualifiedNameSyntax)TypeInfo.Name;

            string className = classNameAndNamespace.Right.Identifier.Text;

            ClassDeclarationSyntax declaration = ClassDeclaration(className)
                .AddElementAnnotation(Element, Context.ElementRegistry)
                .AddModifiers(Token(SyntaxKind.PublicKeyword))
                .AddMembers(ConstructorDeclaration(className)
                    .AddModifiers(Token(SyntaxKind.PublicKeyword))
                    .WithBody(Block()));

            declaration = AddProperties(declaration, Element.GetProperties());

            if (Schema.AllowsUndeclaredProperties)
            {
                declaration = declaration.AddMembers(
                    GenerateAdditionalPropertiesMember(Element.GetAdditionalPropertiesOrDefault()).ToArray());
            }

            yield return declaration;
        }

        protected virtual ClassDeclarationSyntax AddProperties(ClassDeclarationSyntax declaration,
            IEnumerable<ILocatedOpenApiElement<IOpenApiSchema>> properties)
        {
            MemberDeclarationSyntax[] members = properties
                .SelectMany(p => DeclareProperty(p, declaration.Identifier.ValueText))
                .ToArray();

            return declaration.AddMembers(members);
        }

        protected virtual IEnumerable<MemberDeclarationSyntax> DeclareProperty(
            ILocatedOpenApiElement<IOpenApiSchema> property, string ownerName)
        {
            yield return CreatePropertyDeclaration(property, ownerName);

            foreach (MemberDeclarationSyntax child in GenerateInlineSchema(property))
            {
                yield return child;
            }
        }

        protected virtual MemberDeclarationSyntax CreatePropertyDeclaration(ILocatedOpenApiElement<IOpenApiSchema> property, string ownerName)
        {
            string propertyName = GetPropertyName(Context, property.Key, ownerName);

            var typeName = Context.TypeGeneratorRegistry.Get(property).TypeInfo.Name;

            return PropertyDeclaration(typeName, propertyName)
                .AddElementAnnotation(property, Context.ElementRegistry)
                .AddModifiers(Token(SyntaxKind.PublicKeyword))
                .AddAccessorListAccessors(
                    AccessorDeclaration(SyntaxKind.GetAccessorDeclaration)
                        .WithSemicolonToken(Token(SyntaxKind.SemicolonToken)),
                    AccessorDeclaration(SyntaxKind.SetAccessorDeclaration)
                        .WithSemicolonToken(Token(SyntaxKind.SemicolonToken)));
        }

        /// <summary>
        /// Gets the C# property name generated for a schema property.
        /// </summary>
        /// <param name="context">The generation context.</param>
        /// <param name="key">The property key in the schema.</param>
        /// <param name="ownerName">The name of the class which owns the property.</param>
        internal static string GetPropertyName(GenerationContext context, string key, string ownerName)
        {
            string propertyName = context.NameFormatterSelector.GetFormatter(NameKind.Property).Format(key);

            if (propertyName == ownerName)
            {
                // Properties can't have the same name as the class/interface
                propertyName += "Value";
            }

            return propertyName;
        }

        protected virtual IEnumerable<MemberDeclarationSyntax> GenerateAdditionalPropertiesMember(
            ILocatedOpenApiElement<IOpenApiSchema> additionalProperties) =>
            // The AdditionalProperties element isn't generated here, it's done by the AdditionalPropertiesEnricher
            // However, we do need to generate the schema now
            GenerateInlineSchema(additionalProperties);

        // A referenced schema is generated at its own location. An inline schema emits its own types,
        // if any, including the inline item or value types of an array or dictionary.
        private IEnumerable<MemberDeclarationSyntax> GenerateInlineSchema(ILocatedOpenApiElement<IOpenApiSchema> schema) =>
            schema.Element is not IOpenApiReferenceHolder
                ? Context.TypeGeneratorRegistry.Get(schema).Generate()
                : [];
    }
}
