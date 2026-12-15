using System;
using System.Linq;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using NuGet.Frameworks;
using Xunit;
using Yardarm.Generation;
using Yardarm.Generation.Request;
using Yardarm.Names;
using Yardarm.Spec;

namespace Yardarm.UnitTests.Generation.Request;

public class BuildUriMethodGeneratorTests
{
    private const string ColorSchema = """
        {
          "type": "object",
          "properties": {
            "r": { "type": "integer", "format": "int32" },
            "label": { "type": "string" },
            "nested": { "type": "object", "properties": { "x": { "type": "string" } } },
            "tags": { "type": "array", "items": { "type": "string" } }
          }
        }
        """;

    private const string OtherSchemas = """
        "Shade": {
          "allOf": [
            { "$ref": "#/components/schemas/Color" },
            { "type": "object", "properties": { "alpha": { "type": "integer" } } }
          ]
        },
        "Choice": {
          "type": "object",
          "properties": { "kind": { "type": "string" } },
          "oneOf": [
            { "type": "object", "properties": { "a": { "type": "string" } } },
            { "type": "object", "properties": { "b": { "type": "string" } } }
          ]
        },
        "Measured": {
          "type": "object",
          "properties": { "r": { "type": "integer", "format": "int32" } },
          "additionalProperties": { "type": "string", "format": "date" }
        },
        "Loose": {
          "type": "object",
          "properties": { "r": { "type": "integer", "format": "int32" } },
          "additionalProperties": { "type": "object", "properties": { "x": { "type": "string" } } }
        }
        """;

    private const string ColorProperties =
        "Color is null ? null : new global::System.Collections.Generic.KeyValuePair<string, string?>[] " +
        "{ new global::System.Collections.Generic.KeyValuePair<string, string?>(\"r\", " +
        "Yardarm.Sdk.Serialization.QueryStringBuilder.SerializeProperty(Color.R, \"int32\")), " +
        "new global::System.Collections.Generic.KeyValuePair<string, string?>(\"label\", " +
        "Yardarm.Sdk.Serialization.QueryStringBuilder.SerializeProperty(Color.Label, null)) }";

    [Theory]
    [InlineData("\"style\": \"form\", \"explode\": true", "true", ",")]
    [InlineData("\"style\": \"form\", \"explode\": false", "false", ",")]
    [InlineData("\"style\": \"spaceDelimited\", \"explode\": false", "false", "%20")]
    [InlineData("\"style\": \"spaceDelimited\", \"explode\": true", "false", "%20")]
    [InlineData("\"style\": \"pipeDelimited\", \"explode\": false", "false", "|")]
    [InlineData("\"style\": \"pipeDelimited\", \"explode\": true", "false", "|")]
    public void Generate_ObjectQueryParameter_AppendsObject(string styleAndExplode, string explode, string delimiter)
    {
        // Act

        string[] result = GenerateBody($$"""
            { "name": "color", "in": "query", {{styleAndExplode}}, "schema": { "$ref": "#/components/schemas/Color" } }
            """);

        // Assert

        result.Should().Contain(
            $"queryStringBuilder.AppendObject(\"color\", {ColorProperties}, {explode}, \"{delimiter}\", false, null);");
    }

    [Fact]
    public void Generate_ObjectQueryParameterDefaultStyle_ExplodesAsForm()
    {
        // Act

        string[] result = GenerateBody("""
            { "name": "color", "in": "query", "schema": { "$ref": "#/components/schemas/Color" } }
            """);

        // Assert

        result.Should().Contain(
            $"queryStringBuilder.AppendObject(\"color\", {ColorProperties}, true, \",\", false, null);");
    }

    [Fact]
    public void Generate_ObjectQueryParameterAllowReserved_PassesAllowReserved()
    {
        // Act

        string[] result = GenerateBody("""
            { "name": "color", "in": "query", "style": "pipeDelimited", "allowReserved": true, "schema": { "$ref": "#/components/schemas/Color" } }
            """);

        // Assert

        result.Should().Contain(
            $"queryStringBuilder.AppendObject(\"color\", {ColorProperties}, false, \"|\", true, null);");
    }

