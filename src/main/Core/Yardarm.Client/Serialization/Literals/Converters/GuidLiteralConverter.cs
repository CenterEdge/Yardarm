using System;

namespace RootNamespace.Serialization.Literals.Converters;

internal sealed class GuidLiteralConverter : ValueTypeLiteralConverter<Guid>
{
    protected override Guid ReadCore(string value, string? format) =>
        Guid.Parse(value);

    public override bool TryRead(string value, in LiteralSchemaFormat format, out Guid result)
    {
        // Only the RFC 9562 form is a uuid. The .NET parser also accepts others, such as 32 digits with no hyphens
        // or surrounding white space.
        result = default;
        return value.Length == 36 && Guid.TryParseExact(value, "D", out result);
    }

    public override string Write(Guid value, string? format) =>
        value.ToString();

#if NET6_0_OR_GREATER

    public override bool TryWrite(Guid value, ReadOnlySpan<char> format, Span<char> destination, out int charsWritten) =>
        value.TryFormat(destination, out charsWritten);

#endif
}
