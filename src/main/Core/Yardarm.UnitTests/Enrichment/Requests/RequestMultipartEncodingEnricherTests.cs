using System.Linq;
using FluentAssertions;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Xunit;
using Yardarm.Enrichment.Requests;

namespace Yardarm.UnitTests.Enrichment.Requests;

public class RequestMultipartEncodingEnricherTests
{
    [Theory]
    [InlineData("""{ "type": "string" }""", "text/plain")]
    [InlineData("""{ "type": "string", "format": "binary" }""", "application/octet-stream")]
    [InlineData("""{ "type": "string", "format": "base64" }""", "application/octet-stream")]
    [InlineData("""{ "type": "string", "contentEncoding": "base64" }""", "application/octet-stream")]
    [InlineData("""{ "type": "string", "contentEncoding": "base64", "contentMediaType": "image/png" }""", "application/octet-stream")]
    [InlineData("""{ "contentMediaType": "image/png" }""", "application/octet-stream")]
    [InlineData("""{ "type": "string", "contentMediaType": "image/png" }""", "text/plain")]
    // MIME has no base64url Content-Transfer-Encoding, so base64url parts are sent as text
    [InlineData("""{ "type": "string", "contentEncoding": "base64url" }""", "text/plain")]
    [InlineData("""{ "type": "string", "contentEncoding": "base64", "enum": ["YQ==", "Yg=="] }""", "text/plain")]
    [InlineData("""{ "type": "string", "contentEncoding": "base64", "x-extensible-enum": ["YQ=="] }""", "text/plain")]
    [InlineData("""{ "type": "string", "format": "byte", "contentEncoding": "quoted-printable" }""", "text/plain")]
    [InlineData("""{ "type": "string", "contentEncoding": "base64", "x-extensible-enum": [] }""", "application/octet-stream")]
    [InlineData("""{ "type": "object" }""", "application/json")]
    public void SelectDefaultMediaTypes_Schema_ReturnsDefault(string schemaJson, string expected)
    {
        // Arrange

        IOpenApiSchema schema = Parse(schemaJson);

        // Act

        string[] result = RequestMultipartEncodingEnricher.SelectDefaultMediaTypes(schema)
            .Select(p => p.ToString())
            .ToArray();

        // Assert

        result.Should().Equal($"\"{expected}\"");
    }

    [Theory]
    [InlineData("""{ "type": "string", "contentEncoding": "base64" }""", true)]
    [InlineData("""{ "type": "string", "contentEncoding": "BASE64", "format": "binary" }""", true)]
    [InlineData("""{ "type": "string", "format": "byte" }""", false)]
    [InlineData("""{ "type": "string", "contentEncoding": "base64url" }""", false)]
    [InlineData("""{ "type": "string", "contentEncoding": "base64", "enum": ["YQ=="] }""", false)]
    [InlineData("""{ "type": "string", "contentEncoding": "base64", "x-extensible-enum": ["YQ=="] }""", false)]
    [InlineData("""{ "contentMediaType": "image/png" }""", false)]
    [InlineData("""{ "type": "string", "format": "byte", "contentEncoding": "quoted-printable" }""", false)]
    [InlineData("""{ "type": "string", "format": "byte", "contentEncoding": "8bit" }""", false)]
    // An empty x-extensible-enum does not generate an enum
    [InlineData("""{ "type": "string", "contentEncoding": "base64", "x-extensible-enum": [] }""", true)]
    public void IsBase64EncodedByteArray_Schema_ReturnsExpected(string schemaJson, bool expected)
    {
        // Arrange

        IOpenApiSchema schema = Parse(schemaJson);

        // Act

        bool result = RequestMultipartEncodingEnricher.IsBase64EncodedByteArray(schema);

        // Assert

        result.Should().Be(expected);
    }

    private static IOpenApiSchema Parse(string schemaJson) =>
        OpenApiDocument.Parse($$"""
            {
              "openapi": "3.1.1",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {},
              "components": { "schemas": { "Test": {{schemaJson}} } }
            }
            """, "json", new OpenApiReaderSettings()).Document!.Components!.Schemas!["Test"];
}