    [Fact]
    public void Generate_DictionaryQueryParameter_AppendsDictionaryWithFormat()
    {
        // Act

        string[] result = GenerateBody("""
            { "name": "dates", "in": "query", "style": "spaceDelimited", "schema": { "type": "object", "additionalProperties": { "type": "string", "format": "date" } } }
            """);

        // Assert

        result.Should().Contain("queryStringBuilder.AppendObject(\"dates\", Dates, false, \"%20\", false, \"date\");");
    }

    [Fact]
    public void Generate_PrimitiveQueryParameter_AppendsPrimitive()
    {
        // Act

        string[] result = GenerateBody("""
            { "name": "count", "in": "query", "style": "form", "schema": { "type": "integer", "format": "int32" } }
            """);

        // Assert

        result.Should().Contain("queryStringBuilder.AppendPrimitive(\"count\", Count, false, \"int32\");");
    }

    [Theory]
    [InlineData("spaceDelimited", "%20")]
    [InlineData("pipeDelimited", "|")]
    [InlineData("form", ",")]
    public void Generate_ArrayQueryParameter_AppendsList(string style, string delimiter)
    {
        // Act

        string[] result = GenerateBody($$"""
            { "name": "ids", "in": "query", "style": "{{style}}", "explode": false, "schema": { "type": "array", "items": { "type": "string" } } }
            """);

        // Assert

        result.Should().Contain($"queryStringBuilder.AppendList(\"ids\", Ids, false, \"{delimiter}\", false, null);");
    }

    [Fact]
    public void Generate_ArrayQueryParameterWithItemFormat_PassesItemFormat()
    {
        // Act

        string[] result = GenerateBody("""
            { "name": "dates", "in": "query", "style": "form", "explode": true, "schema": { "type": "array", "items": { "type": "string", "format": "date" } } }
            """);

        // Assert

        result.Should().Contain("queryStringBuilder.AppendList(\"dates\", Dates, true, \",\", false, \"date\");");
    }

    [Theory]
    [InlineData("simple", "Yardarm.Sdk.Serialization.PathSegmentStyle.Simple")]
    [InlineData("label", "Yardarm.Sdk.Serialization.PathSegmentStyle.Label")]
    [InlineData("matrix", "Yardarm.Sdk.Serialization.PathSegmentStyle.Matrix")]
    public void Generate_LegacyArrayPathParameterWithItemFormat_PassesItemFormat(string style, string styleExpression)
    {
        // Act

        string[] result = GeneratePathBody($$"""
            { "name": "dates", "in": "path", "required": true, "style": "{{style}}", "schema": { "type": "array", "items": { "type": "string", "format": "date" } } }
            """, "netstandard2.0");

        // Assert

        result.Should().ContainMatch(
            $"*Yardarm.Sdk.Serialization.PathSegmentSerializer.SerializeList(\"dates\", Dates, {styleExpression}, false, \"date\")*");
    }

    [Fact]
    public void Generate_LegacyPrimitivePathParameter_PassesFormat()
    {
        // Act

        string[] result = GeneratePathBody("""
            { "name": "dates", "in": "path", "required": true, "schema": { "type": "string", "format": "date" } }
            """, "netstandard2.0");

        // Assert

        result.Should().ContainMatch(
            "*Yardarm.Sdk.Serialization.PathSegmentSerializer.Serialize(\"dates\", Dates, Yardarm.Sdk.Serialization.PathSegmentStyle.Simple, \"date\")*");
    }

    [Theory]
    [InlineData("simple", false, "{Dates:date}")]
    [InlineData("label", false, "{Dates, 1:date}")]
    [InlineData("matrix", false, "{Dates, 7:datesdate}")]
    [InlineData("matrix", true, "{Dates, -7:datesdate}")]
    public void Generate_ModernArrayPathParameterWithItemFormat_PassesItemFormat(string style, bool explode, string expected)
    {
        // Act

        string[] result = GeneratePathBody($$"""
            { "name": "dates", "in": "path", "required": true, "style": "{{style}}", "explode": {{(explode ? "true" : "false")}}, "schema": { "type": "array", "items": { "type": "string", "format": "date" } } }
            """, "net10.0");

        // Assert

        result.Should().ContainMatch($"*$\"things/{expected}\"*");
    }

