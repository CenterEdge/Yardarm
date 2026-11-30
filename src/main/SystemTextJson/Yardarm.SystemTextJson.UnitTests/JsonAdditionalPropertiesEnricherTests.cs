using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Xunit;
using Yardarm.Enrichment.Compilation;
using Yardarm.Generation;
using Yardarm.Spec;

#pragma warning disable xUnit1051

namespace Yardarm.SystemTextJson.UnitTests;

public class JsonAdditionalPropertiesEnricherTests
{
    [Fact]
    public async Task EnrichAsync_SchemaNestedInResponse_AddsJsonExtensionData()
    {
        // Arrange

        // Compilation units are annotated with the element of their root type, here the response,
        // while the inline body schema is only annotated on the nested class.
        ILocatedOpenApiElement<IOpenApiResponse> response = new OpenApiResponse
        {
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                ["application/json"] = new OpenApiMediaType { Schema = new OpenApiSchema { Type = JsonSchemaType.Object } }
            }
        }.CreateRoot("200");
        var schema = response.GetMediaTypes().Single().GetSchema()!;

        var elementRegistry = new TestElementRegistry();
        var syntaxTree = CreateSyntaxTree(response, schema, elementRegistry);
        var compilation = CSharpCompilation.Create("Test", [syntaxTree]);

        var enricher = new OpenApiCompilationEnricher(elementRegistry, [new JsonAdditionalPropertiesEnricher()]);

        // Act

        var result = await enricher.EnrichAsync(compilation, TestContext.Current.CancellationToken);

        // Assert

        var property = result.SyntaxTrees.Single().GetRoot()
            .DescendantNodes().OfType<PropertyDeclarationSyntax>()
            .Single(p => p.Identifier.ValueText == "AdditionalProperties");

