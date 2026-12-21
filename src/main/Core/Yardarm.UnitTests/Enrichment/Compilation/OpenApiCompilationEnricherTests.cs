using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Xunit;
using Yardarm.Enrichment;
using Yardarm.Enrichment.Compilation;
using Yardarm.Spec;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.UnitTests.Enrichment.Compilation;

public class OpenApiCompilationEnricherTests
{
    [Fact]
    public async Task EnrichAsync_TreeWithoutAnnotation_ReturnsSameSyntaxTree()
    {
        (IOpenApiElementRegistry registry, ILocatedOpenApiElement<IOpenApiSchema> schema) = await CreateRegistryAsync();

        SyntaxTree annotatedTree = CreateTree(CreateClass("Pet").AddElementAnnotation(schema, registry));
        SyntaxTree plainTree = CreateTree(CreateClass("Other"));
        var compilation = CSharpCompilation.Create("Test", [annotatedTree, plainTree]);

        var enricher = new RecordingEnricher();
        var sut = new OpenApiCompilationEnricher(registry, [enricher]);

        CSharpCompilation result = await sut.EnrichAsync(compilation, TestContext.Current.CancellationToken);

        Assert.Contains(plainTree, result.SyntaxTrees);
        Assert.DoesNotContain(annotatedTree, result.SyntaxTrees);
        Assert.Equal(["Pet"], enricher.Visited);
    }

    [Fact]
    public async Task EnrichAsync_MultipleAnnotatedNodes_EnrichesInDocumentOrder()
    {
        (IOpenApiElementRegistry registry, ILocatedOpenApiElement<IOpenApiSchema> schema) = await CreateRegistryAsync();

        SyntaxTree tree = CreateTree(
            CreateClass("First").AddElementAnnotation(schema, registry),
            CreateClass("Unannotated"),
            CreateClass("Second").AddElementAnnotation(schema, registry));
        var compilation = CSharpCompilation.Create("Test", [tree]);

        var enricher = new RecordingEnricher();
        var sut = new OpenApiCompilationEnricher(registry, [enricher]);

        CSharpCompilation result = await sut.EnrichAsync(compilation, TestContext.Current.CancellationToken);

        Assert.Equal(["First", "Second"], enricher.Visited);
        Assert.Equal(
            ["First", "Second"],
            result.SyntaxTrees.Single().GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<ClassDeclarationSyntax>()
                .Where(p => p.AttributeLists.Count > 0)
                .Select(p => p.Identifier.ValueText));
    }

    [Fact]
    public async Task EnrichAsync_TreeModifiedByEarlierEnricher_LaterEnricherSeesModifiedNodes()
    {
        (IOpenApiElementRegistry registry, ILocatedOpenApiElement<IOpenApiSchema> schema) = await CreateRegistryAsync();

        SyntaxTree tree = CreateTree(CreateClass("Pet").AddElementAnnotation(schema, registry));
        var compilation = CSharpCompilation.Create("Test", [tree]);

        var first = new RecordingEnricher();
        var second = new AttributeCountingEnricher();
        var sut = new OpenApiCompilationEnricher(registry, [second, first]);

        await sut.EnrichAsync(compilation, TestContext.Current.CancellationToken);

        Assert.Equal([1], second.AttributeCounts);
    }

    [Fact]
    public async Task EnrichAsync_MultipleAnnotationKinds_EachEnricherReceivesOnlyMatchingNodes()
    {
        (IOpenApiElementRegistry registry, ILocatedOpenApiElement<IOpenApiSchema> schema,
            ILocatedOpenApiElement<IOpenApiResponse> response) = await CreateRegistryWithResponseAsync();

        SyntaxTree tree = CreateTree(
            CreateClass("SchemaOnly").AddElementAnnotation(schema, registry),
            CreateClass("ResponseOnly").AddElementAnnotation(response, registry),
            CreateClass("Both").AddElementAnnotation(schema, registry).AddElementAnnotation(response, registry),
            CreateClass("Unannotated"));
        var compilation = CSharpCompilation.Create("Test", [tree]);

        var schemaEnricher = new RecordingEnricher();
        var responseEnricher = new ResponseRecordingEnricher();
        var sut = new OpenApiCompilationEnricher(registry, [schemaEnricher, responseEnricher]);

        await sut.EnrichAsync(compilation, TestContext.Current.CancellationToken);

        Assert.Equal(["SchemaOnly", "Both"], schemaEnricher.Visited);
        Assert.Equal(["ResponseOnly", "Both"], responseEnricher.Visited);
    }