    [Fact]
    public void Generate_ModernPrimitivePathParameter_PassesFormat()
    {
        // Act

        string[] result = GeneratePathBody("""
            { "name": "dates", "in": "path", "required": true, "schema": { "type": "string", "format": "date" } }
            """, "net10.0");

        // Assert

        result.Should().ContainMatch("*$\"things/{Dates:date}\"*");
    }

    private const string NullableDateArraySchema =
        "{ \"oneOf\": [ { \"type\": \"array\", \"items\": { \"type\": \"string\", \"format\": \"date\" } }, { \"type\": \"null\" } ] }";

    [Fact]
    public void Generate_NullableArrayQueryParameter_AppendsListWithItemFormat()
    {
        // Act

        string[] result = GenerateBody($$"""
            { "name": "dates", "in": "query", "style": "form", "explode": true, "schema": {{NullableDateArraySchema}} }
            """);

        // Assert

        result.Should().Contain("queryStringBuilder.AppendList(\"dates\", Dates, true, \",\", false, \"date\");");
    }

    [Fact]
    public void Generate_NullablePrimitiveQueryParameter_AppendsPrimitiveWithFormat()
    {
        // Act

        string[] result = GenerateBody("""
            { "name": "date", "in": "query", "schema": { "oneOf": [ { "type": "string", "format": "date" }, { "type": "null" } ] } }
            """);

        // Assert

        result.Should().Contain("queryStringBuilder.AppendPrimitive(\"date\", Date, false, \"date\");");
    }

    [Theory]
    [InlineData("simple", "Yardarm.Sdk.Serialization.PathSegmentStyle.Simple")]
    [InlineData("label", "Yardarm.Sdk.Serialization.PathSegmentStyle.Label")]
    [InlineData("matrix", "Yardarm.Sdk.Serialization.PathSegmentStyle.Matrix")]
    public void Generate_LegacyNullableArrayPathParameter_SerializesListWithItemFormat(string style, string styleExpression)
    {
        // Act

        string[] result = GeneratePathBody($$"""
            { "name": "dates", "in": "path", "required": true, "style": "{{style}}", "schema": {{NullableDateArraySchema}} }
            """, "netstandard2.0");

        // Assert

        result.Should().ContainMatch(
            $"*Yardarm.Sdk.Serialization.PathSegmentSerializer.SerializeList(\"dates\", Dates, {styleExpression}, false, \"date\")*");
    }

    [Theory]
    [InlineData("simple", false, "{Dates:date}")]
    [InlineData("label", false, "{Dates, 1:date}")]
    [InlineData("matrix", false, "{Dates, 7:datesdate}")]
    [InlineData("matrix", true, "{Dates, -7:datesdate}")]
    public void Generate_ModernNullableArrayPathParameter_PassesItemFormat(string style, bool explode, string expected)
    {
        // Act

        string[] result = GeneratePathBody($$"""
            { "name": "dates", "in": "path", "required": true, "style": "{{style}}", "explode": {{(explode ? "true" : "false")}}, "schema": {{NullableDateArraySchema}} }
            """, "net10.0");

        // Assert

        result.Should().ContainMatch($"*$\"things/{expected}\"*");
    }

    [Fact]
    public void Generate_ModernNullableBase64UrlArrayPathParameter_SerializesListWithContentEncoding()
    {
        // Act

        string[] result = GeneratePathBody("""
            { "name": "dates", "in": "path", "required": true, "schema": { "oneOf": [ { "type": "array", "items": { "type": "string", "contentEncoding": "base64url" } }, { "type": "null" } ] } }
            """, "net10.0");

        // Assert

        result.Should().ContainMatch(
            "*Yardarm.Sdk.Serialization.PathSegmentSerializer.SerializeList(\"dates\", Dates, Yardarm.Sdk.Serialization.PathSegmentStyle.Simple, false, new Yardarm.Sdk.Serialization.Literals.LiteralSchemaFormat(null, \"base64url\"))*");
    }