        property.AttributeLists.SelectMany(p => p.Attributes)
            .Should().ContainSingle(p => p.Name.ToString().EndsWith("JsonExtensionDataAttribute"));
        property.AccessorList!.Accessors
            .Should().Contain(p => p.IsKind(SyntaxKind.SetAccessorDeclaration));
    }

    [Fact]
    public async Task EnrichAsync_SchemaNestedInNonJsonResponse_DoesNotModify()
    {
        // Arrange

        ILocatedOpenApiElement<IOpenApiResponse> response = new OpenApiResponse
        {
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                ["application/x-www-form-urlencoded"] = new OpenApiMediaType { Schema = new OpenApiSchema { Type = JsonSchemaType.Object } }
            }
        }.CreateRoot("200");
        var schema = response.GetMediaTypes().Single().GetSchema()!;

        var elementRegistry = new TestElementRegistry();
        var syntaxTree = CreateSyntaxTree(response, schema, elementRegistry);
        var compilation = CSharpCompilation.Create("Test", [syntaxTree]);

        var enricher = new OpenApiCompilationEnricher(elementRegistry, [new JsonAdditionalPropertiesEnricher()]);

        // Act

        var result = await enricher.EnrichAsync(compilation, TestContext.Current.CancellationToken);

        // Assert

        result.SyntaxTrees.Single().Should().BeSameAs(syntaxTree);
    }

    [Theory]
    [InlineData("object", "string")]
    [InlineData("object", "string?")]
    [InlineData("object?", "string")]
    public async Task EnrichAsync_ShadowingAdditionalProperties_RemovesShadowingMember(string baseValueType,
        string derivedValueType)
    {
        // Arrange

        var elementRegistry = new TestElementRegistry();
        var compilationUnit = SyntaxFactory.ParseCompilationUnit($$"""
            public class Root
            {
                public System.Collections.Generic.IDictionary<string, {{baseValueType}}> AdditionalProperties { get; } =
                    new System.Collections.Generic.Dictionary<string, {{baseValueType}}>();
            }

            public class Leaf : Root
            {
                public string? LeafName { get; set; }

                public new System.Collections.Generic.IDictionary<string, {{derivedValueType}}> AdditionalProperties { get; } =
                    new System.Collections.Generic.Dictionary<string, {{derivedValueType}}>();
            }
            """);

        compilationUnit = AnnotateClass(compilationUnit, "Root",
            new OpenApiSchema { Type = JsonSchemaType.Object }.CreateRoot("Root"), elementRegistry);
        compilationUnit = AnnotateClass(compilationUnit, "Leaf",
            new OpenApiSchema { Type = JsonSchemaType.Object }.CreateRoot("Leaf"), elementRegistry);

        var syntaxTree = CSharpSyntaxTree.Create(compilationUnit);
        var compilation = CSharpCompilation.Create("Test", [syntaxTree]);

        var enricher = new OpenApiCompilationEnricher(elementRegistry, [new JsonAdditionalPropertiesEnricher()]);

        // Act

        var result = await enricher.EnrichAsync(compilation, TestContext.Current.CancellationToken);

        // Assert

        var classes = result.SyntaxTrees.Single().GetRoot()
            .DescendantNodes().OfType<ClassDeclarationSyntax>()
            .ToDictionary(p => p.Identifier.ValueText);

        var leafMembers = classes["Leaf"].Members.OfType<PropertyDeclarationSyntax>().ToArray();
        leafMembers.Should().ContainSingle(p => p.Identifier.ValueText == "LeafName");
        leafMembers.Should().NotContain(p => p.Identifier.ValueText == "AdditionalProperties");

        var rootProperty = classes["Root"].Members.OfType<PropertyDeclarationSyntax>()
            .Single(p => p.Identifier.ValueText == "AdditionalProperties");
        rootProperty.AttributeLists.SelectMany(p => p.Attributes)
            .Should().ContainSingle(p => p.Name.ToString().EndsWith("JsonExtensionDataAttribute"));
    }

    [Fact]
    public async Task EnrichAsync_NonShadowingAdditionalProperties_KeepsMember()
    {
        // Arrange

        var elementRegistry = new TestElementRegistry();
        var compilationUnit = SyntaxFactory.ParseCompilationUnit("""
            public class Root
            {
                public System.Collections.Generic.IDictionary<string, string> AdditionalProperties { get; } =
                    new System.Collections.Generic.Dictionary<string, string>();
            }
            """);

        compilationUnit = AnnotateClass(compilationUnit, "Root",
            new OpenApiSchema { Type = JsonSchemaType.Object }.CreateRoot("Root"), elementRegistry);

        var compilation = CSharpCompilation.Create("Test", [CSharpSyntaxTree.Create(compilationUnit)]);

        var enricher = new OpenApiCompilationEnricher(elementRegistry, [new JsonAdditionalPropertiesEnricher()]);

        // Act

        var result = await enricher.EnrichAsync(compilation, TestContext.Current.CancellationToken);

        // Assert

        var property = result.SyntaxTrees.Single().GetRoot()
            .DescendantNodes().OfType<PropertyDeclarationSyntax>()
            .Single(p => p.Identifier.ValueText == "AdditionalProperties");

        property.Type.ToString().Should().EndWith("IDictionary<string,object>");
        property.AttributeLists.SelectMany(p => p.Attributes)
            .Should().ContainSingle(p => p.Name.ToString().EndsWith("JsonExtensionDataAttribute"));
    }

    private static CompilationUnitSyntax AnnotateClass(CompilationUnitSyntax compilationUnit, string className,
        ILocatedOpenApiElement<IOpenApiSchema> schema, IOpenApiElementRegistry elementRegistry)
    {
        var classDeclaration = compilationUnit.DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Single(p => p.Identifier.ValueText == className);

        var additionalProperties = classDeclaration.Members.OfType<PropertyDeclarationSyntax>()
            .Single(p => p.Identifier.ValueText == "AdditionalProperties");

        var annotatedClass = classDeclaration
            .ReplaceNode(additionalProperties,
                additionalProperties.AddSpecialMemberAnnotation(SpecialMembers.AdditionalProperties))
            .AddElementAnnotation(schema, elementRegistry);

        return compilationUnit.ReplaceNode(classDeclaration, annotatedClass);
    }

    private static SyntaxTree CreateSyntaxTree(ILocatedOpenApiElement<IOpenApiResponse> response,
        ILocatedOpenApiElement<IOpenApiSchema> schema, IOpenApiElementRegistry elementRegistry)
    {
        var compilationUnit = SyntaxFactory.ParseCompilationUnit("""
            public class GetThingOkResponse
            {
                public class SchemaModel
                {
                    public System.Collections.Generic.IDictionary<string, object?> AdditionalProperties { get; } =
                        new System.Collections.Generic.Dictionary<string, object?>();
                }
            }
            """);

        var additionalProperties = compilationUnit.DescendantNodes().OfType<PropertyDeclarationSyntax>().Single();
        compilationUnit = compilationUnit.ReplaceNode(additionalProperties,
            additionalProperties.AddSpecialMemberAnnotation(SpecialMembers.AdditionalProperties));

        var schemaClass = compilationUnit.DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Single(p => p.Identifier.ValueText == "SchemaModel");
        compilationUnit = compilationUnit.ReplaceNode(schemaClass,
            schemaClass.AddElementAnnotation(schema, elementRegistry));

        return CSharpSyntaxTree.Create(compilationUnit.AddElementAnnotation(response, elementRegistry));
    }

    private sealed class TestElementRegistry : IOpenApiElementRegistry
    {
        private readonly Dictionary<string, ILocatedOpenApiElement> _elements = [];

        public ILocatedOpenApiElement<T> Get<T>(string key) where T : IOpenApiElement =>
            TryGet<T>(key, out var element) ? element : throw new KeyNotFoundException();

        public bool TryGet<T>(string key, [MaybeNullWhen(false)] out ILocatedOpenApiElement<T> element) where T : IOpenApiElement
        {
            if (_elements.TryGetValue(key, out var untypedElement) && untypedElement is ILocatedOpenApiElement<T> typedElement)
            {
                element = typedElement;
                return true;
            }

            element = null!;
            return false;
        }

        public string Add<T>(ILocatedOpenApiElement<T> element) where T : IOpenApiElement
        {
            string key = Guid.NewGuid().ToString();
            _elements.Add(key, element);
            return key;
        }
    }
}
