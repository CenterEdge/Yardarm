using System;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Xunit;
using Yardarm.Generation;
using Yardarm.Generation.Schema;
using Yardarm.Spec;

namespace Yardarm.UnitTests.Generation.Schema;

public class StringSchemaGeneratorTests
{
    [Theory]
    [InlineData("""{ "type": "string" }""", "string")]
    [InlineData("""{ "type": "string", "format": "date-time" }""", "System.DateTimeOffset")]
    [InlineData("""{ "type": "string", "format": "byte" }""", "byte[]")]
    [InlineData("""{ "type": "string", "format": "binary" }""", "global::System.IO.Stream")]
    [InlineData("""{ "type": "string", "contentEncoding": "base64" }""", "byte[]")]
    [InlineData("""{ "type": "string", "contentEncoding": "BASE64" }""", "byte[]")]
    [InlineData("""{ "type": "string", "contentEncoding": "base64url" }""", "byte[]")]
    [InlineData("""{ "type": "string", "contentEncoding": "BASE64URL" }""", "byte[]")]
    [InlineData("""{ "type": "string", "contentEncoding": "quoted-printable" }""", "string")]
    [InlineData("""{ "type": "string", "contentMediaType": "image/png" }""", "string")]
    [InlineData("""{ "type": "string", "contentMediaType": "application/json" }""", "string")]
    [InlineData("""{ "type": "string", "format": "date-time", "contentMediaType": "text/plain" }""", "System.DateTimeOffset")]
    [InlineData("""{ "contentMediaType": "image/png" }""", "global::System.IO.Stream")]
    [InlineData("""{ "type": "string", "contentEncoding": "base64", "contentMediaType": "image/png" }""", "byte[]")]
    [InlineData("""{ "type": "string", "format": "binary", "contentEncoding": "base64" }""", "byte[]")]
    [InlineData("""{ "type": "string", "format": "byte", "contentMediaType": "image/png" }""", "byte[]")]
    [InlineData("""{ "type": "string", "format": "byte", "contentEncoding": "base64url" }""", "byte[]")]
    [InlineData("""{ "type": "string", "format": "binary", "contentEncoding": "base64url" }""", "byte[]")]
    [InlineData("""{ "type": "string", "format": "date-time", "contentEncoding": "quoted-printable" }""", "System.DateTimeOffset")]
    [InlineData("""{ "type": "string", "format": "uuid", "contentEncoding": "8bit" }""", "System.Guid")]
    [InlineData("""{ "type": "string", "format": "byte", "contentEncoding": "quoted-printable" }""", "byte[]")]
    public void TypeInfo_Schema_MapsType(string schemaJson, string expectedType)
    {
        // Arrange

        var (registry, schema) = Load(schemaJson);

        // Act

        ITypeGenerator generator = registry.Get(schema);

        // Assert

        generator.Should().BeOfType<StringSchemaGenerator>();
        generator.TypeInfo.Name.ToString().Should().Be(expectedType);
    }

    [Fact]
    public void Get_EnumWithContentEncoding_StaysEnum()
    {
        // Arrange

        var (registry, schema) = Load("""{ "type": "string", "contentEncoding": "base64", "enum": ["YQ==", "Yg=="] }""");

        // Act

        ITypeGenerator generator = registry.Get(schema);

        // Assert

        generator.Should().BeOfType<EnumSchemaGenerator>();
    }

    private static (ITypeGeneratorRegistry<IOpenApiSchema> Registry, ILocatedOpenApiElement<IOpenApiSchema> Schema) Load(string schemaJson)
    {
        OpenApiDocument document = OpenApiDocument.Parse($$"""
            {
              "openapi": "3.1.1",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {},
              "components": { "schemas": { "Test": {{schemaJson}} } }
            }
            """, "json", new OpenApiReaderSettings()).Document!;

        IServiceProvider serviceProvider = new YardarmGenerationSettings().BuildServiceProvider(document);
        var registry = serviceProvider.GetRequiredService<ITypeGeneratorRegistry<IOpenApiSchema>>();

        return (registry, document.Components!.Schemas!["Test"].CreateRoot("Test"));
    }
}
