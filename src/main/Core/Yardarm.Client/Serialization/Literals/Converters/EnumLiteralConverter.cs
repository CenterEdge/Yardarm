using System;

namespace RootNamespace.Serialization.Literals.Converters;

/// <summary>
/// Base type of literal converters for closed enums whose wire values may differ from the C# member names.
/// </summary>
/// <typeparam name="T">Enum type to convert.</typeparam>
/// <remarks>
/// Yardarm generates a subclass for each closed enum which maps members to and from the values
/// in the OpenAPI specification without reflection, keeping the conversion trim and AOT compatible.
/// </remarks>
internal abstract class EnumLiteralConverter<T> : ValueTypeLiteralConverter<T>
    where T : struct, Enum
{
    /// <summary>
    /// Gets the wire value for an enum member.
    /// </summary>
    /// <param name="value">Enum value.</param>
    /// <returns>The wire value, or <c>null</c> if <paramref name="value"/> is not a known member.</returns>
    protected abstract string? GetWireValue(T value);

    /// <summary>
    /// Gets the enum member for a wire value.
    /// </summary>
    /// <param name="value">Wire value.</param>
    /// <returns>The enum member, or <c>null</c> if <paramref name="value"/> is not a known wire value.</returns>
    protected abstract T? ParseWireValue(string value);

    /// <inheritdoc />
    protected override T ReadCore(string value, string? format)
    {
        if (ParseWireValue(value) is T result)
        {
            return result;
        }

        // Fall back to parsing the C# member name, which was the only accepted form before wire values
        // were supported, or a numeric value.
        return (T)Enum.Parse(typeof(T), value);
    }

    /// <inheritdoc />
    public override string Write(T value, string? format) =>
        // Fall back to the default formatting for values which are not known members, such as undefined numeric values
        GetWireValue(value) ?? value.ToString();

#if NET6_0_OR_GREATER

    /// <inheritdoc />
    public override bool TryWrite(T value, ReadOnlySpan<char> format, Span<char> destination, out int charsWritten)
    {
        string wireValue = Write(value, null);

        if (wireValue.TryCopyTo(destination))
        {
            charsWritten = wireValue.Length;
            return true;
        }

        charsWritten = 0;
        return false;
    }

#endif
}
