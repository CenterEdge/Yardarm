using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Text;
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
        private readonly ILogger<FormatCompilationEnricher> _logger;

        public Type[] ExecuteAfter { get; } =
        [
            typeof(VersionAssemblyInfoEnricher),
            typeof(SyntaxTreeCompilationEnricher),
            typeof(OpenApiCompilationEnricher),
            typeof(ResourceFileCompilationEnricher)
        ];

        public FormatCompilationEnricher(YardarmGenerationSettings settings,
            ILogger<FormatCompilationEnricher> logger)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(logger);

            _settings = settings;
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
            // We skip included files, they should retain their original format. Trees which were parsed from text,
            // such as resource files, are skipped below unless they were mutated by other enrichers.
            IEnumerable<SyntaxTree> treesToBeFormatted = target.SyntaxTrees
                .Where(static p => p.FilePath != "" && p.HasCompilationUnitRoot &&
                    string.IsNullOrEmpty(p.GetCompilationUnitRoot().GetIncludedFileNameAnnotation()));

            // Process formatting in parallel, this gives a slight perf boost

            var toRemove = new ConcurrentBag<SyntaxTree>();
            var toAdd = new ConcurrentBag<SyntaxTree>();
            await Parallel.ForEachAsync(treesToBeFormatted, cancellationToken,
                async (syntaxTree, localCt) =>
                {
                    SyntaxNode root = await syntaxTree.GetRootAsync(localCt);

                    // Nodes created with SyntaxFactory carry elastic trivia, parsed text never does. A tree with no
                    // elastic trivia was parsed from text and not mutated with generated syntax, so it is already
                    // formatted as authored.
                    IEnumerable<SyntaxTrivia> elasticTrivia = root.GetAnnotatedTrivia(SyntaxAnnotation.ElasticAnnotation);

                    List<TextSpan>? spans = null;
                    if (root is CompilationUnitSyntax compilationUnit && compilationUnit.GetResourceNameAnnotation() is not null)
                    {
                        // Resource files were parsed from formatted text, only format around the mutations
                        spans = GetElasticSpans(elasticTrivia);
                        if (spans.Count == 0)
                        {
                            return;
                        }
                    }
                    else if (!elasticTrivia.Any())
                    {
                        return;
                    }

                    Document document = project.AddDocument(Guid.NewGuid().ToString(), root);

                    document = spans is not null
                        ? await Formatter.FormatAsync(document, spans, solution.Options, localCt)
                        : await Formatter.FormatAsync(document, solution.Options, localCt);

                    SyntaxNode? newRoot = await document.GetSyntaxRootAsync(localCt);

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
            _logger.LogInformation("Sources formatted for embedding in {elapsed}ms", stopwatch.ElapsedMilliseconds);

            return target;
        }

        private static List<TextSpan> GetElasticSpans(IEnumerable<SyntaxTrivia> elasticTrivia)
        {
            // Format the smallest enclosing statement or member so indentation is computed in context
            var enclosingNodes = new HashSet<SyntaxNode>();
            var spans = new List<TextSpan>();
            foreach (SyntaxTrivia trivia in elasticTrivia)
            {
                SyntaxNode? node = trivia.Token.Parent;
                if (node is null)
                {
                    continue;
                }

                SyntaxNode enclosing = node.AncestorsAndSelf()
                    .FirstOrDefault(static p => p is StatementSyntax or MemberDeclarationSyntax or UsingDirectiveSyntax)
                    ?? node;

                if (!enclosingNodes.Add(enclosing))
                {
                    // Already formatting this node for another elastic trivia
                    continue;
                }

                // Include the neighboring tokens so the whitespace on either side of the node is formatted too
                SyntaxToken first = enclosing.GetFirstToken();
                SyntaxToken previous = first.GetPreviousToken();
                SyntaxToken last = enclosing.GetLastToken();
                SyntaxToken next = last.GetNextToken();

                spans.Add(TextSpan.FromBounds(
                    previous.RawKind != 0 ? previous.SpanStart : enclosing.FullSpan.Start,
                    next.RawKind != 0 ? next.Span.End : enclosing.FullSpan.End));
            }

            return spans;
        }
    }
}
