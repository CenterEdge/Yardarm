using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Xunit;
using Yardarm.Generation;
using Yardarm.Generation.MediaType;
using Yardarm.Generation.Request;
using Yardarm.Generation.Response;
using Yardarm.Names;
using Yardarm.Serialization;
using Yardarm.Spec;

namespace Yardarm.UnitTests.Generation.Request;

public class AddHeadersMethodGeneratorTests
{
    private const string Accept = "requestMessage.Headers.Accept.Add(new global::System.Net.Http.Headers.MediaTypeWithQualityHeaderValue(";

    private static readonly Dictionary<string, double> Qualities = new()
    {
        ["application/json"] = 1.0,
        ["application/jsonl"] = 0.95,
        ["text/json"] = 0.9,
        ["application/*+json"] = 0,
        ["text/plain"] = 0.5,
    };

    [Fact]
    public void Generate_SingleMediaType_SingleAccept()
    {
        string[] result = GenerateAccept("""
            "200": { "description": "OK", "content": { "application/json": { "schema": { "type": "string" } } } }
            """);

        result.Should().Equal($"{Accept}\"application/json\", 1));");
    }

    [Fact]
    public void Generate_MultipleMediaTypes_OrderedByQualityExcludingUnsupported()
    {
        string[] result = GenerateAccept("""
            "200": {
              "description": "OK",
              "content": {
                "text/json": { "schema": { "type": "string" } },
                "application/xml": { "schema": { "type": "string" } },
                "application/*+json": { "schema": { "type": "string" } },
                "application/json": { "schema": { "type": "string" } },
                "application/jsonl": { "schema": { "type": "string" } }
              }
            }
            """);

        result.Should().Equal(
            $"{Accept}\"application/json\", 1));",
            $"{Accept}\"application/jsonl\", 0.95));",
            $"{Accept}\"text/json\", 0.9));");
    }

    [Fact]
    public void Generate_MediaTypeAcrossResponses_Deduplicated()
    {
        string[] result = GenerateAccept("""
            "200": { "description": "OK", "content": { "text/json": { "schema": { "type": "string" } } } },
            "400": { "description": "Bad", "content": { "text/json": { "schema": { "type": "string" } }, "application/json": { "schema": { "type": "string" } } } }
            """);

        result.Should().Equal(
            $"{Accept}\"application/json\", 1));",
            $"{Accept}\"text/json\", 0.9));");
    }

    [Fact]
    public void Generate_BinaryOnly_FallsBackToSelectorWithoutQuality()
    {
        string[] result = GenerateAccept("""
            "200": { "description": "OK", "content": { "application/octet-stream": { "schema": { "type": "string", "format": "binary" } } } }
            """);

        result.Should().Equal($"{Accept}\"application/octet-stream\"));");
    }

    [Fact]
    public void Generate_RawBinaryContentMediaType_FallsBackToSelectorWithoutQuality()
    {
        string[] result = GenerateAccept("""
            "200": { "description": "OK", "content": { "image/png": { "schema": { "contentMediaType": "image/png" } } } }
            """);

        result.Should().Equal($"{Accept}\"image/png\"));");
    }

    [Fact]
    public void Generate_StringContentMediaTypeWithoutSerializer_NoAccept()
    {
        string[] result = GenerateAccept("""
            "200": { "description": "OK", "content": { "image/png": { "schema": { "type": "string", "contentMediaType": "image/png" } } } }
            """);

        result.Should().BeEmpty();
    }

    [Fact]
    public void Generate_ContentEncodingBase64WithoutSerializer_NoAccept()
    {
        string[] result = GenerateAccept("""
            "200": { "description": "OK", "content": { "image/png": { "schema": { "type": "string", "contentEncoding": "base64" } } } }
            """);

        result.Should().BeEmpty();
    }

    [Fact]
    public void GenerateGetBody_RawBinaryContentMediaType_ReadsStream()
    {
        string result = GenerateGetBody("""
            "200": { "description": "OK", "content": { "application/octet-stream": { "schema": { "contentMediaType": "application/octet-stream" } } } }
            """);

        result.Should().Contain("ReadAsStreamAsync(").And.NotContain("DeserializeAsync<");
    }

