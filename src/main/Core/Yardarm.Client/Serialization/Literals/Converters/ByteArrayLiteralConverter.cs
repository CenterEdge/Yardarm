using System;

namespace RootNamespace.Serialization.Literals.Converters;

/// <summary>
/// Converts <c>byte[]</c> values, generated from <c>contentEncoding: base64</c> or <c>format: byte</c>,
/// to and from standard base64.
/// </summary>
internal sealed class ByteArrayLiteralConverter : ReferenceTypeLiteralConverter<byte[]>
{
    protected override byte[] ReadCore(string value, string? format) =>
        Convert.FromBase64String(value);

    protected override string WriteCore(byte[] value, string? format) =>
        Convert.ToBase64String(value);

#if NET6_0_OR_GREATER

    protected override bool TryWriteCore(byte[] value, ReadOnlySpan<char> format, Span<char> destination, out int charsWritten) =>
        Convert.TryToBase64Chars(value, destination, out charsWritten);

#endif
}