    [Theory]
    [InlineData("Shade")]
    [InlineData("Choice")]
    public void Generate_ComposedObjectQueryParameter_AppendsPrimitive(string schemaName)
    {
        // Act

        string[] result = GenerateBody($$"""
            { "name": "color", "in": "query", "schema": { "$ref": "#/components/schemas/{{schemaName}}" } }
            """);

        // Assert

        result.Should().Contain("queryStringBuilder.AppendPrimitive(\"color\", Color, false, null);");
    }

    [Fact]
    public void Generate_ObjectQueryParameterWithAdditionalProperties_AppendsAdditionalProperties()
    {
        // Act

        string[] result = GenerateBody("""
            { "name": "measured", "in": "query", "schema": { "$ref": "#/components/schemas/Measured" } }
            """);

        // Assert

        result.Should().Contain(
            "queryStringBuilder.AppendObject(\"measured\", Measured is null ? null : " +
            "Yardarm.Sdk.Serialization.QueryStringBuilder.SerializeProperties(" +
            "new global::System.Collections.Generic.KeyValuePair<string, string?>[] " +
            "{ new global::System.Collections.Generic.KeyValuePair<string, string?>(\"r\", " +
            "Yardarm.Sdk.Serialization.QueryStringBuilder.SerializeProperty(Measured.R, \"int32\")) }, " +
            "Measured.AdditionalProperties, \"date\"), true, \",\", false, null);");
    }

    [Fact]
    public void Generate_ObjectQueryParameterWithNonPrimitiveAdditionalProperties_OmitsAdditionalProperties()
    {
        // Act

        string[] result = GenerateBody("""
            { "name": "loose", "in": "query", "schema": { "$ref": "#/components/schemas/Loose" } }
            """);

        // Assert

        result.Should().Contain(
            "queryStringBuilder.AppendObject(\"loose\", Loose is null ? null : " +
            "new global::System.Collections.Generic.KeyValuePair<string, string?>[] " +
            "{ new global::System.Collections.Generic.KeyValuePair<string, string?>(\"r\", " +
            "Yardarm.Sdk.Serialization.QueryStringBuilder.SerializeProperty(Loose.R, \"int32\")) }, true, \",\", false, null);");
    }

    private static string[] GenerateBody(string parameter) => GenerateBody(parameter, "/things", null);

    private static string[] GeneratePathBody(string parameter, string targetFramework) =>
        GenerateBody(parameter, "/things/{dates}", targetFramework);

    private static string[] GenerateBody(string parameter, string path, string? targetFramework)
    {
        string documentText = $$"""
            {
              "openapi": "3.1.0",
              "info": { "title": "Test", "version": "1.0" },
              "components": { "schemas": { "Color": {{ColorSchema}}, {{OtherSchemas}} } },
              "paths": {
                "{{path}}": {
                  "get": {
                    "operationId": "getThings",
                    "parameters": [ {{parameter}} ],
                    "responses": { "204": { "description": "No content" } }
                  }
                }
              }
            }
            """;

        OpenApiDocument document = OpenApiDocument.Parse(documentText, "json", new OpenApiReaderSettings()).Document;
        IServiceProvider serviceProvider = new YardarmGenerationSettings().BuildServiceProvider(document);
        var operation = document.Paths.ToLocatedElements().GetOperations().Single();

        var context = serviceProvider.GetRequiredService<GenerationContext>();
        if (targetFramework is not null)
        {
            context.CurrentTargetFramework = NuGetFramework.Parse(targetFramework);
        }

        var generator = new BuildUriMethodGenerator(
            context,
            serviceProvider.GetRequiredService<ISerializationNamespace>(),
            serviceProvider.GetRequiredService<IRequestsNamespace>());

        var method = (MethodDeclarationSyntax)generator.Generate(operation, null).Single();

        return method.Body!.Statements
            .Select(p => p.NormalizeWhitespace().ToFullString())
            .ToArray();
    }
}
