using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Yardarm.Generation;

/// <summary>
/// Tracks the <see cref="SourceText"/> a syntax root was parsed from, for roots which were annotated after parsing
/// and therefore belong to a syntax tree which no longer holds its original text.
/// </summary>
/// <remarks>
/// Syntax trees are immutable, so any mutation produces a new root. A tree whose root is still tracked here has not
/// been mutated since it was parsed.
/// </remarks>
internal static class ParsedSourceTexts
{
    private static readonly ConditionalWeakTable<SyntaxNode, SourceText> s_texts = new();

    public static void AddOrUpdate(SyntaxNode root, SourceText text) => s_texts.AddOrUpdate(root, text);

    public static bool Contains(SyntaxNode root) => s_texts.TryGetValue(root, out _);

    public static bool TryGet(SyntaxNode root, [NotNullWhen(true)] out SourceText? text) => s_texts.TryGetValue(root, out text);
}
