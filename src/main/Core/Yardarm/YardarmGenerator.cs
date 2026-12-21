using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi;
using NuGet.Frameworks;
using NuGet.ProjectModel;
using Yardarm.Enrichment;
using Yardarm.Enrichment.Compilation;
using Yardarm.Generation;
using Yardarm.Packaging;
using Yardarm.Packaging.Internal;

namespace Yardarm
{
    /// <summary>
    /// Generator creates an assembly from an OpenApiDocument.
    /// </summary>
    public class YardarmGenerator : YardarmProcessor
    {
        private readonly ILogger<YardarmGenerator> _logger;

        /// <summary>
        /// Generator creates an assembly from an OpenApiDocument.
        /// </summary>
        public YardarmGenerator(OpenApiDocument document, YardarmGenerationSettings settings)
            : base(settings, settings.BuildServiceProvider(document))
        {
            _logger = ServiceProvider.GetRequiredService<ILogger<YardarmGenerator>>();
        }

        public async Task<YardarmGenerationResult> EmitAsync(CancellationToken cancellationToken = default)
        {
            var toDispose = new List<IDisposable>();
            try
            {
                var context = ServiceProvider.GetRequiredService<GenerationContext>();
                var stopwatch = new Stopwatch();

                await PerformRestoreAsync(context, Settings.NoRestore, cancellationToken);

                var compilationResults = new List<YardarmCompilationResult>();

                if (Settings.TargetFrameworkMonikers.Length == 1)
                {
                    stopwatch.Restart();

                    var targetFramework = NuGetFramework.Parse(Settings.TargetFrameworkMonikers[0]);

                    // Perform the compilation
                    var (emitResult, additionalDiagnostics) = await BuildForTargetFrameworkAsync(
                        context, targetFramework,
                        Settings.DllOutput, Settings.PdbOutput, Settings.XmlDocumentationOutput, Settings.ReferenceAssemblyOutput,
                        cancellationToken).ConfigureAwait(false);

                    compilationResults.Add(new(targetFramework, emitResult,
                        Settings.DllOutput, Settings.PdbOutput, Settings.XmlDocumentationOutput, Settings.ReferenceAssemblyOutput,
                        additionalDiagnostics));

                    stopwatch.Stop();
                    _logger.LogInformation("{framework} Compilation completed in {elapsed}ms", targetFramework.GetShortFolderName(), stopwatch.ElapsedMilliseconds);
                }
                else
                {
                    if (Settings.NuGetOutput is null)
                    {
                        throw new InvalidOperationException(
                            "Targeting multiple frameworks is only supported with NuGet output.");
                    }

                    foreach (var targetFramework in Settings.TargetFrameworkMonikers.Select(NuGetFramework.Parse))
                    {
                        stopwatch.Restart();

                        var dllOutput = new MemoryStream();
                        toDispose.Add(dllOutput);
                        var pdbOutput = new MemoryStream();
                        toDispose.Add(pdbOutput);
                        var xmlDocumentationOutput = new MemoryStream();
                        toDispose.Add(xmlDocumentationOutput);
                        var referenceAssemblyOutput = new MemoryStream();
                        toDispose.Add(referenceAssemblyOutput);

                        // Perform the compilation
                        var (emitResult, additionalDiagnostics) = await BuildForTargetFrameworkAsync(
                            context, targetFramework,
                            dllOutput, pdbOutput, xmlDocumentationOutput, referenceAssemblyOutput,
                            cancellationToken).ConfigureAwait(false);

                        compilationResults.Add(new(targetFramework, emitResult,
                            dllOutput, pdbOutput, xmlDocumentationOutput, referenceAssemblyOutput,
                            additionalDiagnostics));

                        stopwatch.Stop();
                        _logger.LogInformation("{framework} Compilation completed in {elapsed}ms", targetFramework.GetShortFolderName(), stopwatch.ElapsedMilliseconds);
                    }
                }

                if (compilationResults.All(p => p.EmitResult.Success))
                {
                    if (Settings.NuGetOutput != null)
                    {
                        stopwatch.Restart();

                        PackNuGet(compilationResults);

                        stopwatch.Stop();
                        _logger.LogInformation("NuGet pack completed in {elapsed}ms", stopwatch.ElapsedMilliseconds);
                    }
                }

                return new YardarmGenerationResult(context, compilationResults);
            }
            finally
            {
                foreach (var disposable in toDispose)
                {
                    disposable.Dispose();
                }
            }
        }

