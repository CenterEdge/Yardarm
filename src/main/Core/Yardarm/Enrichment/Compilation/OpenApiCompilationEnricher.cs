using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.OpenApi;
using Yardarm.Spec;

namespace Yardarm.Enrichment.Compilation
{
    public class OpenApiCompilationEnricher : ICompilationEnricher
    {
        private static MethodInfo? s_genericEnrichCompilationMethod;

        private readonly IOpenApiElementRegistry _elementRegistry;
        private readonly IList<IOpenApiSyntaxNodeEnricher> _enrichers;

        // Pool these for reuse by each enricher
        private readonly ConcurrentBag<SyntaxTree> _toRemove = [];
        private readonly ConcurrentBag<SyntaxTree> _toAdd = [];

        // Index of annotated nodes by annotation kind for each syntax tree instance. Building this requires a
        // single walk of the tree, rather than one walk per enricher. Trees which are not modified by an enricher
        // retain the same instance and therefore reuse the index for subsequent enrichers.
        private readonly ConditionalWeakTable<SyntaxTree, Dictionary<string, List<SyntaxNode>>> _annotationIndex = new();
        private readonly string[] _annotationKinds;

        public Type[] ExecuteAfter { get; } =
        [
            typeof(ResourceFileCompilationEnricher),
        ];

        public OpenApiCompilationEnricher(IOpenApiElementRegistry elementRegistry,
            IEnumerable<IOpenApiSyntaxNodeEnricher> enrichers)
        {
            ArgumentNullException.ThrowIfNull(elementRegistry);
            ArgumentNullException.ThrowIfNull(enrichers);

            _elementRegistry = elementRegistry;
            _enrichers = enrichers.ToArray();
            _annotationKinds = _enrichers
                .SelectMany(p => p.GetType().GetInterfaces())
                .Where(p => p.IsGenericType && p.GetGenericTypeDefinition() == typeof(IOpenApiSyntaxNodeEnricher<,>))
                .Select(p => p.GetGenericArguments()[1].Name)
                .Distinct()
                .ToArray();
        }

        public ValueTask<CSharpCompilation> EnrichAsync(CSharpCompilation target,
            CancellationToken cancellationToken = default) =>
            new(_enrichers.Sort().Aggregate(target, Enrich));

        private CSharpCompilation Enrich(CSharpCompilation compilation, IOpenApiSyntaxNodeEnricher enricher)
        {
            var genericEnrichCompilationMethod = s_genericEnrichCompilationMethod ??=
                ((Func<CSharpCompilation, IOpenApiSyntaxNodeEnricher<SyntaxNode, IOpenApiSchema>, CSharpCompilation>)Enrich)
                    .GetMethodInfo().GetGenericMethodDefinition();

            foreach (Type interfaceType in enricher.GetType().GetInterfaces()
                .Where(p => p.IsGenericType && p.GetGenericTypeDefinition() == typeof(IOpenApiSyntaxNodeEnricher<,>)))
            {
                var enrichMethod =
                    genericEnrichCompilationMethod.MakeGenericMethod(interfaceType.GetGenericArguments());

                compilation = (CSharpCompilation)enrichMethod.Invoke(this, new object[] {compilation, enricher})!;
            }

            return compilation;
        }

        private CSharpCompilation Enrich<TSyntaxNode, TElement>(CSharpCompilation compilation,
            IOpenApiSyntaxNodeEnricher<TSyntaxNode, TElement> enricher)
            where TSyntaxNode : SyntaxNode
            where TElement : IOpenApiElement
        {
            // Execute enrichment on syntax trees in parallel to allow the use of multiple CPU cores
            // This means that the CSharpCompilation passed to the enricher for each syntax tree is
            // the same instance and won't include mutations on any other syntax tree. However, each
            // enricher is still run in sequence and will include mutations made by other enrichers.
            Parallel.ForEach(compilation.SyntaxTrees, syntaxTree =>
            {
                SyntaxTree newSyntaxTree = Enrich(syntaxTree, compilation, enricher);
                if (syntaxTree != newSyntaxTree)
                {
                    _toRemove.Add(syntaxTree);
                    _toAdd.Add(newSyntaxTree);
                }
            });

            if (!_toRemove.IsEmpty)
            {
                compilation = compilation
                    .RemoveSyntaxTrees(_toRemove)
                    .AddSyntaxTrees(_toAdd);
            }

            // Clear for the next enricher
            _toRemove.Clear();
            _toAdd.Clear();

            return compilation;
        }

        private SyntaxTree Enrich<TSyntaxNode, TElement>(SyntaxTree syntaxTree,
            CSharpCompilation compilation,
            IOpenApiSyntaxNodeEnricher<TSyntaxNode, TElement> enricher)
            where TSyntaxNode : SyntaxNode
            where TElement : IOpenApiElement
        {
            if (!_annotationIndex.GetValue(syntaxTree, BuildAnnotationIndex)
                .TryGetValue(typeof(TElement).Name, out List<SyntaxNode>? annotatedNodes))
            {
                // No nodes in this tree have the annotation
                return syntaxTree;
            }

            var rootNode = syntaxTree.GetRoot();

            var newRootNode = rootNode.ReplaceNodes(
                annotatedNodes.OfType<TSyntaxNode>(),
                (originalNode, node) =>
                {
                    var schema = node.GetElementAnnotation<TElement>(_elementRegistry);

                    return schema != null
                        ? enricher.Enrich(node, new OpenApiEnrichmentContext<TElement>(compilation, syntaxTree, schema, originalNode))
                        : node;
                });

            return rootNode != newRootNode
                ? syntaxTree.WithRootAndOptions(newRootNode, syntaxTree.Options)
                : syntaxTree;
        }

        // Walks the tree once, collecting nodes for every annotation kind used by an enricher. Nodes are collected
        // in document order, matching the order returned by SyntaxNode.GetAnnotatedNodes.
        private Dictionary<string, List<SyntaxNode>> BuildAnnotationIndex(SyntaxTree syntaxTree)
        {
            var index = new Dictionary<string, List<SyntaxNode>>();
            foreach (SyntaxNode node in syntaxTree.GetRoot().DescendantNodesAndSelf(static n => n.ContainsAnnotations, descendIntoTrivia: true))
            {
                if (!node.HasAnnotations(_annotationKinds))
                {
                    continue;
                }

                foreach (string kind in _annotationKinds)
                {
                    if (node.HasAnnotations(kind))
                    {
                        if (!index.TryGetValue(kind, out List<SyntaxNode>? list))
                        {
                            list = [];
                            index.Add(kind, list);
                        }

                        list.Add(node);
                    }
                }
            }

            return index;
        }
    }
}
