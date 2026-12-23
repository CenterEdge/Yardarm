namespace RootNamespace.Serialization.Literals;

/// <summary>
/// Recognizes date/times in the form defined by https://www.rfc-editor.org/rfc/rfc3339#section-5.6.
/// </summary>
internal static class Rfc3339Grammar
{
    /// <summary>
    /// Returns <c>true</c> if the value starts with a <c>full-date</c> followed by the <c>T</c> separator.
    /// </summary>
    /// <remarks>
    /// This doesn't fully validate the value. It only excludes the many other forms accepted by the .NET parsers,
    /// such as "1.5" or "May 1", before calling them.
    /// </remarks>
    public static bool StartsWithDateTime(string value)
    {
        const string Pattern = "0000-00-00T";

        if (value.Length <= Pattern.Length)
        {
            return false;
        }

        for (int i = 0; i < Pattern.Length; i++)
        {
            bool isMatch = Pattern[i] switch
            {
                '0' => value[i] is >= '0' and <= '9',
                'T' => value[i] is 'T' or 't',
                char separator => value[i] == separator
            };

            if (!isMatch)
            {
                return false;
            }
        }

        return true;
    }
}
