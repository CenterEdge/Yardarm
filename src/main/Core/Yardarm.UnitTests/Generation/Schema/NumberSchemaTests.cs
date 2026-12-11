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

public class NumberSchemaTests
{
    public static TheoryData<string, string, string> Formats => new()
    {
        // integer
        { "integer", null, "long" },
        { "integer", "int8", "sbyte" },
        { "integer", "uint8", "byte" },
        { "integer", "byte", "byte" },
        { "integer", "int16", "short" },
        { "integer", "uint16", "ushort" },
        { "integer", "int32", "int" },
        { "integer", "integer", "int" },
        { "integer", "int", "int" },
        { "integer", "uint32", "uint" },
        { "integer", "int64", "long" },
        { "integer", "uint64", "ulong" },
        { "integer", "unknown", "long" },

        // number
        { "number", null, "double" },
        { "number", "double", "double" },
        { "number", "float", "float" },
        { "number", "decimal", "decimal" },
        { "number", "unknown", "double" },
        // Integer formats apply to the number data type, which includes integer
        { "number", "int8", "sbyte" },
        { "number", "uint8", "byte" },
        { "number", "int16", "short" },
        { "number", "uint16", "ushort" },
        { "number", "int32", "int" },
        { "number", "uint32", "uint" },
        { "number", "int64", "long" },
        { "number", "uint64", "ulong" },
    };

    [Theory]
    [MemberData(nameof(Formats))]
    public async Task TypeInfo_Format_MapsToType(string type, string format, string expectedType)
    {
        // Arrange

        string formatJson = format is null ? "" : $""", "format": "{format}" """;
        OpenApiDocument document = await LoadAsync($$"""
            {
              "Value": { "type": "{{type}}"{{formatJson}} }
            }
            """);
        var registry = CreateRegistry(document);

        // Act

        var generator = registry.Get(document.Components!.Schemas!["Value"].CreateRoot("Value"));

        // Assert

        generator.Should().BeOfType<NumberSchemaGenerator>();
        generator.TypeInfo.Name.ToString().Should().Be(expectedType);
        generator.TypeInfo.IsGenerated.Should().BeFalse();
        generator.GenerateSyntaxTree().Should().BeNull();
    }

    [Theory]
    [InlineData("int8", "sbyte")]
    [InlineData("uint8", "byte")]
    [InlineData("int16", "short")]
    [InlineData("uint16", "ushort")]
    [InlineData("int32", "int")]
    [InlineData("uint32", "uint")]
    [InlineData("int64", "long")]
    [InlineData("uint64", "ulong")]
    public async Task Generate_PropertiesWithIntegerFormat_UseSizedType(string format, string expectedType)
    {
        // Arrange

        OpenApiDocument document = await LoadAsync($$"""
            {
              "Holder": {
                "type": "object",
                "required": [ "value", "list" ],
                "properties": {
                  "value": { "type": "integer", "format": "{{format}}" },
                  "list": { "type": "array", "items": { "type": "integer", "format": "{{format}}" } }
                }
              }
            }
            """);
        var registry = CreateRegistry(document);

        // Act

        SyntaxTree tree = registry.Get(document.Components!.Schemas!["Holder"].CreateRoot("Holder"))
            .GenerateSyntaxTree();

        // Assert

        tree.Should().NotBeNull();
        GetPropertyType(tree!, "Value").Should().Be(expectedType);
        GetPropertyType(tree!, "List").Should().EndWith($"List<{expectedType}>");
    }

    private static string GetPropertyType(SyntaxTree tree, string propertyName) =>
        tree.GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<PropertyDeclarationSyntax>()
            .Single(p => p.Identifier.ValueText == propertyName)
            .Type.ToString();

    private static ITypeGeneratorRegistry<IOpenApiSchema> CreateRegistry(OpenApiDocument document) =>
        new YardarmGenerationSettings().BuildServiceProvider(document)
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