    [Fact]
    public void GenerateGetBody_JsonBase64UrlBody_NoSerializationData()
    {
        // JSON bodies get base64url from a converter on the property or type, not from serialization data
        string result = GenerateGetBody("""
            "200": { "description": "OK", "content": { "application/json": { "schema": { "type": "string", "contentEncoding": "base64url" } } } }
            """);

        result.Should().Contain("DeserializeAsync<byte[]>(").And.NotContain("serializationData:");
    }

    private const string Binary = """{ "type": "string", "format": "binary" }""";

    [Fact]
    public void Generate_BinaryWithoutSerializerAndBinaryPlainText_AcceptsBothInSpecOrder()
    {
        string[] result = GenerateAccept($$"""
            "200": { "description": "OK", "content": { "text/csv": { "schema": {{Binary}} }, "text/plain": { "schema": {{Binary}} } } }
            """);

        result.Should().Equal(
            $"{Accept}\"text/csv\", 0.5));",
            $"{Accept}\"text/plain\", 0.5));");
    }

    [Fact]
    public void GenerateGetBody_BinaryWithoutSerializerAndBinaryPlainText_ReadsStream()
    {
        // The body type is the same raw Stream whichever media type the server returns
        string result = GenerateGetBody($$"""
            "200": { "description": "OK", "content": { "text/csv": { "schema": {{Binary}} }, "text/plain": { "schema": {{Binary}} } } }
            """);

        result.Should().Contain("ValueTask<global::System.IO.Stream>");
    }

    [Fact]
    public void Generate_JsonAndBinaryInSameResponse_AcceptsOnlyJson()
    {
        // The body is the JSON model, which a raw binary body can't be read as
        string[] result = GenerateAccept($$"""
            "200": { "description": "OK", "content": { "application/json": { "schema": { "$ref": "#/components/schemas/Thing" } }, "text/csv": { "schema": {{Binary}} } } }
            """);

        result.Should().Equal($"{Accept}\"application/json\", 1));");
    }

    [Fact]
    public void Generate_JsonResponseAndBinaryOnlyResponse_AcceptsBinaryBelowJson()
    {
        string[] result = GenerateAccept($$"""
            "200": { "description": "OK", "content": { "application/json": { "schema": { "$ref": "#/components/schemas/Thing" } } } },
            "404": { "description": "Not Found", "content": { "text/csv": { "schema": {{Binary}} } } }
            """);

        result.Should().Equal(
            $"{Accept}\"application/json\", 1));",
            $"{Accept}\"text/csv\", 0.5));");
    }

    [Fact]
    public void Generate_BinaryEnumWithoutSerializer_ExcludedBecauseBodyIsNotStream()
    {
        // A binary string with an enum generates an enum, which is deserialized rather than read as a raw Stream
        string[] result = GenerateAccept("""
            "200": { "description": "OK", "content": { "application/json": { "schema": { "$ref": "#/components/schemas/BinaryEnum" } }, "text/csv": { "schema": { "$ref": "#/components/schemas/BinaryEnum" } } } }
            """);

        result.Should().Equal($"{Accept}\"application/json\", 1));");
    }

    [Fact]
    public void Generate_MultipleBinaryWithoutSerializer_FallsBackToSingleSelectedWithoutQuality()
    {
        string[] result = GenerateAccept($$"""
            "200": { "description": "OK", "content": { "text/csv": { "schema": {{Binary}} }, "application/octet-stream": { "schema": {{Binary}} } } }
            """);

        result.Should().Equal($"{Accept}\"text/csv\"));");
    }

    [Fact]
    public void Generate_NonBinaryWithoutSerializerInStreamResponse_AcceptsBoth()
    {
        // The body is read as a raw Stream, so any media type the response offers is readable
        string[] result = GenerateAccept($$"""
            "200": { "description": "OK", "content": { "text/csv": { "schema": { "type": "string" } }, "text/plain": { "schema": {{Binary}} } } }
            """);

        result.Should().Equal(
            $"{Accept}\"text/csv\", 0.5));",
            $"{Accept}\"text/plain\", 0.5));");
    }

    [Fact]
    public void Generate_StreamResponseWithZeroQualitySerializer_ExcludesIt()
    {
        // application/*+json has a serializer at quality 0, which marks it as not to be requested
        string[] result = GenerateAccept($$"""
            "200": { "description": "OK", "content": { "application/json": { "schema": {{Binary}} }, "application/*+json": { "schema": {{Binary}} } } }
            """);

        result.Should().Equal($"{Accept}\"application/json\", 1));");
    }

