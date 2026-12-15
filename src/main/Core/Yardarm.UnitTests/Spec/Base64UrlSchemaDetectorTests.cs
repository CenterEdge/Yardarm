using FluentAssertions;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Xunit;
using Yardarm.Spec;

namespace Yardarm.UnitTests.Spec;

public class Base64UrlSchemaDetectorTests
{
    [Theory]
    [InlineData("""{ "type": "string", "contentEncoding": "base64url" }""", true)]
    [InlineData("""{ "type": "string", "contentEncoding": "BASE64URL", "format": "byte" }""", true)]
    [InlineData("""{ "type": ["string", "null"], "contentEncoding": "base64url" }""", true)]
    [InlineData("""{ "oneOf": [{ "type": "string", "contentEncoding": "base64url" }, { "type": "null" }] }""", true)]
    [InlineData("""{ "oneOf": [{ "type": "null" }, { "type": "string", "contentEncoding": "base64url" }] }""", true)]
    [InlineData("""{ "oneOf": [{ "type": "string", "contentEncoding": "base64url", "enum": ["YQ"] }, { "type": "null" }] }""", false)]
    [InlineData("""{ "oneOf": [{ "type": "string", "contentEncoding": "base64" }, { "type": "null" }] }""", false)]
    [InlineData("""{ "type": "string", "contentEncoding": "base64" }""", false)]
    [InlineData("""{ "type": "string", "format": "byte" }""", false)]
    [InlineData("""{ "type": "string", "format": "base64url" }""", false)]
    [InlineData("""{ "type": "string", "contentEncoding": "base64url", "enum": ["YQ"] }""", false)]
    [InlineData("""{ "type": "string", "contentEncoding": "base64url", "x-extensible-enum": ["YQ"] }""", false)]
    public void IsBase64UrlByteArray_Schema_ReturnsExpected(string schemaJson, bool expected)
    {
        // Arrange

        IOpenApiSchema schema = ParseSchemas($$"""{ "Test": {{schemaJson}} }""").Components!.Schemas!["Test"];

        // Act

        bool result = Base64UrlSchemaDetector.IsBase64UrlByteArray(schema);

        // Assert

        result.Should().Be(expected);
    }

    private static OpenApiDocument ParseSchemas(string schemasJson) =>
        Parse($$"""
            {
              "openapi": "3.1.1",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {},
              "components": { "schemas": {{schemasJson}} }
            }
            """);

    private static OpenApiDocument Parse(string json) =>
        OpenApiDocument.Parse(json, "json", new OpenApiReaderSettings()).Document!;
}
