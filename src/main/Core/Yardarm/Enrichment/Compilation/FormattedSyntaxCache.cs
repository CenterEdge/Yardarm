using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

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

    /// <summary>
    /// Adds a formatted root for the unformatted text, unless the text is already cached.
    /// </summary>
    /// <returns><c>true</c> if added; <c>false</c> if the text is already cached or the root contains <c>#if</c> directives.</returns>
    public bool TryAdd(string unformattedText, SyntaxNode formattedRoot)
    {
        if (HasConditionalDirectives(formattedRoot))
        {
            // Backstop, the active branches of a root with #if directives are specific to one target framework
            return false;
        }

        return _formattedRoots.TryAdd(unformattedText, formattedRoot);
    }

    public bool TryGet(string unformattedText, [NotNullWhen(true)] out SyntaxNode? formattedRoot) =>
        _formattedRoots.TryGetValue(unformattedText, out formattedRoot);

    /// <summary>
    /// Returns <c>true</c> if the root contains <c>#if</c> directives, which make its parsed structure specific to the
    /// preprocessor symbols of one target framework.
    /// </summary>
    internal static bool HasConditionalDirectives(SyntaxNode root) =>
        root.ContainsDirectives
        && root is CSharpSyntaxNode csharpRoot
        && csharpRoot.GetFirstDirective(static directive => directive.IsKind(SyntaxKind.IfDirectiveTrivia)) is not null;
}
