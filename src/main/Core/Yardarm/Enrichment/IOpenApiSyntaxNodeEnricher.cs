using System;

namespace Yardarm.Enrichment
{
    public interface IOpenApiSyntaxNodeEnricher : IEnricher
    {
        /// <summary>
        /// The type of <see cref="Microsoft.OpenApi.IOpenApiElement"/> whose annotated syntax nodes this enricher receives.
        /// </summary>
        Type ElementType { get; }
    }
}
