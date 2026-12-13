using System;
using FluentAssertions;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Xunit;
using Yardarm.Spec;

namespace Yardarm.UnitTests.Spec;

public class OpenApiSchemaContentExtensionsTests
{
    [Theory]
    [InlineData("""{ "type": "string" }""", nameof(BinaryContentKind.None))]
    [InlineData("""{ "type": "string", "format": "date" }""", nameof(BinaryContentKind.None))]
    [InlineData("""{ "type": "string", "format": "byte" }""", nameof(BinaryContentKind.Base64))]
    [InlineData("""{ "type": "string", "format": "binary" }""", nameof(BinaryContentKind.Binary))]
    [InlineData("""{ "type": "string", "contentEncoding": "base64" }""", nameof(BinaryContentKind.Base64))]
    [InlineData("""{ "type": "string", "contentEncoding": "BASE64" }""", nameof(BinaryContentKind.Base64))]
    [InlineData("""{ "type": "string", "contentEncoding": "base64url" }""", nameof(BinaryContentKind.Base64Url))]
    [InlineData("""{ "type": "string", "contentEncoding": "BASE64URL" }""", nameof(BinaryContentKind.Base64Url))]
    [InlineData("""{ "type": "string", "contentEncoding": "quoted-printable" }""", nameof(BinaryContentKind.None))]
    [InlineData("""{ "type": "string", "contentMediaType": "text/plain" }""", nameof(BinaryContentKind.None))]
    [InlineData("""{ "type": "string", "contentMediaType": "image/png" }""", nameof(BinaryContentKind.None))]
    [InlineData("""{ "type": ["string", "null"], "contentMediaType": "image/png" }""", nameof(BinaryContentKind.None))]
    [InlineData("""{ "type": "string", "contentEncoding": "base64", "contentMediaType": "image/png" }""", nameof(BinaryContentKind.Base64))]
    [InlineData("""{ "type": "string", "format": "binary", "contentEncoding": "base64" }""", nameof(BinaryContentKind.Base64))]
    [InlineData("""{ "type": "string", "format": "byte", "contentEncoding": "base64url" }""", nameof(BinaryContentKind.Base64Url))]
    [InlineData("""{ "type": "string", "format": "byte", "contentEncoding": "quoted-printable" }""", nameof(BinaryContentKind.Base64))]
    [InlineData("""{ "type": "string", "format": "binary", "contentEncoding": "8bit" }""", nameof(BinaryContentKind.Binary))]
    [InlineData("""{ "type": "string", "format": "byte", "contentMediaType": "image/png" }""", nameof(BinaryContentKind.Base64))]
    [InlineData("""{ "contentMediaType": "image/png" }""", nameof(BinaryContentKind.Binary))]
    [InlineData("""{ "contentMediaType": "application/octet-stream" }""", nameof(BinaryContentKind.Binary))]
    [InlineData("""{ }""", nameof(BinaryContentKind.None))]
    [InlineData("""{ "contentMediaType": "image/png", "contentEncoding": "base64" }""", nameof(BinaryContentKind.None))]
    [InlineData("""{ "contentMediaType": "image/png", "properties": { "a": { "type": "string" } } }""", nameof(BinaryContentKind.None))]
    [InlineData("""{ "contentMediaType": "image/png", "anyOf": [{ "type": "string" }] }""", nameof(BinaryContentKind.None))]
    [InlineData("""{ "type": "integer", "format": "byte" }""", nameof(BinaryContentKind.None))]
    [InlineData("""{ "type": "object", "contentMediaType": "image/png" }""", nameof(BinaryContentKind.None))]
    public void GetBinaryContentKind_Schema_ReturnsKind(string schemaJson, string expected)
    {
        // Arrange

        OpenApiDocument document = Parse(schemaJson);

        // Act

        BinaryContentKind result = document.Components!.Schemas!["Test"].GetBinaryContentKind();

        // Assert

        result.Should().Be(Enum.Parse<BinaryContentKind>(expected));
    }

    [Fact]
    public void GetBinaryContentKind_Reference_UsesTarget()
    {
        // Arrange

        OpenApiDocument document = Parse("""{ "type": "string", "contentEncoding": "base64" }""");
        var reference = new OpenApiSchemaReference("Test", document);

        // Act

        BinaryContentKind result = reference.GetBinaryContentKind();

        // Assert

        result.Should().Be(BinaryContentKind.Base64);
        reference.ContentEncoding.Should().Be("base64");
    }

    [Fact]
    public void ContentMediaType_Present_ReturnsValue()
    {
        // Arrange

        OpenApiDocument document = Parse("""{ "type": "string", "contentMediaType": "image/png" }""");

        // Act

        string result = document.Components!.Schemas!["Test"].ContentMediaType;

        // Assert

        result.Should().Be("image/png");
    }

    private static OpenApiDocument Parse(string schemaJson) =>
        OpenApiDocument.Parse($$"""
            {
              "openapi": "3.1.1",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {},
              "components": { "schemas": { "Test": {{schemaJson}} } }
            }
            """, "json", new OpenApiReaderSettings()).Document!;
}
