using System;
using System.Collections.Generic;
using Microsoft.OpenApi;
using Microsoft.CodeAnalysis;
using Yardarm.Spec;

namespace Yardarm.Enrichment
{
    public interface IOpenApiSyntaxNodeEnricher<TSyntaxNode, TElement> : IEnricher<TSyntaxNode, OpenApiEnrichmentContext<TElement>>, IOpenApiSyntaxNodeEnricher
        where TSyntaxNode : SyntaxNode
        where TElement : IOpenApiElement
    {
        private static readonly Type[] s_elementTypes = [typeof(TElement)];

        IReadOnlyList<Type> IOpenApiSyntaxNodeEnricher.ElementTypes => s_elementTypes;
    }
}
