using System;
using System.Collections.Generic;

namespace Yardarm.Enrichment
{
    public interface IOpenApiSyntaxNodeEnricher : IEnricher
    {
        /// <summary>
        /// The types of <see cref="Microsoft.OpenApi.IOpenApiElement"/> whose annotated syntax nodes this enricher receives.
        /// </summary>
        /// <remarks>
        /// <see cref="IOpenApiSyntaxNodeEnricher{TSyntaxNode, TElement}"/> returns <c>TElement</c> by default. An enricher
        /// which implements <see cref="IOpenApiSyntaxNodeEnricher{TSyntaxNode, TElement}"/> more than once must implement
        /// this property explicitly and return every <c>TElement</c> it implements.
        /// </remarks>
        IReadOnlyList<Type> ElementTypes { get; }
    }
}
