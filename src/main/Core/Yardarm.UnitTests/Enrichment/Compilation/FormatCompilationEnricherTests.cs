using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using Yardarm.Enrichment.Compilation;

namespace Yardarm.UnitTests.Enrichment.Compilation;

public class FormatCompilationEnricherTests
{
    private const string ConditionalSource =
        """
        namespace Test { public class Registry {
        #if NET6_0_OR_GREATER
        public void Modern() { }
        #endif
        } }
        """;

    private const string PlainSource = "namespace Test { public class Plain { public void Method() { } } }";

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task EnrichAsync_ConditionalDirectivesAcrossTargetFrameworks_UsesActiveBranchOfEachFramework(
        bool firstHasSymbol, bool secondHasSymbol)
    {
        var cache = new FormattedSyntaxCache();
        FormatCompilationEnricher sut = CreateEnricher(cache);

        await sut.EnrichAsync(CreateCompilation(ConditionalSource, firstHasSymbol), TestContext.Current.CancellationToken);
        CSharpCompilation result = await sut.EnrichAsync(CreateCompilation(ConditionalSource, secondHasSymbol),
            TestContext.Current.CancellationToken);

        bool hasModernMethod = GetMethodNames(result).Contains("Modern");
        Assert.Equal(secondHasSymbol, hasModernMethod);
    }

    [Fact]
    public async Task EnrichAsync_SameTextForSecondTargetFramework_ReusesFormattedRoot()
    {
        var cache = new FormattedSyntaxCache();
        FormatCompilationEnricher sut = CreateEnricher(cache);
        var firstFrameworkAnnotation = new SyntaxAnnotation("FirstFramework");

        CSharpCompilation firstInput = CreateCompilation(PlainSource, hasSymbol: false);
        SyntaxTree firstTree = firstInput.SyntaxTrees.Single();
        firstInput = firstInput.ReplaceSyntaxTree(firstTree,
            firstTree.WithRootAndOptions(firstTree.GetRoot().WithAdditionalAnnotations(firstFrameworkAnnotation),
                firstTree.Options));

        await sut.EnrichAsync(firstInput, TestContext.Current.CancellationToken);
        CSharpCompilation result = await sut.EnrichAsync(CreateCompilation(PlainSource, hasSymbol: true),
            TestContext.Current.CancellationToken);

        // The second input has no annotation, so it is only present if the root formatted for the first input was reused
        Assert.True(result.SyntaxTrees.Single().GetRoot().HasAnnotation(firstFrameworkAnnotation));
    }

    [Fact]
    public async Task EnrichAsync_ConditionalDirectives_DoesNotCache()
    {
        var cache = new FormattedSyntaxCache();
        FormatCompilationEnricher sut = CreateEnricher(cache);

        await sut.EnrichAsync(CreateCompilation(ConditionalSource, hasSymbol: false), TestContext.Current.CancellationToken);

        Assert.False(cache.TryGet(ConditionalSource, out _));
    }

    [Fact]
    public void TryAdd_RootWithConditionalDirectives_ReturnsFalse()
    {
        var cache = new FormattedSyntaxCache();
        SyntaxNode root = CSharpSyntaxTree.ParseText(ConditionalSource).GetRoot();

        bool result = cache.TryAdd(ConditionalSource, root);

        Assert.False(result);
        Assert.False(cache.TryGet(ConditionalSource, out _));
    }

    [Fact]
    public void TryAdd_RootWithoutConditionalDirectives_ReturnsTrue()
    {
        var cache = new FormattedSyntaxCache();
        SyntaxNode root = CSharpSyntaxTree.ParseText(PlainSource).GetRoot();

        bool result = cache.TryAdd(PlainSource, root);

        Assert.True(result);
        Assert.True(cache.TryGet(PlainSource, out _));
    }

    private static FormatCompilationEnricher CreateEnricher(FormattedSyntaxCache cache)
    {
        var settings = new YardarmGenerationSettings("Test")
        {
            EmbedAllSources = true,
            TargetFrameworkMonikers = ["netstandard2.0", "net8.0"]
        };

        return new FormatCompilationEnricher(settings, cache, NullLogger<FormatCompilationEnricher>.Instance);
    }

    private static CSharpCompilation CreateCompilation(string source, bool hasSymbol)
    {
        CSharpParseOptions options = CSharpParseOptions.Default
            .WithPreprocessorSymbols(hasSymbol ? ["NET6_0_OR_GREATER"] : ImmutableArray<string>.Empty);

        return CSharpCompilation.Create("Test", [CSharpSyntaxTree.ParseText(source, options, path: "Test.cs")]);
    }

    private static string[] GetMethodNames(CSharpCompilation compilation) =>
        compilation.SyntaxTrees.Single()
            .GetRoot()
            .DescendantNodes()
            .OfType<MethodDeclarationSyntax>()
            .Select(static p => p.Identifier.ValueText)
            .ToArray();
}
