using System;
using System.Runtime.CompilerServices;

namespace RootNamespace.Serialization.Literals;

/// <summary>
/// A single case of a type union, read and written using the <see cref="LiteralConverter{T}"/> registered for the
/// type of the case.
/// </summary>
/// <typeparam name="TUnion">Type of the union.</typeparam>
/// <typeparam name="TCase">Type of the case.</typeparam>
/// <param name="kind">The kind of JSON value which represents the case.</param>
/// <param name="format">The schema <c>format</c> of the case, or <c>null</c> if it has no format.</param>
/// <param name="factory">Creates the union from a value of the case.</param>
internal sealed class TypeUnionCase<TUnion, TCase>(TypeUnionCaseKind kind, string? format, Func<TCase, TUnion> factory)
    : TypeUnionCase<TUnion>(kind)
    where TUnion : struct, IUnion
    where TCase : notnull
{
    private readonly LiteralSchemaFormat _format = new(format);

    /// <inheritdoc />
    public override bool IsMatch(object value) => value is TCase;

    /// <inheritdoc />
    public override bool TryRead(string value, out TUnion result)
    {
        if (LiteralConverterRegistry.Instance.Get<TCase>().TryRead(value, in _format, out TCase? caseValue))
        {
            result = factory(caseValue);
            return true;
        }

        result = default;
        return false;
    }

    /// <inheritdoc />
    public override string Write(object value) =>
        LiteralConverterRegistry.Instance.Get<TCase>().Write((TCase)value, in _format);

#if NET6_0_OR_GREATER

    /// <inheritdoc />
    public override bool TryWrite(object value, Span<char> destination, out int charsWritten) =>
        LiteralConverterRegistry.Instance.Get<TCase>().TryWrite((TCase)value, in _format, destination, out charsWritten);

#endif
}
