using System;

namespace RootNamespace.Serialization.Literals.Converters;

internal sealed class TimeOnlyLiteralConverter : ValueTypeLiteralConverter<TimeOnly>
{
    protected override TimeOnly ReadCore(string value, string? format)
    {
        ArgumentNullException.ThrowIfNull(value);

        char firstChar = value[0];
        int firstSeparator = value.AsSpan().IndexOfAny('.', ':');
        if (!char.IsDigit(firstChar) || firstSeparator < 0 || value[firstSeparator] == '.')
        {
            // Note: TimeSpan.ParseExact permits leading whitespace, negative values
            // and numbers of days so we need to exclude these cases here.
            ThrowHelper.ThrowFormatException("The value is not in a supported TimeOnly format.");
        }

        return TimeOnly.FromTimeSpan(TimeSpan.ParseExact(value, "c", null));
    }

    public override bool TryRead(string value, in LiteralSchemaFormat format, out TimeOnly result)
    {
        // The same restrictions as ReadCore, so that days and negative values are excluded
        if (value.Length > 0
            && char.IsDigit(value[0])
            && value.AsSpan().IndexOfAny('.', ':') is >= 0 and int firstSeparator
            && value[firstSeparator] == ':'
            && TimeSpan.TryParseExact(value, "c", null, out TimeSpan timeSpan))
        {
            result = TimeOnly.FromTimeSpan(timeSpan);
            return true;
        }

        result = default;
        return false;
    }

    public override string Write(TimeOnly value, string? format) =>
        value.ToTimeSpan().ToString("c");

    public override bool TryWrite(TimeOnly value, ReadOnlySpan<char> format, Span<char> destination, out int charsWritten) =>
        value.ToTimeSpan().TryFormat(destination, out charsWritten, "c");
}
