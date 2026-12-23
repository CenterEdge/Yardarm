#nullable enable

using System.Collections.Immutable;
using System.Linq;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Xunit;
using Yardarm.Names;
using Yardarm.Serialization;
using Yardarm.Spec;

namespace Yardarm.UnitTests.Serialization;

public class PlainTextSerializerDescriptorTests
{
    [Theory]
    [InlineData("""{ "type": "string" }""")]
    [InlineData("""{ "type": "string", "contentEncoding": "base64" }""")]
    [InlineData("""{ "type": "string", "contentEncoding": "base64url" }""")]
    [InlineData("""{ "type": "string", "format": "binary" }""")]
    [InlineData("""{ "type": "string", "format": "date-time" }""")]
    [InlineData("""{ "type": "string", "format": "date" }""")]
    [InlineData("""{ "type": ["string", "null"], "format": "date" }""")]
    [InlineData("""{ "type": "string", "enum": ["a", "b"] }""")]
    [InlineData("""{ "type": "integer" }""")]
    [InlineData("""{ "type": "number" }""")]
    [InlineData("""{ "type": "boolean" }""")]
    [InlineData("""{ "type": ["string", "null"] }""")]
    public void Select_TextPlainPrimitiveSchema_ReturnsPlainText(string schemaJson)
    {
        // Act

        var result = CreateSelector().Select(MediaType("text/plain", schemaJson));

        // Assert

        result.Should().NotBeNull();
        result!.Value.Descriptor.NameSegment.Should().Be("PlainText");
        result.Value.Quality.Should().Be(0.5);
    }

    [Theory]
    [InlineData("""{ "type": "object", "properties": { "a": { "type": "string" } } }""")]
    [InlineData("""{ "type": "array", "items": { "type": "string" } }""")]
    [InlineData("""{ "oneOf": [{ "type": "string" }, { "type": "integer" }] }""")]
    [InlineData("""{ "type": "string", "allOf": [{ "maxLength": 10 }] }""")]
    [InlineData("""{ "type": "string", "anyOf": [{ "maxLength": 10 }] }""")]
    [InlineData("""{ "oneOf": [{ "type": "string", "allOf": [{ "maxLength": 10 }] }, { "type": "null" }] }""")]
    public void Select_TextPlainUnsupportedSchema_ReturnsNull(string schemaJson)
    {
        // Act

        var result = CreateSelector().Select(MediaType("text/plain", schemaJson));

        // Assert

        result.Should().BeNull();
    }

    [Theory]
    [InlineData("""{ "oneOf": [{ "type": "string" }, { "type": "integer" }] }""")]
    [InlineData("""{ "type": ["string", "integer"] }""")]
    [InlineData("""{ "oneOf": [{ "type": ["string", "integer"] }, { "type": "null" }] }""")]
    public void Select_TextPlainTypeUnion_ReturnsPlainText(string schemaJson)
    {
        // Arrange

        var settings = new YardarmGenerationSettings();
        settings.Properties["TypeUnions"] = "true";

        // Act

        var result = CreateServices(settings).GetRequiredService<ISerializerSelector>()
            .Select(MediaType("text/plain", schemaJson));

        // Assert

        result.Should().NotBeNull();
        result!.Value.Descriptor.NameSegment.Should().Be("PlainText");
    }

    [Fact]
    public void Select_TextPlainNoSchema_ReturnsNull()
    {
        // Act

        var result = CreateSelector().Select(MediaType("text/plain", null));

        // Assert

        result.Should().BeNull();
    }

    [Fact]
    public void Select_SupportsSchemaFalse_ReturnsNull()
    {
        // Arrange

        var selector = new DefaultSerializerSelector([
            new SerializerDescriptor(
                ImmutableHashSet.Create(new SerializerMediaType("application/test", 1.0)),
                "Test",
                SyntaxFactory.IdentifierName("TestSerializer"))
            {
                SupportsSchema = _ => false
            }
        ]);

        // Act

        var result = selector.Select(MediaType("application/test", """{ "type": "string" }"""));

        // Assert

        result.Should().BeNull();
    }

