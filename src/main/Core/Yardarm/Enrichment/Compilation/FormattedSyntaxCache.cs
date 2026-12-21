using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;

namespace Yardarm.Enrichment.Compilation;

/// <summary>
/// Caches formatted syntax by the unformatted source text, so syntax trees which are identical for multiple
/// target frameworks are only formatted once.
/// </summary>
/// <remarks>
/// A cache hit returns the formatted root from the earlier target framework, including its annotations. Element
/// annotations remain valid because the <see cref="Spec.IOpenApiElementRegistry"/> is shared by all target
/// frameworks and keeps every registered element, and identical text implies the same generated elements.
/// <para>
/// Trees which contain <c>#if</c> directives must not be cached. Identical text parses with different active
/// branches for each target framework, and reusing the root does not reparse it.
/// </para>
/// </remarks>
public sealed class FormattedSyntaxCache
{
    private readonly ConcurrentDictionary<string, SyntaxNode> _formattedRoots = new();

    public bool TryAdd(string unformattedText, SyntaxNode formattedRoot) =>
        _formattedRoots.TryAdd(unformattedText, formattedRoot);

    public bool TryGet(string unformattedText, [NotNullWhen(true)] out SyntaxNode? formattedRoot) =>
        _formattedRoots.TryGetValue(unformattedText, out formattedRoot);
}
