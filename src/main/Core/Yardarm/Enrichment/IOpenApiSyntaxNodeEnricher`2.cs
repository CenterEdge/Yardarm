using System;
using System.Collections.Generic;
using Microsoft.OpenApi;
using Microsoft.CodeAnalysis;
using Yardarm.Spec;

namespace Yardarm.Enrichment
{
    /// <summary>
    /// Enriches syntax nodes annotated with an OpenAPI element of type <typeparamref name="TElement"/>.
    /// </summary>
    /// <typeparam name="TSyntaxNode">The type of syntax node to enrich.</typeparam>
    /// <typeparam name="TElement">The type of OpenAPI element annotated on the syntax node.</typeparam>
    /// <remarks>
    /// Only annotated nodes in the main syntax tree are enriched. Nodes within structured trivia, such as
    /// documentation comments and preprocessor directives, are not visited.
    /// </remarks>
    public interface IOpenApiSyntaxNodeEnricher<TSyntaxNode, TElement> : IEnricher<TSyntaxNode, OpenApiEnrichmentContext<TElement>>, IOpenApiSyntaxNodeEnricher
        where TSyntaxNode : SyntaxNode
        where TElement : IOpenApiElement
    {
        private static readonly Type[] s_elementTypes = [typeof(TElement)];

        IReadOnlyList<Type> IOpenApiSyntaxNodeEnricher.ElementTypes => s_elementTypes;
    }
}
