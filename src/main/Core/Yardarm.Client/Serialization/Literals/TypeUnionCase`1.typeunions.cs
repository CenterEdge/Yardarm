using System;
using System.Runtime.CompilerServices;

namespace RootNamespace.Serialization.Literals;

/// <summary>
/// A single case of a type union.
/// </summary>
/// <typeparam name="TUnion">Type of the union.</typeparam>
/// <param name="kind">The kind of JSON value which represents the case.</param>
internal abstract class TypeUnionCase<TUnion>(TypeUnionCaseKind kind)
    where TUnion : struct, IUnion
{
    /// <summary>
    /// Gets the kind of JSON value which represents the case.
    /// </summary>
    public TypeUnionCaseKind Kind { get; } = kind;

    /// <summary>
    /// Returns <c>true</c> if a value held by the union is of this case.
    /// </summary>
    public abstract bool IsMatch(object value);

    /// <summary>
    /// Tries to read a literal as this case.
    /// </summary>
    /// <param name="value">Literal to read.</param>
    /// <param name="result">The union holding the value, if the literal is valid for this case.</param>
    /// <returns><c>true</c> if the literal is valid for this case, otherwise <c>false</c>.</returns>
    public abstract bool TryRead(string value, out TUnion result);

    /// <summary>
    /// Writes a value of this case as a literal.
    /// </summary>
    public abstract string Write(object value);

#if NET6_0_OR_GREATER

    /// <summary>
    /// Tries to write a value of this case as a literal to a character buffer.
    /// </summary>
    public abstract bool TryWrite(object value, Span<char> destination, out int charsWritten);

#endif
}