    [Fact]
    public void Generate_NonBinaryWithoutSerializerInDeserializedResponse_ExcludesIt()
    {
        // The string body is deserialized by Content-Type, and text/csv has no serializer
        string[] result = GenerateAccept("""
            "200": { "description": "OK", "content": { "application/json": { "schema": { "type": "string" } }, "text/csv": { "schema": { "type": "string" } } } }
            """);

        result.Should().Equal($"{Accept}\"application/json\", 1));");
    }

    [Fact]
    public void Generate_StreamResponseWithSerializedMediaType_KeepsSerializerQuality()
    {
        string[] result = GenerateAccept($$"""
            "200": { "description": "OK", "content": { "text/csv": { "schema": {{Binary}} }, "application/json": { "schema": {{Binary}} } } }
            """);

        result.Should().Equal(
            $"{Accept}\"application/json\", 1));",
            $"{Accept}\"text/csv\", 0.5));");
    }

    [Fact]
    public void Generate_NoContent_NoAccept()
    {
        string[] result = GenerateAccept("""
            "204": { "description": "No Content" }
            """);

        result.Should().BeEmpty();
    }

    private const string ThingArray = """{ "type": "array", "items": { "$ref": "#/components/schemas/Thing" } }""";
    private const string ThingObject = """{ "$ref": "#/components/schemas/Thing" }""";

    private static string ThingResponse(string jsonSchema) => $$"""
        "200": {
          "description": "OK",
          "content": {
            "application/json": { "schema": {{jsonSchema}} },
            "application/jsonl": { "itemSchema": { "$ref": "#/components/schemas/Thing" } }
          }
        }
        """;

    [Fact]
    public void Generate_JsonArrayAndJsonLinesSameBodyType_AcceptsBoth()
    {
        string[] result = GenerateAccept(ThingResponse(ThingArray));

        result.Should().Equal(
            $"{Accept}\"application/json\", 1));",
            $"{Accept}\"application/jsonl\", 0.95));");
    }

    [Fact]
    public void Generate_JsonObjectAndJsonLinesDifferentBodyType_AcceptsOnlySelected()
    {
        string[] result = GenerateAccept(ThingResponse(ThingObject));

        result.Should().Equal($"{Accept}\"application/json\", 1));");
    }

    [Fact]
    public void GenerateGetBody_JsonArrayAndJsonLinesSameBodyType_DeserializesSequence()
    {
        string result = GenerateGetBody(ThingResponse(ThingArray));

        result.Should().Contain("DeserializeSequenceAsync<").And.NotContain("DeserializeAsync<");
    }

    [Fact]
    public void GenerateGetBody_JsonObjectAndJsonLinesDifferentBodyType_Deserializes()
    {
        string result = GenerateGetBody(ThingResponse(ThingObject));

        result.Should().Contain("DeserializeAsync<").And.NotContain("DeserializeSequenceAsync<");
    }

    [Theory]
    [InlineData("""{ "type": "string", "format": "date" }""", "SerializePrimitive", "\"date\"")]
    [InlineData("""{ "type": "integer", "format": "int32" }""", "SerializePrimitive", "\"int32\"")]
    [InlineData("""{ "type": "array", "items": { "type": "string", "format": "date" } }""", "SerializeList", "\"date\"")]
    [InlineData("""{ "type": "string", "contentEncoding": "base64url" }""", "SerializePrimitive", "new Yardarm.Sdk.Serialization.Literals.LiteralSchemaFormat(null, \"base64url\")")]
    [InlineData("""{ "type": "string", "format": "byte", "contentEncoding": "base64url" }""", "SerializePrimitive", "new Yardarm.Sdk.Serialization.Literals.LiteralSchemaFormat(\"byte\", \"base64url\")")]
    [InlineData("""{ "type": "string", "contentEncoding": "base64" }""", "SerializePrimitive", "null")]
    [InlineData("""{ "type": "array", "items": { "type": "string", "contentEncoding": "base64url" } }""", "SerializeList", "new Yardarm.Sdk.Serialization.Literals.LiteralSchemaFormat(null, \"base64url\")")]
    [InlineData("""{ "type": "array", "items": { "$ref": "#/components/schemas/Date" } }""", "SerializeList", "\"date\"")]
    [InlineData("""{ "$ref": "#/components/schemas/DateList" }""", "SerializeList", "\"date\"")]
    [InlineData("""{ "type": "array", "format": "ignored", "items": { "type": "string" } }""", "SerializeList", "null")]
    [InlineData("""{ "type": "array" }""", "SerializeList", "null")]
    public void Generate_HeaderParameter_SerializesWithSchemaFormat(string schemaJson, string expectedMethod,
        string expectedFormat)
    {
        string[] result = GenerateHeaders(schemaJson);

        result.Should().ContainSingle().Which.Should()
            .StartWith("requestMessage.Headers.Add(\"X-Value\", ")
            .And.EndWith($".HeaderSerializer.{expectedMethod}(XValue, {expectedFormat}));");
    }