        private async Task<(EmitResult, ImmutableArray<Diagnostic>)> BuildForTargetFrameworkAsync(
            GenerationContext context, NuGetFramework targetFramework,
            Stream dllOutput, Stream pdbOutput, Stream xmlDocumentationOutput, Stream? referenceAssemblyOutput,
            CancellationToken cancellationToken = default)
        {
            context.CurrentTargetFramework = targetFramework;

            // Create the empty compilation
            var options = Settings.CompilationOptions.WithSpecificDiagnosticOptions(
                Settings.CompilationOptions.SpecificDiagnosticOptions.AddRange(Settings.NoWarn
                    .Where(p => !string.IsNullOrWhiteSpace(p))
                    .Select(p => KeyValuePair.Create(char.IsDigit(p[0]) ? $"CS{p}" : p, ReportDiagnostic.Suppress))
                    .Distinct()));
            var compilation = CSharpCompilation.Create(Settings.AssemblyName)
                .WithOptions(options);

            var stopwatch = Stopwatch.StartNew();

            // Run all enrichers against the compilation
            var enrichers = context.GenerationServices.GetRequiredService<IEnumerable<ICompilationEnricher>>();
            compilation = await compilation.EnrichAsync(enrichers, cancellationToken);

            stopwatch.Stop();
            _logger.LogInformation("{framework} initial code generation completed in {elapsed}ms", targetFramework.GetShortFolderName(), stopwatch.ElapsedMilliseconds);
            stopwatch.Restart();

            ImmutableArray<Diagnostic> additionalDiagnostics;
            using (var sourceGeneratorLoadContext = new SourceGeneratorLoadContext(context.NuGetRestoreInfo!.Providers, context.Settings))
            {
                var sourceGenerators = sourceGeneratorLoadContext
                    .GetSourceGenerators(context.GenerationServices.GetRequiredService<PackageSpec>(),
                        context.NuGetRestoreInfo!.LockFile, targetFramework)
                    .ToList();

                // Execute the source generators
                compilation = ExecuteSourceGenerators(context,
                    compilation,
                    sourceGenerators,
                    out additionalDiagnostics,
                    cancellationToken);
            }

            stopwatch.Stop();
            _logger.LogInformation("{framework} additional source generators completed in {elapsed}ms", targetFramework.GetShortFolderName(), stopwatch.ElapsedMilliseconds);

            return (compilation.Emit(dllOutput,
                    pdbStream: pdbOutput,
                    xmlDocumentationStream: xmlDocumentationOutput,
                    metadataPEStream: referenceAssemblyOutput,
                    embeddedTexts: await GetEmbeddedTextsAsync(compilation, cancellationToken),
                    options: new EmitOptions()
                        .WithDebugInformationFormat(DebugInformationFormat.PortablePdb)
                        .WithHighEntropyVirtualAddressSpace(true)
                        .WithIncludePrivateMembers(false),
                    cancellationToken: cancellationToken),
                additionalDiagnostics);
        }

