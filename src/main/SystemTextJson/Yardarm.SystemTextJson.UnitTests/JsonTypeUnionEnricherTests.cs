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
using Yardarm.Enrichment;
using Yardarm.Generation;
using Yardarm.Spec;

namespace Yardarm.SystemTextJson.UnitTests;

public class JsonTypeUnionEnricherTests
{
    [Fact]
    public async Task Enrich_TypeUnion_AddsConverterAttribute()
    {
        // Arrange

        const string json = """
            {
              "openapi": "3.1.1",
              "info": { "title": "Test", "version": "1.0.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "PetId": { "oneOf": [{ "type": "string", "format": "uuid" }, { "type": "integer" }] }
                }
              }
            }
            """;

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        OpenApiDocument document = await YardarmOpenApiDocument.LoadAsync(stream, TestContext.Current.CancellationToken);

        var settings = new YardarmGenerationSettings().AddExtension<SystemTextJsonExtension>();
        settings.Properties["TypeUnions"] = "true";

        var services = settings.BuildServiceProvider(document);
        ILocatedOpenApiElement<IOpenApiSchema> element = document.Components!.Schemas!["PetId"].CreateRoot("PetId");
        var union = (UnionDeclarationSyntax)services.GetRequiredService<ITypeGeneratorRegistry<IOpenApiSchema>>()
            .Get(element).Generate().Single();

        var enricher = services.GetServices<IOpenApiSyntaxNodeEnricher>()
            .OfType<JsonTypeUnionEnricher>().Single();

        // Act

        UnionDeclarationSyntax result = enricher.Enrich(union,
            new OpenApiEnrichmentContext<IOpenApiSchema>(CSharpCompilation.Create("Test"), union.SyntaxTree, element, union));

        // Assert

        result.AttributeLists.SelectMany(p => p.Attributes).Select(p => p.NormalizeWhitespace().ToString())
            .Should().ContainSingle(p => p.Contains("JsonConverter"))
            .Which.Should().Contain(".JsonTypeUnionConverter<PetId, PetId.__UnionCases>)");
    }
}
