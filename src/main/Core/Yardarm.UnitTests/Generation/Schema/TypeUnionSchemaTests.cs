using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Xunit;
using Yardarm.Generation;
using Yardarm.Generation.Request;
using Yardarm.Generation.Schema;
using Yardarm.NodaTime;
using Yardarm.Spec;

namespace Yardarm.UnitTests.Generation.Schema;

public class TypeUnionSchemaTests
{
    // The second array is the order in which the cases are tried when reading
    public static TheoryData<string, string[], string[]> EligibleSchemas => new()
    {
        {
            """{ "oneOf": [{ "type": "string", "format": "uuid" }, { "type": "integer" }] }""",
            ["System.Guid", "long"], ["long", "System.Guid"]
        },
        {
            """{ "oneOf": [{ "type": "string" }, { "type": "number", "format": "integer" }] }""",
            ["string", "int"], ["int", "string"]
        },
        {
            """{ "oneOf": [{ "type": "string" }, { "type": "string", "format": "uri" }, { "type": "string", "format": "date" }] }""",
            ["string", "System.Uri", "System.DateTime"], ["System.DateTime", "System.Uri", "string"]
        },
        {
            """{ "oneOf": [{ "type": "number", "format": "float" }, { "type": "number" }, { "type": "integer" }, { "type": "integer", "format": "int32" }, { "type": "boolean" }] }""",
            ["float", "double", "long", "int", "bool"], ["bool", "int", "long", "double", "float"]
        },
        {
            """{ "type": ["string", "number"], "oneOf": [{ "type": "string", "format": "uuid" }, { "type": "integer" }] }""",
            ["System.Guid", "long"], ["long", "System.Guid"]
        },
        {
            """{ "oneOf": [{ "type": "null" }, { "type": "string" }, { "type": "integer" }] }""",
            ["string", "long"], ["long", "string"]
        },
        {
            """{ "oneOf": [{ "$ref": "#/components/schemas/Text" }, { "$ref": "#/components/schemas/Tag" }, { "$ref": "#/components/schemas/Size" }] }""",
            ["string", "Yardarm.Sdk.Models.Tag", "Yardarm.Sdk.Models.Size"],
            ["Yardarm.Sdk.Models.Size", "Yardarm.Sdk.Models.Tag", "string"]
        },
        {
            """{ "type": ["number", "string"] }""",
            ["string", "double"], ["double", "string"]
        },
        {
            """{ "type": ["integer", "string", "null"], "format": "int32" }""",
            ["string", "int"], ["int", "string"]
        },
        {
            """{ "type": ["string", "integer"], "format": "uuid" }""",
            ["System.Guid", "long"], ["long", "System.Guid"]
        },
    };

    [Theory]
    [MemberData(nameof(EligibleSchemas))]
    public async Task Generate_EligibleSchema_GeneratesUnion(string schemaJson, string[] expectedTypes, string[] expectedReadOrder)
    {
        // Arrange

        OpenApiDocument document = await LoadAsync(schemaJson);
        ITypeGenerator generator = GetGenerator(document, CreateServices(document));

        // Act

        MemberDeclarationSyntax[] result = [.. generator.Generate()];

        // Assert

        generator.TypeInfo.Name.ToString().Should().Be("Yardarm.Sdk.Models.PetId");
        generator.TypeInfo.IsGenerated.Should().BeTrue();

        var union = result.Should().ContainSingle().Which.Should().BeOfType<UnionDeclarationSyntax>().Subject;
        union.IsTypeUnion().Should().BeTrue();
        union.Identifier.ValueText.Should().Be("PetId");
        union.ParameterList!.Parameters.Select(p => p.Type!.ToString()).Should().Equal(expectedTypes);

        GetReadOrder(union).Should().Equal(expectedReadOrder);
    }

    [Fact]
    public async Task Generate_EligibleSchema_IsValidSyntax()
    {
        // Arrange

        OpenApiDocument document = await LoadAsync(
            """{ "oneOf": [{ "type": "string", "format": "uuid" }, { "type": "integer" }] }""");
        ITypeGenerator generator = GetGenerator(document, CreateServices(document));

        // Act

        string source = generator.GenerateSyntaxTree()!.GetRoot(TestContext.Current.CancellationToken)
            .NormalizeWhitespace().ToFullString();

        // Assert

        // The tree is built by hand, so ensure that it's equivalent to what the compiler parses

        var parsed = CSharpSyntaxTree.ParseText(source,
            new CSharpParseOptions(LanguageVersion.CSharp15),
            cancellationToken: TestContext.Current.CancellationToken);

        parsed.GetDiagnostics(TestContext.Current.CancellationToken).Should().BeEmpty();
        parsed.GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<UnionDeclarationSyntax>()
            .Should().ContainSingle();
        source.Should().Contain("public union PetId(System.Guid, long)");
        source.Should().Contain(
            "new Yardarm.Sdk.Serialization.Literals.TypeUnionCase<PetId, long>(Yardarm.Sdk.Serialization.Literals.TypeUnionCaseKind.Number, null, static value => new PetId(value))");
        source.Should().Contain(
            "new Yardarm.Sdk.Serialization.Literals.TypeUnionCase<PetId, System.Guid>(Yardarm.Sdk.Serialization.Literals.TypeUnionCaseKind.String, \"uuid\", static value => new PetId(value))");
    }

