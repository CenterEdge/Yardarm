using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.Extensions.Logging;
using Yardarm.Generation;

namespace Yardarm.Enrichment.Compilation
{
    /// <summary>
    /// When <see cref="YardarmGenerationSettings.EmbedAllSources"/> is enabled, formats each
    /// <see cref="SyntaxTree"/> with proper whitespace formatting so that embedded source files
    /// are legible.
    /// </summary>
    /// <remarks>
    /// This does not run when not embedding source code for performance reasons.
    /// </remarks>
    public class FormatCompilationEnricher : ICompilationEnricher
    {
        private readonly YardarmGenerationSettings _settings;
        private readonly FormattedSyntaxCache _cache;
        private readonly ILogger<FormatCompilationEnricher> _logger;

        public Type[] ExecuteAfter { get; } =
        [
            typeof(VersionAssemblyInfoEnricher),
            typeof(SyntaxTreeCompilationEnricher),
            typeof(OpenApiCompilationEnricher),
            typeof(ResourceFileCompilationEnricher)
        ];

        public FormatCompilationEnricher(YardarmGenerationSettings settings,
            FormattedSyntaxCache cache,
            ILogger<FormatCompilationEnricher> logger)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(cache);
            ArgumentNullException.ThrowIfNull(logger);

            _settings = settings;
            _cache = cache;
            _logger = logger;
        }

        public async ValueTask<CSharpCompilation> EnrichAsync(CSharpCompilation target,
            CancellationToken cancellationToken = default)
        {
            if (!_settings.EmbedAllSources)
            {
                // Don't bother formatting if we're not embedding source
                return target;
            }

            var stopwatch = Stopwatch.StartNew();

            using var workspace = new AdhocWorkspace();
            var solution = workspace
                .AddSolution(
                    SolutionInfo.Create(
                        SolutionId.CreateNewId(_settings.AssemblyName),
                        VersionStamp.Default));

            Project project =
                solution.AddProject(_settings.AssemblyName, _settings.AssemblyName + ".dll",
                    LanguageNames.CSharp);

            workspace.TryApplyChanges(solution);

            // Exclude files with no path (won't be embedded)
            // We skip included files, they should retain their original format. Resource files are skipped below
            // unless they were mutated by other enrichers.
            IEnumerable<SyntaxTree> treesToBeFormatted = target.SyntaxTrees
                .Where(static p => p.FilePath != "" && p.HasCompilationUnitRoot &&
                    string.IsNullOrEmpty(p.GetCompilationUnitRoot().GetIncludedFileNameAnnotation()));

            // Process formatting in parallel, this gives a slight perf boost

            // The cache only helps when there are multiple target frameworks, skip its overhead otherwise
            bool useCache = _settings.TargetFrameworkMonikers.Length > 1;
            int cacheHits = 0;
            var toRemove = new ConcurrentBag<SyntaxTree>();
            var toAdd = new ConcurrentBag<SyntaxTree>();
            await Parallel.ForEachAsync(treesToBeFormatted, cancellationToken,
                async (syntaxTree, localCt) =>
                {
                    SyntaxNode root = await syntaxTree.GetRootAsync(localCt);

                    if (ParsedSourceTexts.Contains(root))
                    {
                        // The tree still has the root it was parsed with, so it was not mutated and is already
                        // formatted as authored. Any mutation produces a new root.
                        return;
                    }

                    // Most trees are identical for each target framework, so reuse the formatting from an earlier
                    // target framework when the unformatted text matches. Trees with #if directives are excluded,
                    // identical text parses with different active branches for each target framework.
                    string? unformattedText = useCache && !HasConditionalDirectives(root) ? root.ToFullString() : null;
                    if (unformattedText is not null && _cache.TryGet(unformattedText, out SyntaxNode? cachedRoot))
                    {
                        Interlocked.Increment(ref cacheHits);
                        toRemove.Add(syntaxTree);
                        toAdd.Add(syntaxTree.WithRootAndOptions(cachedRoot, syntaxTree.Options));
                        return;
                    }

                    Document document = project.AddDocument(Guid.NewGuid().ToString(), root);

                    document = await Formatter.FormatAsync(document, solution.Options, localCt);

                    SyntaxNode? newRoot = await document.GetSyntaxRootAsync(localCt);
                    if (unformattedText is not null && newRoot is not null)
                    {
                        _cache.TryAdd(unformattedText, newRoot);
                    }

                    if (newRoot is not null && newRoot != root)
                    {
                        toRemove.Add(syntaxTree);
                        toAdd.Add(syntaxTree.WithRootAndOptions(newRoot, syntaxTree.Options));
                    }
                });

            if (!toRemove.IsEmpty)
            {
                target = target
                    .RemoveSyntaxTrees(toRemove)
                    .AddSyntaxTrees(toAdd);
            }

            stopwatch.Stop();
            if (useCache)
            {
                _logger.LogInformation("Sources formatted for embedding in {elapsed}ms ({cacheHits} reused from another target framework)",
                    stopwatch.ElapsedMilliseconds, cacheHits);
            }
            else
            {
                _logger.LogInformation("Sources formatted for embedding in {elapsed}ms", stopwatch.ElapsedMilliseconds);
            }

            return target;
        }

        private static bool HasConditionalDirectives(SyntaxNode root) =>
            root.ContainsDirectives
            && root is CSharpSyntaxNode csharpRoot
            && csharpRoot.GetFirstDirective(static directive => directive.IsKind(SyntaxKind.IfDirectiveTrivia)) is not null;
    }
}
