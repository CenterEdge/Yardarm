using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Xunit;
using Yardarm.Generation;
using Yardarm.Generation.Schema;
using Yardarm.Spec;

namespace Yardarm.UnitTests.Generation.Schema;

public class EnumSchemaTests
{
    [Fact]
    public async Task Generate_StringEnum_AddsLiteralConverterAttribute()
    {
        // Arrange

        OpenApiDocument document = await LoadAsync("""
            {
              "Status": { "type": "string", "enum": ["in-progress", "done"] }
            }
            """);
        var registry = CreateRegistry(document);
        var generator = registry.Get(document.Components!.Schemas!["Status"].CreateRoot("Status"));

        // Act

        var members = generator.Generate().ToList();

        // Assert

        generator.Should().BeOfType<EnumSchemaGenerator>();

        var enumDeclaration = members.OfType<EnumDeclarationSyntax>().Should().ContainSingle().Subject;
        enumDeclaration.AttributeLists
            .SelectMany(p => p.Attributes)
            .Select(p => p.NormalizeWhitespace().ToString())
            .Should().Contain("Test.Serialization.Literals.LiteralConverter(typeof(StatusLiteralConverter))");
    }

    [Fact]
    public async Task Generate_StringEnum_GeneratesLiteralConverterWithWireValues()
    {
        // Arrange

        OpenApiDocument document = await LoadAsync("""
            {
              "Status": { "type": "string", "enum": ["in-progress", "done"] }
            }
            """);
        var registry = CreateRegistry(document);
        var generator = registry.Get(document.Components!.Schemas!["Status"].CreateRoot("Status"));

        // Act

        var members = generator.Generate().ToList();

        // Assert

        var converter = members.OfType<ClassDeclarationSyntax>().Should().ContainSingle().Subject;
        converter.Identifier.ValueText.Should().Be("StatusLiteralConverter");
        converter.Modifiers.Select(p => p.ValueText).Should().Equal("internal", "sealed");
        converter.BaseList!.Types.Single().ToString().Should()
            .Be("Test.Serialization.Literals.Converters.EnumLiteralConverter<Test.Models.Status>");

        string getWireValue = converter.Members.OfType<MethodDeclarationSyntax>()
            .Single(p => p.Identifier.ValueText == "GetWireValue")
            .NormalizeWhitespace().ToString();
        getWireValue.Should().Contain("Test.Models.Status.InProgress => \"in-progress\"");
        getWireValue.Should().Contain("Test.Models.Status.Done => \"done\"");
        getWireValue.Should().Contain("_ => null");

        string parseWireValue = converter.Members.OfType<MethodDeclarationSyntax>()
            .Single(p => p.Identifier.ValueText == "ParseWireValue")
            .NormalizeWhitespace().ToString();
        parseWireValue.Should().Contain("\"in-progress\" => Test.Models.Status.InProgress");
        parseWireValue.Should().Contain("\"done\" => Test.Models.Status.Done");
        parseWireValue.Should().Contain("_ => null");
    }

    [Fact]
    public async Task Generate_NestedEnum_GeneratesSiblingLiteralConverter()
    {
        // Arrange

        OpenApiDocument document = await LoadAsync("""
            {
              "Pet": {
                "type": "object",
                "properties": {
                  "status": { "type": "string", "enum": ["in-progress", "done"] }
                }
              }
            }
            """);
        var registry = CreateRegistry(document);
        var generator = registry.Get(document.Components!.Schemas!["Pet"].CreateRoot("Pet"));

        // Act

        var pet = generator.Generate().OfType<ClassDeclarationSyntax>().Single();

        // Assert

        var enumDeclaration = pet.Members.OfType<EnumDeclarationSyntax>().Should().ContainSingle().Subject;
        var converter = pet.Members.OfType<ClassDeclarationSyntax>()
            .Should().ContainSingle(p => p.Identifier.ValueText == enumDeclaration.Identifier.ValueText + "LiteralConverter")
            .Subject;
        converter.BaseList!.Types.Single().ToString().Should()
            .Be($"Test.Serialization.Literals.Converters.EnumLiteralConverter<Test.Models.Pet.{enumDeclaration.Identifier.ValueText}>");
    }

    private static ITypeGeneratorRegistry<IOpenApiSchema> CreateRegistry(OpenApiDocument document) =>
        new YardarmGenerationSettings("Test").BuildServiceProvider(document)
            .GetRequiredService<ITypeGeneratorRegistry<IOpenApiSchema>>();

    private static async Task<OpenApiDocument> LoadAsync(string schemasJson)
    {
        string json = $$"""
            {
              "openapi": "3.1.1",
              "info": { "title": "Test", "version": "1.0.0" },
              "paths": {},
              "components": { "schemas": {{schemasJson}} }
            }
            """;

        await using var stream = new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));
        return await YardarmOpenApiDocument.LoadAsync(stream, TestContext.Current.CancellationToken);
    }
}