    [Theory]
    // Fewer than two types
    [InlineData("""{ "oneOf": [{ "type": "string" }] }""")]
    [InlineData("""{ "oneOf": [{ "type": "string" }, { "type": "null" }] }""")]
    [InlineData("""{ "type": ["string", "null"] }""")]
    // The same C# type more than once
    [InlineData("""{ "oneOf": [{ "type": "string" }, { "type": "string", "format": "email" }] }""")]
    // Alternatives which aren't simple
    [InlineData("""{ "oneOf": [{ "type": "string" }, { "$ref": "#/components/schemas/Complex" }] }""")]
    [InlineData("""{ "oneOf": [{ "type": "string" }, { "$ref": "#/components/schemas/PetId" }] }""")]
    [InlineData("""{ "oneOf": [{ "type": "string" }, { "type": "array", "items": { "type": "string" } }] }""")]
    [InlineData("""{ "oneOf": [{ "type": "string" }, { "type": ["integer", "boolean"] }] }""")]
    [InlineData("""{ "oneOf": [{ "type": "string" }, { }] }""")]
    [InlineData("""{ "oneOf": [{ "type": "integer" }, { "type": "string", "enum": ["a", "b"] }] }""")]
    [InlineData("""{ "oneOf": [{ "type": "integer" }, { "type": "string", "x-extensible-enum": ["a", "b"] }] }""")]
    [InlineData("""{ "oneOf": [{ "type": "integer" }, { "type": "string", "format": "byte" }] }""")]
    [InlineData("""{ "oneOf": [{ "type": "integer" }, { "type": "string", "contentEncoding": "base64" }] }""")]
    [InlineData("""{ "type": ["string", "object"] }""")]
    [InlineData("""{ "type": ["string", "array"], "items": { "type": "string" } }""")]
    [InlineData("""{ "type": ["string", "integer"], "contentEncoding": "base64" }""")]
    [InlineData("""{ "type": ["string", "integer"], "enum": ["a", 1] }""")]
    // Other keywords
    [InlineData("""{ "type": "string", "oneOf": [{ "type": "string" }, { "type": "integer" }] }""")]
    [InlineData("""{ "oneOf": [{ "type": "string" }, { "type": "integer" }], "allOf": [{ "maxLength": 10 }] }""")]
    [InlineData("""{ "anyOf": [{ "type": "string" }, { "type": "integer" }] }""")]
    public async Task Get_IneligibleSchema_GeneratesSameTypeAsWithoutTypeUnions(string schemaJson)
    {
        // Arrange

        OpenApiDocument document = await LoadAsync(schemaJson);

        // Act

        ITypeGenerator result = GetGenerator(document, CreateServices(document));

        // Assert

        ITypeGenerator expected = GetGenerator(document, CreateServices(document, typeUnions: false));

        result.Should().NotBeOfType<TypeUnionSchemaGenerator>();
        result.Should().BeOfType(expected.GetType());
        result.TypeInfo.Name.ToString().Should().Be(expected.TypeInfo.Name.ToString());
    }

    [Theory]
    [MemberData(nameof(EligibleSchemas))]
    public async Task Get_TypeUnionsNotEnabled_DoesNotGenerateUnion(string schemaJson, string[] expectedTypes, string[] expectedReadOrder)
    {
        // Arrange

        _ = (expectedTypes, expectedReadOrder);
        OpenApiDocument document = await LoadAsync(schemaJson);

        // Act

        ITypeGenerator result = GetGenerator(document, CreateServices(document, typeUnions: false));

        // Assert

        result.Should().NotBeOfType<TypeUnionSchemaGenerator>();
    }

