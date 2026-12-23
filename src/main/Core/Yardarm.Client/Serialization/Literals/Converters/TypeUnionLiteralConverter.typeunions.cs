using System;
using System.Runtime.CompilerServices;

namespace RootNamespace.Serialization.Literals.Converters;

/// <summary>
/// Literal converter for unions of simple types, such as <c>union PetId(Guid, long)</c>.
/// </summary>
/// <remarks>
/// A literal doesn't carry its type, so it is read as the first case, in the order listed by
/// <typeparamref name="TCases"/>, which accepts it.
/// </remarks>
/// <typeparam name="TUnion">Type of the union.</typeparam>
/// <typeparam name="TCases">Type which lists the cases of the union.</typeparam>
internal sealed class TypeUnionLiteralConverter<TUnion, TCases> : ValueTypeLiteralConverter<TUnion>
    where TUnion : struct, IUnion
    where TCases : struct, ITypeUnionCases<TUnion>
{
    private readonly TypeUnionCase<TUnion>[] _cases = default(TCases).Cases;

    // The format parameters below are ignored because each case has its own format

    /// <inheritdoc />
    protected override TUnion ReadCore(string value, string? format)
    {
        if (!TryRead(value, default, out TUnion result))
        {
            ThrowHelper.ThrowFormatException($"The value is not valid for any case of union type '{typeof(TUnion).FullName}'.");
        }

        return result;
    }

    /// <inheritdoc />
    public override bool TryRead(string value, in LiteralSchemaFormat format, out TUnion result)
    {
        foreach (TypeUnionCase<TUnion> unionCase in _cases)
        {
            if (unionCase.TryRead(value, out result))
            {
                return true;
            }
        }

        result = default;
        return false;
    }

    /// <inheritdoc />
    public override string Write(TUnion value, string? format) =>
        value.Value is { } caseValue
            ? GetCase(caseValue).Write(caseValue)
            : "";

#if NET6_0_OR_GREATER

    /// <inheritdoc />
    public override bool TryWrite(TUnion value, ReadOnlySpan<char> format, Span<char> destination, out int charsWritten)
    {
        if (value.Value is { } caseValue)
        {
            return GetCase(caseValue).TryWrite(caseValue, destination, out charsWritten);
        }

        charsWritten = 0;
        return true;
    }

#endif

    private TypeUnionCase<TUnion> GetCase(object caseValue)
    {
        foreach (TypeUnionCase<TUnion> unionCase in _cases)
        {
            if (unionCase.IsMatch(caseValue))
            {
                return unionCase;
            }
        }

        ThrowHelper.ThrowInvalidOperationException(
            $"Union type '{typeof(TUnion).FullName}' does not have a case with type '{caseValue.GetType().FullName}'.");
        return null!;
    }
}