    [Fact]
    public async Task EnrichAsync_EnricherWithMultipleElementTypes_ReceivesNodesForEachElementType()
    {
        (IOpenApiElementRegistry registry, ILocatedOpenApiElement<IOpenApiSchema> schema,
            ILocatedOpenApiElement<IOpenApiResponse> response) = await CreateRegistryWithResponseAsync();

        SyntaxTree tree = CreateTree(
            CreateClass("SchemaOnly").AddElementAnnotation(schema, registry),
            CreateClass("ResponseOnly").AddElementAnnotation(response, registry));
        var compilation = CSharpCompilation.Create("Test", [tree]);

        var enricher = new SchemaAndResponseRecordingEnricher();
        var sut = new OpenApiCompilationEnricher(registry, [enricher]);

        await sut.EnrichAsync(compilation, TestContext.Current.CancellationToken);

        Assert.Equal(["SchemaOnly"], enricher.SchemaVisited);
        Assert.Equal(["ResponseOnly"], enricher.ResponseVisited);
    }

    private static async Task<(IOpenApiElementRegistry, ILocatedOpenApiElement<IOpenApiSchema>)> CreateRegistryAsync()
    {
        (IOpenApiElementRegistry registry, ILocatedOpenApiElement<IOpenApiSchema> schema, _) =
            await CreateRegistryWithResponseAsync();

        return (registry, schema);
    }

    private static async Task<(IOpenApiElementRegistry, ILocatedOpenApiElement<IOpenApiSchema>, ILocatedOpenApiElement<IOpenApiResponse>)>
        CreateRegistryWithResponseAsync()
    {
        const string json = """
            {
              "openapi": "3.1.1",
              "info": { "title": "Test", "version": "1.0.0" },
              "paths": {},
              "components": {
                "schemas": { "Pet": { "type": "object" } },
                "responses": { "NotFound": { "description": "Not found" } }
              }
            }
            """;

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        OpenApiDocument document = await YardarmOpenApiDocument.LoadAsync(stream, TestContext.Current.CancellationToken);

        IServiceProvider services = new YardarmGenerationSettings().BuildServiceProvider(document);

        return (
            services.GetRequiredService<IOpenApiElementRegistry>(),
            document.Components!.Schemas!["Pet"].CreateRoot("Pet"),
            document.Components!.Responses!["NotFound"].CreateRoot("NotFound"));
    }

    private static ClassDeclarationSyntax CreateClass(string name) => ClassDeclaration(name);

    private static SyntaxTree CreateTree(params MemberDeclarationSyntax[] members) =>
        CSharpSyntaxTree.Create(CompilationUnit().AddMembers(members));

    private sealed class RecordingEnricher : IOpenApiSyntaxNodeEnricher<ClassDeclarationSyntax, IOpenApiSchema>
    {
        public List<string> Visited { get; } = [];

        public ClassDeclarationSyntax Enrich(ClassDeclarationSyntax target,
            OpenApiEnrichmentContext<IOpenApiSchema> context)
        {
            lock (Visited)
            {
                Visited.Add(target.Identifier.ValueText);
            }

            return target.AddAttributeLists(AttributeList(SingletonSeparatedList(Attribute(IdentifierName("Enriched")))));
        }
    }

    private sealed class ResponseRecordingEnricher : IOpenApiSyntaxNodeEnricher<ClassDeclarationSyntax, IOpenApiResponse>
    {
        public List<string> Visited { get; } = [];

        public ClassDeclarationSyntax Enrich(ClassDeclarationSyntax target,
            OpenApiEnrichmentContext<IOpenApiResponse> context)
        {
            lock (Visited)
            {
                Visited.Add(target.Identifier.ValueText);
            }

            return target;
        }
    }

    private sealed class SchemaAndResponseRecordingEnricher :
        IOpenApiSyntaxNodeEnricher<ClassDeclarationSyntax, IOpenApiSchema>,
        IOpenApiSyntaxNodeEnricher<ClassDeclarationSyntax, IOpenApiResponse>
    {
        public List<string> SchemaVisited { get; } = [];

        public List<string> ResponseVisited { get; } = [];

        IReadOnlyList<Type> IOpenApiSyntaxNodeEnricher.ElementTypes { get; } = [typeof(IOpenApiSchema), typeof(IOpenApiResponse)];

        public ClassDeclarationSyntax Enrich(ClassDeclarationSyntax target,
            OpenApiEnrichmentContext<IOpenApiSchema> context)
        {
            lock (SchemaVisited)
            {
                SchemaVisited.Add(target.Identifier.ValueText);
            }

            return target;
        }

        public ClassDeclarationSyntax Enrich(ClassDeclarationSyntax target,
            OpenApiEnrichmentContext<IOpenApiResponse> context)
        {
            lock (ResponseVisited)
            {
                ResponseVisited.Add(target.Identifier.ValueText);
            }

            return target;
        }
    }

    private sealed class AttributeCountingEnricher : IOpenApiSyntaxNodeEnricher<ClassDeclarationSyntax, IOpenApiSchema>
    {
        public Type[] ExecuteAfter { get; } = [typeof(RecordingEnricher)];

        public List<int> AttributeCounts { get; } = [];

        public ClassDeclarationSyntax Enrich(ClassDeclarationSyntax target,
            OpenApiEnrichmentContext<IOpenApiSchema> context)
        {
            lock (AttributeCounts)
            {
                AttributeCounts.Add(target.AttributeLists.Count);
            }

            return target;
        }
    }
}