    [Theory]
    [InlineData("""{ "oneOf": [{ "type": "string" }, { "type": "integer" }] }""", false)]
    [InlineData("""{ "oneOf": [{ "type": "string" }, { "type": "integer" }, { "type": "null" }] }""", true)]
    [InlineData("""{ "oneOf": [{ "type": ["string", "null"] }, { "type": "integer" }] }""", true)]
    [InlineData("""{ "oneOf": [{ "$ref": "#/components/schemas/Complex" }, { "type": "integer" }, { "type": "null" }] }""", false)]
    [InlineData("""{ "allOf": [{ "$ref": "#/components/schemas/NullableUnion" }] }""", true)]
    [InlineData("""{ "$ref": "#/components/schemas/NullableUnion" }""", true)]
    [InlineData("""{ "type": ["string", "integer"] }""", false)]
    [InlineData("""{ "type": ["string", "integer", "null"] }""", true)]
    public async Task IsNullable_MultipleTypes_ReturnsIfNullIsAllowed(string schemaJson, bool expected)
    {
        // Arrange

        OpenApiDocument document = await LoadAsync(schemaJson);

        GenerationContext context = CreateServices(document).GetRequiredService<GenerationContext>();

        // Act

        bool result = context.IsNullable(document.Components!.Schemas!["PetId"]);

        // Assert

        result.Should().Be(expected);
    }

    [Fact]
    public async Task IsNullable_TypeUnionsNotEnabled_IgnoresNullAlternative()
    {
        // Arrange

        // Changing this would send an explicit null for optional properties of existing clients

        OpenApiDocument document = await LoadAsync(
            """{ "oneOf": [{ "type": "string" }, { "type": "integer" }, { "type": "null" }] }""");
        GenerationContext context = CreateServices(document, typeUnions: false).GetRequiredService<GenerationContext>();

        // Act

        bool result = context.IsNullable(document.Components!.Schemas!["PetId"]);

        // Assert

        result.Should().BeFalse();
    }

    [Fact]
    public async Task Get_AllOfWithOnlyUnionReference_ReturnsReferencedUnion()
    {
        // Arrange

        OpenApiDocument document = await LoadAsync(
            """{ "description": "Wrapper", "allOf": [{ "$ref": "#/components/schemas/NullableUnion" }] }""");

        // Act

        ITypeGenerator result = GetGenerator(document, CreateServices(document));

        // Assert

        result.TypeInfo.Name.ToString().Should().Be("Yardarm.Sdk.Models.NullableUnion");
        result.Generate().Should().BeEmpty();
    }

    [Theory]
    [InlineData("""{ "$ref": "#/components/schemas/NullableUnion" }""", "Yardarm.Sdk.Models.NullableUnion?")]
    [InlineData("""{ "oneOf": [{ "$ref": "#/components/schemas/NullableUnion" }, { "type": "null" }] }""", "Yardarm.Sdk.Models.NullableUnion?")]
    [InlineData("""{ "type": ["string", "integer"] }""", "Yardarm.Sdk.Models.PetIdItem")]
    [InlineData("""{ "type": ["integer", "null"] }""", "long")]
    public async Task Get_Array_AnnotatesNullableUnionItems(string itemSchemaJson, string expectedItemType)
    {
        // Arrange

        OpenApiDocument document = await LoadAsync($$"""{ "type": "array", "items": {{itemSchemaJson}} }""");

        // Act

        ITypeGenerator result = GetGenerator(document, CreateServices(document));

        // Assert

        result.TypeInfo.Name.ToString().Should().EndWith($"List<{expectedItemType}>");
    }

    [Fact]
    public async Task Get_SchemaNamedValue_DoesNotConflictWithValueProperty()
    {
        // Arrange

        OpenApiDocument document = await LoadAsync("""{ "type": "string" }""");
        ITypeGeneratorRegistry<IOpenApiSchema> registry =
            CreateServices(document).GetRequiredService<ITypeGeneratorRegistry<IOpenApiSchema>>();

        // Act

        ITypeGenerator result = registry.Get(document.Components!.Schemas!["Value"].CreateRoot("Value"));

        // Assert

        result.TypeInfo.Name.ToString().Should().Be("Yardarm.Sdk.Models.ValueModel");
        result.Generate().Should().ContainSingle().Which.Should().BeOfType<UnionDeclarationSyntax>()
            .Which.Identifier.ValueText.Should().Be("ValueModel");
    }

    [Fact]
    public async Task Generate_NodaTime_UsesNodaTimeTypes()
    {
        // Arrange

        OpenApiDocument document = await LoadAsync(
            """{ "oneOf": [{ "type": "string" }, { "type": "string", "format": "date" }] }""");
        IServiceProvider services = CreateSettings(typeUnions: true)
            .AddExtension<NodaTimeExtension>()
            .BuildServiceProvider(document);

        // Act

        var union = (UnionDeclarationSyntax)GetGenerator(document, services).Generate().Single();

        // Assert

        union.ParameterList!.Parameters.Select(p => p.Type!.ToString()).Should().Equal("string", "global::NodaTime.LocalDate");
        GetReadOrder(union).Should().Equal("global::NodaTime.LocalDate", "string");
    }

