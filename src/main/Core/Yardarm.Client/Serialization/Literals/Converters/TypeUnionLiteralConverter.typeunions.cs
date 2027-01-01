using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RootNamespace.Serialization.Literals.Converters;

/// <summary>
/// Literal converter for unions of simple types, such as <c>union PetId(Guid, long)</c>.
/// </summary>
/// <remarks>
/// A literal doesn't carry its type, so it is read as the most specific case which accepts it.
/// </remarks>
/// <typeparam name="TUnion">Type of the union.</typeparam>
internal sealed class TypeUnionLiteralConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TUnion>
    : ValueTypeLiteralConverter<TUnion>
    where TUnion : struct, ITypeUnion<TUnion>
{
    private readonly TypeUnionCase<TUnion>[] _cases = TypeUnionCase<TUnion>.GetCases();

    // The format parameters below are ignored because each case determines its own format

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