        private async ValueTask<IEnumerable<EmbeddedText>> GetEmbeddedTextsAsync(
            CSharpCompilation compilation, CancellationToken cancellationToken = default)
        {
            if (!Settings.EmbedAllSources)
            {
                return [];
            }

            var syntaxTrees = compilation.SyntaxTrees
                .Where(static p => p.FilePath != "")
                .Cast<CSharpSyntaxTree>();

            ConcurrentBag<EmbeddedText> result = [];
            await Parallel.ForEachAsync(syntaxTrees, cancellationToken,
                async (syntaxTree, localCt) =>
                {
                    SourceText content;
                    if (syntaxTree.TryGetText(out SourceText? existingText) && IsEmbeddable(existingText))
                    {
                        // The tree still holds the text it was parsed from, such as source generator output
                        content = existingText;
                    }
                    else
                    {
                        SyntaxNode root = await syntaxTree.GetRootAsync(localCt);
                        content = ParsedSourceTexts.TryGet(root, out SourceText? parsedText) && IsEmbeddable(parsedText)
                            ? parsedText
                            : root.GetText(Encoding.UTF8, SourceHashAlgorithm.Sha1);
                    }

                    if (content.CanBeEmbedded)
                    {
                        result.Add(EmbeddedText.FromSource(syntaxTree.FilePath, content));
                    }
                });

            return result;
        }

        private static bool IsEmbeddable(SourceText text) =>
            text.CanBeEmbedded && text.ChecksumAlgorithm == SourceHashAlgorithm.Sha1;

        private void PackNuGet(List<YardarmCompilationResult> results)
        {
            foreach (var result in results)
            {
                if (!result.DllOutput.CanRead || !result.DllOutput.CanSeek)
                {
                    throw new InvalidOperationException(
                        $"{nameof(YardarmGenerationSettings.DllOutput)} must be seekable and readable to pack a NuGet package.");
                }

                if (!result.XmlDocumentationOutput.CanRead || !result.XmlDocumentationOutput.CanSeek)
                {
                    throw new InvalidOperationException(
                        $"{nameof(YardarmGenerationSettings.XmlDocumentationOutput)} must be seekable and readable to pack a NuGet package.");
                }

                result.DllOutput.Seek(0, SeekOrigin.Begin);
                result.XmlDocumentationOutput.Seek(0, SeekOrigin.Begin);
                result.ReferenceAssemblyOutput?.Seek(0, SeekOrigin.Begin);

                if (Settings.NuGetSymbolsOutput != null)
                {
                    if (!result.PdbOutput.CanRead || !result.PdbOutput.CanSeek)
                    {
                        throw new InvalidOperationException(
                            $"{nameof(YardarmGenerationSettings.PdbOutput)} must be seekable and readable to pack a NuGet symbols package.");
                    }

                    result.PdbOutput.Seek(0, SeekOrigin.Begin);
                }
            }


            var packer = ServiceProvider.GetRequiredService<NuGetPacker>();

            packer.Pack(results, Settings.NuGetOutput!);

            if (Settings.NuGetSymbolsOutput != null)
            {
                if (!Settings.PdbOutput.CanRead || !Settings.PdbOutput.CanSeek)
                {
                    throw new InvalidOperationException(
                        $"{nameof(YardarmGenerationSettings.PdbOutput)} must be seekable and readable to pack a NuGet symbols package.");
                }



                packer.PackSymbols(results, Settings.NuGetSymbolsOutput);
            }
        }

        private CSharpCompilation ExecuteSourceGenerators(GenerationContext context, CSharpCompilation compilation,
            IReadOnlyList<ISourceGenerator>? generators, out ImmutableArray<Diagnostic> diagnostics, CancellationToken cancellationToken = default)
        {
            if (generators is null || generators.Count == 0)
            {
                diagnostics = ImmutableArray<Diagnostic>.Empty;
                return compilation;
            }

            var driver = CSharpGeneratorDriver.Create(generators,
                parseOptions: context.ParseOptions);

            driver.RunGeneratorsAndUpdateCompilation(compilation, out var newCompilation, out diagnostics, cancellationToken);

            return (CSharpCompilation) newCompilation;
        }
    }
}
