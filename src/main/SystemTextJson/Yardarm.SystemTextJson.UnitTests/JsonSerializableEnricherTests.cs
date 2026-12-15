using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Xunit;
using Yardarm.Generation;
using Yardarm.Names;
using Yardarm.Spec;
using Yardarm.SystemTextJson.Internal;

namespace Yardarm.SystemTextJson.UnitTests;

public class JsonSerializableEnricherTests
{
    [Fact]
    public async Task EnrichAsync_NoJsonSchemas_AddsJsonElementRootType()
    {
        // Arrange

        var compilationUnit = SyntaxFactory.ParseCompilationUnit("""
            public partial class ModelSerializerContext : System.Text.Json.Serialization.JsonSerializerContext
            {
            }
            """);

        var classDeclaration = compilationUnit.DescendantNodes().OfType<ClassDeclarationSyntax>().Single();
        compilationUnit = compilationUnit.ReplaceNode(classDeclaration,
            classDeclaration.WithAdditionalAnnotations(JsonSerializerContextGenerator.GeneratorAnnotation));

        var compilation = CSharpCompilation.Create("Test", [CSharpSyntaxTree.Create(compilationUnit)]);

        var enricher = new JsonSerializableEnricher(new EmptySchemaGeneratorRegistry(), new TestRootNamespace());

        // Act

        var result = await enricher.EnrichAsync(compilation, TestContext.Current.CancellationToken);

        // Assert

        var attributes = result.SyntaxTrees.Single().GetRoot()
            .DescendantNodes().OfType<ClassDeclarationSyntax>().Single()
            .AttributeLists.SelectMany(p => p.Attributes)
            .ToArray();

        attributes.Should().ContainSingle();
        attributes[0].Name.ToString().Should().EndWith("JsonSerializableAttribute");
        attributes[0].ArgumentList!.Arguments[0].Expression.ToString().Should().EndWith("typeof(global::System.Text.Json.JsonElement)");
    }

    private sealed class EmptySchemaGeneratorRegistry : ITypeGeneratorRegistry<IOpenApiSchema>
    {
        public ITypeGenerator Get(ILocatedOpenApiElement<IOpenApiSchema> element) =>
            throw new KeyNotFoundException();

        public IEnumerable<ITypeGenerator> GetAll() => [];
    }

    private sealed class TestRootNamespace : IRootNamespace
    {
        public NameSyntax Name { get; } = SyntaxFactory.IdentifierName("Test");
    }
}