    [Theory]
    [InlineData("path")]
    [InlineData("query")]
    public async Task Generate_InlineParameter_NestsUnionInRequest(string location)
    {
        // Arrange

        OpenApiDocument document = await LoadAsync("""{ "type": "string" }""", $$"""
            {
              "/pets{{(location == "path" ? "/{petId}" : "")}}": {
                "get": {
                  "operationId": "getPet",
                  "parameters": [
                    {
                      "name": "petId",
                      "in": "{{location}}",
                      "required": true,
                      "schema": { "oneOf": [{ "type": "string", "format": "uuid" }, { "type": "integer" }] }
                    }
                  ],
                  "responses": { "204": { "description": "No Content" } }
                }
              }
            }
            """);

        // Act

        ClassDeclarationSyntax request = GenerateRequest(document);

        // Assert

        request.Members.OfType<UnionDeclarationSyntax>().Should()
            .ContainSingle(p => p.Identifier.ValueText == "PetIdModel");
        request.Members.OfType<PropertyDeclarationSyntax>().Single(p => p.Identifier.ValueText == "PetId")
            .Type.ToString().Should().Be("Yardarm.Sdk.Requests.GetPetRequest.PetIdModel");
    }

    [Fact]
    public async Task Generate_QueryObject_IncludesUnionProperties()
    {
        // Arrange

        OpenApiDocument document = await LoadAsync("""{ "type": ["string", "integer"] }""", """
            {
              "/pets": {
                "get": {
                  "operationId": "getPets",
                  "parameters": [
                    {
                      "name": "filter",
                      "in": "query",
                      "schema": {
                        "type": "object",
                        "properties": {
                          "id": { "$ref": "#/components/schemas/PetId" },
                          "other": { "$ref": "#/components/schemas/Complex" }
                        }
                      }
                    }
                  ],
                  "responses": { "204": { "description": "No Content" } }
                }
              }
            }
            """);

        // Act

        ClassDeclarationSyntax request = GenerateRequest(document);

        // Assert

        string buildUri = request.Members.OfType<MethodDeclarationSyntax>()
            .Single(p => p.Identifier.ValueText == BuildUriMethodGenerator.BuildUriMethodName)
            .NormalizeWhitespace().ToString();

        buildUri.Should().Contain("SerializeProperty(Filter.Id,");
        buildUri.Should().NotContain("Filter.Other");
    }

    // Reads the type argument for the case from each TypeUnionCase<TUnion, TCase>
    private static IEnumerable<string> GetReadOrder(UnionDeclarationSyntax union) =>
        union.DescendantNodes().OfType<ObjectCreationExpressionSyntax>()
            .Select(p => p.Type).OfType<QualifiedNameSyntax>()
            .Select(p => p.Right).OfType<GenericNameSyntax>()
            .Select(p => p.TypeArgumentList.Arguments[1].ToString());

    private static ITypeGenerator GetGenerator(OpenApiDocument document, IServiceProvider services) =>
        services.GetRequiredService<ITypeGeneratorRegistry<IOpenApiSchema>>()
            .Get(document.Components!.Schemas!["PetId"].CreateRoot("PetId"));

    private static ClassDeclarationSyntax GenerateRequest(OpenApiDocument document) =>
        CreateServices(document).GetRequiredService<ITypeGeneratorRegistry>()
            .Get(document.Paths.ToLocatedElements().GetOperations().Single())
            .Generate().OfType<ClassDeclarationSyntax>().First();

    private static YardarmGenerationSettings CreateSettings(bool typeUnions)
    {
        var settings = new YardarmGenerationSettings();
        settings.Properties["TypeUnions"] = typeUnions.ToString();
        return settings;
    }

    private static IServiceProvider CreateServices(OpenApiDocument document, bool typeUnions = true) =>
        CreateSettings(typeUnions).BuildServiceProvider(document);

    private static async Task<OpenApiDocument> LoadAsync(string valueSchemaJson, string pathsJson = "{}")
    {
        string json = $$"""
            {
              "openapi": "3.1.1",
              "info": { "title": "Test", "version": "1.0.0" },
              "paths": {{pathsJson}},
              "components": {
                "schemas": {
                  "PetId": {{valueSchemaJson}},
                  "Text": { "type": "string" },
                  "Value": { "type": ["string", "integer"] },
                  "NullableUnion": { "oneOf": [{ "type": "string" }, { "type": "integer" }, { "type": "null" }] },
                  "Size": { "type": "string", "enum": ["small", "large"] },
                  "Tag": { "type": "string", "x-extensible-enum": ["a", "b"] },
                  "Complex": { "type": "object", "properties": { "a": { "type": "string" } } }
                }
              }
            }
            """;

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return await YardarmOpenApiDocument.LoadAsync(stream, TestContext.Current.CancellationToken);
    }
}
