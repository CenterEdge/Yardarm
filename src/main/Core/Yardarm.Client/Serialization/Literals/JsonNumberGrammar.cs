namespace RootNamespace.Serialization.Literals;

/// <summary>
/// Recognizes numbers in the form defined by JSON, https://www.rfc-editor.org/rfc/rfc8259#section-6.
/// </summary>
/// <remarks>
/// The .NET parsers also accept leading zeros, a leading plus sign, and surrounding white space. Those are not valid
/// JSON numbers, and treating them as numbers would lose information if the value is actually a string, such as "007".
/// </remarks>
internal static class JsonNumberGrammar
{
    /// <summary>
    /// Returns <c>true</c> if the value is a JSON number with no fraction or exponent.
    /// </summary>
    public static bool IsInteger(string value) =>
        TryReadInteger(value, out int position) && position == value.Length;

    /// <summary>
    /// Returns <c>true</c> if the value is a JSON number.
    /// </summary>
    public static bool IsNumber(string value)
    {
        if (!TryReadInteger(value, out int position))
        {
            return false;
        }

        if (position < value.Length && value[position] == '.')
        {
            position++;
            if (!TryReadDigits(value, ref position))
            {
                return false;
            }
        }

        if (position < value.Length && value[position] is 'e' or 'E')
        {
            position++;
            if (position < value.Length && value[position] is '+' or '-')
            {
                position++;
            }

            if (!TryReadDigits(value, ref position))
            {
                return false;
            }
        }

        return position == value.Length;
    }

    private static bool TryReadInteger(string value, out int position)
    {
        position = value.Length > 0 && value[0] == '-' ? 1 : 0;

        int firstDigit = position;
        return TryReadDigits(value, ref position)
            && (value[firstDigit] != '0' || position == firstDigit + 1);
    }

    private static bool TryReadDigits(string value, ref int position)
    {
        int start = position;
        while (position < value.Length && value[position] is >= '0' and <= '9')
        {
            position++;
        }

        return position > start;
    }
}
