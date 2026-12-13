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
    // Generated as string, which can only be sent as text
    [InlineData("""{ "type": "string", "contentEncoding": "base64url" }""", "text/plain")]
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
