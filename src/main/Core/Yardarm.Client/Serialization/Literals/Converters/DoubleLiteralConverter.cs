using System;
using System.Globalization;

namespace RootNamespace.Serialization.Literals.Converters;

internal sealed class DoubleLiteralConverter : ValueTypeLiteralConverter<double>
{
    protected override double ReadCore(string value, string? format) =>
        double.Parse(value, CultureInfo.InvariantCulture);

    public override bool TryRead(string value, in LiteralSchemaFormat format, out double result)
    {
        result = default;
        return JsonNumberGrammar.IsNumber(value)
            && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result)
            // Out of range values are infinity on some runtimes and a failure on others
            && !double.IsInfinity(result);
    }

    public override string Write(double value, string? format) =>
        value.ToString(CultureInfo.InvariantCulture);

#if NET6_0_OR_GREATER

    public override bool TryWrite(double value, ReadOnlySpan<char> format, Span<char> destination, out int charsWritten) =>
        value.TryFormat(destination, out charsWritten, provider: CultureInfo.InvariantCulture);

#endif
}