    private static (OpenApiDocument Document, IServiceProvider ServiceProvider, PriorityMediaTypeSelector Selector, ILocatedOpenApiElement<OpenApiOperation> Operation) Load(
        string responses, string parameters = "[]")
    {
        string documentText = $$"""
            {
              "openapi": "3.2.0",
              "info": { "title": "Test", "version": "1.0" },
              "components": {
                "schemas": {
                  "Thing": { "type": "object", "properties": { "id": { "type": "integer" } } },
                  "Date": { "type": "string", "format": "date" },
                  "BinaryEnum": { "type": "string", "format": "binary", "enum": ["a", "b"] },
                  "DateList": { "type": "array", "items": { "$ref": "#/components/schemas/Date" } }
                }
              },
              "paths": {
                "/things": {
                  "get": {
                    "operationId": "getThings",
                    "parameters": {{parameters}},
                    "responses": { {{responses}} }
                  }
                }
              }
            }
            """;

        OpenApiDocument document = OpenApiDocument.Parse(documentText, "json", new OpenApiReaderSettings()).Document;
        IServiceProvider serviceProvider = new YardarmGenerationSettings().BuildServiceProvider(document);
        var operation = document.Paths.ToLocatedElements().GetOperations().Single();

        return (document, serviceProvider, new PriorityMediaTypeSelector(new StubSerializerSelector()), operation);
    }

    private static string[] GenerateAccept(string responses) =>
        GenerateStatements(responses);

    private static string[] GenerateHeaders(string schemaJson) =>
        GenerateStatements(
            """
            "204": { "description": "No Content" }
            """,
            $$"""[ { "name": "X-Value", "in": "header", "required": true, "schema": {{schemaJson}} } ]""")
            .Where(p => p.Contains("HeaderSerializer"))
            .ToArray();

    private static string[] GenerateStatements(string responses, string parameters = "[]")
    {
        var (_, serviceProvider, selector, operation) = Load(responses, parameters);

        var generator = new AddHeadersMethodGenerator(
            serviceProvider.GetRequiredService<IRequestsNamespace>(),
            selector,
            new StubSerializerSelector(),
            serviceProvider.GetRequiredService<GenerationContext>(),
            serviceProvider.GetRequiredService<INameFormatterSelector>(),
            serviceProvider.GetRequiredService<ISerializationNamespace>(),
            new DefaultResponseBodyResolver(selector, new StubSerializerSelector(), serviceProvider.GetRequiredService<GenerationContext>()));

        var method = (MethodDeclarationSyntax)generator.Generate(operation, null).Single();

        return method.Body!.Statements
            .Select(p => p.NormalizeWhitespace().ToFullString())
            .ToArray();
    }

    private static string GenerateGetBody(string responses)
    {
        var (_, serviceProvider, selector, operation) = Load(responses);

        var serializerSelector = new StubSerializerSelector();
        var context = serviceProvider.GetRequiredService<GenerationContext>();

        var generator = new GetBodyMethodGenerator(
            selector,
            serializerSelector,
            context,
            serviceProvider.GetRequiredService<ISerializationNamespace>(),
            new DefaultResponseBodyResolver(selector, serializerSelector, context));

        var response = operation.GetResponseSet().GetResponses().Single();

        return generator.Generate(response, "GetThingsResponse").Single().NormalizeWhitespace().ToFullString();
    }

    private sealed class StubSerializerSelector : ISerializerSelector
    {
        public SerializerDescriptorWithPriority? Select(ILocatedOpenApiElement<IOpenApiMediaType> mediaType) =>
            Qualities.TryGetValue(mediaType.Key, out double quality)
                ? new SerializerDescriptorWithPriority { Quality = quality }
                : null;
    }
}