    [Theory]
    [InlineData("""{ "type": "string", "format": "date" }""", "date")]
    [InlineData("""{ "type": ["string", "null"], "format": "date" }""", "date")]
    [InlineData("""{ "oneOf": [{ "type": "string", "format": "full-date" }, { "type": "null" }] }""", "full-date")]
    [InlineData("""{ "type": "integer", "format": "int64" }""", "int64")]
    [InlineData("""{ "type": "string", "contentEncoding": "base64url" }""", null, "base64url")]
    [InlineData("""{ "type": ["string", "null"], "contentEncoding": "base64url" }""", null, "base64url")]
    [InlineData("""{ "type": "string", "format": "byte", "contentEncoding": "base64url" }""", "byte", "base64url")]
    public void GenerateSerializationData_TextPlainWithFormat_CreatesData(string schemaJson, string? format,
        string? contentEncoding = null)
    {
        // Arrange

        var services = CreateServices();

        // Act

        var result = PlainTextSerializationDataGenerator.Generate(
            services.GetRequiredService<ISerializerSelector>(),
            services.GetRequiredService<ISerializationNamespace>(),
            MediaType("text/plain", schemaJson));

        // Assert

        var creation = result.Should().BeOfType<ObjectCreationExpressionSyntax>().Subject;
        creation.Type.ToString().Should().EndWith(".Serialization.PlainTextSerializationData");
        creation.ArgumentList.Should().BeNull();
        creation.Initializer.Should().NotBeNull();
        string[] expected =
        [
            .. format is null ? [] : new[] { $"Format = \"{format}\"" },
            .. contentEncoding is null ? [] : new[] { $"ContentEncoding = \"{contentEncoding}\"" }
        ];
        creation.Initializer!.Expressions.Select(p => p.NormalizeWhitespace().ToString())
            .Should().Equal(expected);
    }

    [Theory]
    [InlineData("text/plain", """{ "type": "string" }""")]
    [InlineData("text/plain", """{ "type": "string", "contentEncoding": "base64" }""")]
    [InlineData("text/plain", """{ "type": "string", "contentEncoding": "base64url", "enum": ["YQ"] }""")]
    [InlineData("text/plain", """{ "type": "object", "properties": { "a": { "type": "string", "format": "date" } } }""")]
    [InlineData("application/json", """{ "type": "string", "format": "date" }""")]
    public void GenerateSerializationData_NotPlainTextOrNoFormat_ReturnsNull(string mediaType, string schemaJson)
    {
        // Arrange

        var services = CreateServices();

        // Act

        var result = PlainTextSerializationDataGenerator.Generate(
            services.GetRequiredService<ISerializerSelector>(),
            services.GetRequiredService<ISerializationNamespace>(),
            MediaType(mediaType, schemaJson));

        // Assert

        result.Should().BeNull();
    }

    private static ServiceProvider CreateServices(YardarmGenerationSettings? settings = null) =>
        new ServiceCollection()
            .AddYardarm(settings ?? new YardarmGenerationSettings(), new OpenApiDocument())
            .BuildServiceProvider();

    private static ISerializerSelector CreateSelector() =>
        CreateServices().GetRequiredService<ISerializerSelector>();

    private static ILocatedOpenApiElement<IOpenApiMediaType> MediaType(string mediaType, string? schemaJson)
    {
        string schema = schemaJson is null ? "" : "\"schema\": " + schemaJson;
        var document = OpenApiDocument.Parse($$"""
            {
              "openapi": "3.1.1",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {
                "/things": {
                  "post": {
                    "operationId": "postThing",
                    "requestBody": { "content": { "{{mediaType}}": { {{schema}} } } },
                    "responses": { "204": { "description": "No Content" } }
                  }
                }
              }
            }
            """, "json", new OpenApiReaderSettings()).Document!;

        return document.Paths.ToLocatedElements().GetOperations().GetRequestBodies().GetMediaTypes().Single();
    }
}
