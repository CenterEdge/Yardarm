using System.Linq;
using FluentAssertions;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Xunit;
using Yardarm.Enrichment.Responses;
using Yardarm.Spec;

namespace Yardarm.UnitTests.Enrichment.Responses;

public class HeaderParsingEnricherTests
{
    [Theory]
    [InlineData("""{ "type": "integer", "format": "int32" }""", "DeserializePrimitive<int>", "\"int32\"")]
    [InlineData("""{ "type": "string", "format": "date" }""", "DeserializePrimitive<System.DateTime>", "\"date\"")]
    [InlineData("""{ "type": "array", "items": { "type": "integer", "format": "int32" } }""", "DeserializeList<int>", "\"int32\"")]
    [InlineData("""{ "type": "array", "items": { "type": "string", "format": "date" } }""", "DeserializeList<System.DateTime>", "\"date\"")]
    [InlineData("""{ "type": "array", "items": { "$ref": "#/components/schemas/Date" } }""", "DeserializeList<System.DateTime>", "\"date\"")]
    [InlineData("""{ "$ref": "#/components/schemas/DateList" }""", "DeserializeList<System.DateTime>", "\"date\"")]
    [InlineData("""{ "type": "array", "format": "ignored", "items": { "type": "string" } }""", "DeserializeList<string>", "null")]
    [InlineData("""{ "type": "array" }""", "DeserializeList<object?>", "null")]
    public void GenerateMethod_Header_DeserializesWithSchemaTypeAndFormat(string schemaJson, string expectedCall,
        string expectedFormat)
    {
        // Arrange

        string documentText = $$"""
            {
              "openapi": "3.2.0",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {
                "/things": {
                  "get": {
                    "operationId": "getThings",
                    "responses": {
                      "200": {
                        "description": "OK",
                        "headers": {
                          "X-Value": { "schema": {{schemaJson}} }
                        }
                      }
                    }
                  }
                }
              },
              "components": {
                "schemas": {
                  "Date": { "type": "string", "format": "date" },
                  "DateList": { "type": "array", "items": { "$ref": "#/components/schemas/Date" } }
                }
              }
            }
            """;

        OpenApiDocument document = OpenApiDocument.Parse(documentText, "json", new OpenApiReaderSettings()).Document;
        var enricher = ActivatorUtilities.CreateInstance<HeaderParsingEnricher>(
            new YardarmGenerationSettings().BuildServiceProvider(document));

        var response = document.Paths.ToLocatedElements().GetOperations().Single()
            .GetResponseSet().GetResponses().Single();

        // Act

        MethodDeclarationSyntax method = enricher.GenerateMethod(response);

        // Assert

        var invocation = method.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Single(p => p.Expression.ToString().Contains("HeaderSerializer"));

        invocation.Expression.ToString().Should().EndWith($".HeaderSerializer.{expectedCall}");
        invocation.ArgumentList.Arguments[1].ToString().Should().Be(expectedFormat);
    }
}
