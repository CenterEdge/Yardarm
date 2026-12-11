using System.Linq;
using FluentAssertions;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Xunit;
using Yardarm.Generation;
using Yardarm.Spec;

namespace Yardarm.UnitTests.Generation.Request;

public class RequestTypeGeneratorTests
{
    [Fact]
    public void Generate_InlineEnumOperationParameter_DeclaresEnumNestedInRequest()
    {
        // Arrange

        const string documentText = """
            {
              "openapi": "3.0.1",
              "info": { "title": "Test", "version": "1" },
              "paths": {
                "/pictures/{type}": {
                  "get": {
                    "operationId": "getPicture",
                    "parameters": [
                      { "name": "type", "in": "path", "required": true, "schema": { "type": "string", "enum": ["person", "logo"] } }
                    ],
                    "responses": { "204": { "description": "No Content" } }
                  }
                }
              }
            }
            """;

        (ITypeGeneratorRegistry registry, OpenApiDocument document) = CreateRegistry(documentText);
        var operation = document.Paths.ToLocatedElements().GetOperations().Single();

        // Act

        var request = GenerateRequest(registry, operation);

        // Assert

        request.Members.OfType<EnumDeclarationSyntax>().Should()
            .ContainSingle(p => p.Identifier.ValueText == "TypeModel");
        GetPropertyType(request, "Type").Should().Be("Test.Client.Requests.GetPictureRequest.TypeModel");
    }

    [Fact]
    public void Generate_InlineEnumArrayOperationParameter_DeclaresItemEnumNestedInRequest()
    {
        // Arrange

        const string documentText = """
            {
              "openapi": "3.0.1",
              "info": { "title": "Test", "version": "1" },
              "paths": {
                "/pictures": {
                  "get": {
                    "operationId": "getPictures",
                    "parameters": [
                      {
                        "name": "types",
                        "in": "query",
                        "schema": { "type": "array", "items": { "type": "string", "enum": ["person", "logo"] } }
                      }
                    ],
                    "responses": { "204": { "description": "No Content" } }
                  }
                }
              }
            }
            """;

        (ITypeGeneratorRegistry registry, OpenApiDocument document) = CreateRegistry(documentText);
        var operation = document.Paths.ToLocatedElements().GetOperations().Single();

        // Act

        var request = GenerateRequest(registry, operation);

        // Assert

        var enumName = request.Members.OfType<EnumDeclarationSyntax>().Should().ContainSingle().Subject
            .Identifier.ValueText;
        GetPropertyType(request, "Types").Should()
            .Be($"global::System.Collections.Generic.List<Test.Client.Requests.GetPicturesRequest.{enumName}>");
    }

    [Fact]
    public void Generate_InlineEnumPathItemParameter_DeclaresEnumNestedInEachRequest()
    {
        // Arrange

        const string documentText = """
            {
              "openapi": "3.0.1",
              "info": { "title": "Test", "version": "1" },
              "paths": {
                "/pictures/{type}": {
                  "parameters": [
                    { "name": "type", "in": "path", "required": true, "schema": { "type": "string", "enum": ["person", "logo"] } }
                  ],
                  "get": {
                    "operationId": "getPicture",
                    "responses": { "204": { "description": "No Content" } }
                  },
                  "delete": {
                    "operationId": "deletePicture",
                    "responses": { "204": { "description": "No Content" } }
                  }
                }
              }
            }
            """;

        (ITypeGeneratorRegistry registry, OpenApiDocument document) = CreateRegistry(documentText);
        var operations = document.Paths.ToLocatedElements().GetOperations().ToList();

        // Act

        var requests = operations.Select(p => GenerateRequest(registry, p)).ToList();

        // Assert

        requests.Should().HaveCount(2).And.AllSatisfy(request =>
        {
            request.Members.OfType<EnumDeclarationSyntax>().Should()
                .ContainSingle(p => p.Identifier.ValueText == "TypeModel");
            GetPropertyType(request, "Type").Should()
                .Be($"Test.Client.Requests.{request.Identifier.ValueText}.TypeModel");
        });
    }

    [Fact]
    public void Generate_ComponentParameterWithInlineEnum_ReferencesParametersNamespace()
    {
        // Arrange

        const string documentText = """
            {
              "openapi": "3.0.1",
              "info": { "title": "Test", "version": "1" },
              "paths": {
                "/pictures/{type}": {
                  "get": {
                    "operationId": "getPicture",
                    "parameters": [ { "$ref": "#/components/parameters/type" } ],
                    "responses": { "204": { "description": "No Content" } }
                  }
                }
              },
              "components": {
                "parameters": {
                  "type": { "name": "type", "in": "path", "required": true, "schema": { "type": "string", "enum": ["person", "logo"] } }
                }
              }
            }
            """;

        (ITypeGeneratorRegistry registry, OpenApiDocument document) = CreateRegistry(documentText);
        var operation = document.Paths.ToLocatedElements().GetOperations().Single();
        var parameter = document.Components!.Parameters!.Single();

        // Act

        var request = GenerateRequest(registry, operation);
        var parameterClass = registry.Get(parameter.Value.CreateRoot(parameter.Key)).Generate()
            .OfType<ClassDeclarationSyntax>().Single();

        // Assert

        request.Members.OfType<EnumDeclarationSyntax>().Should().BeEmpty();
        var enumName = parameterClass.Members.OfType<EnumDeclarationSyntax>().Should().ContainSingle().Subject
            .Identifier.ValueText;
        GetPropertyType(request, "Type").Should()
            .Be($"Test.Client.Requests.Parameters.{parameterClass.Identifier.ValueText}.{enumName}");
    }

    private static (ITypeGeneratorRegistry Registry, OpenApiDocument Document) CreateRegistry(string documentText)
    {
        OpenApiDocument document = OpenApiDocument.Parse(documentText, "json", new OpenApiReaderSettings()).Document;
        var registry = new YardarmGenerationSettings("Test.Client")
            .BuildServiceProvider(document)
            .GetRequiredService<ITypeGeneratorRegistry>();

        return (registry, document);
    }

    private static ClassDeclarationSyntax GenerateRequest(ITypeGeneratorRegistry registry,
        ILocatedOpenApiElement<OpenApiOperation> operation) =>
        registry.Get(operation).Generate().OfType<ClassDeclarationSyntax>().First();

    private static string GetPropertyType(ClassDeclarationSyntax request, string propertyName) =>
        request.Members.OfType<PropertyDeclarationSyntax>()
            .Single(p => p.Identifier.ValueText == propertyName)
            .Type.ToString();
}
