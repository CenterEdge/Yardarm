using System;
using System.Buffers.Text;

namespace RootNamespace.Serialization.Literals.Converters;

/// <summary>
/// Converts <c>byte[]</c> values, generated from <c>contentEncoding: base64</c> or <c>format: byte</c>,
/// to and from standard base64. Values with <c>contentEncoding: base64url</c> use the URL-safe alphabet with no
/// padding.
/// </summary>
internal sealed class ByteArrayLiteralConverter : ReferenceTypeLiteralConverter<byte[]>
{
    protected override byte[] ReadCore(string value, string? format) =>
        Convert.FromBase64String(value);

    protected override string WriteCore(byte[] value, string? format) =>
        Convert.ToBase64String(value);

    protected override byte[] ReadCore(string value, in LiteralSchemaFormat format) =>
        Base64UrlEncoding.IsBase64Url(format.ContentEncoding)
            ? Base64Url.DecodeFromChars(value.AsSpan())
            : Convert.FromBase64String(value);

    protected override string WriteCore(byte[] value, in LiteralSchemaFormat format) =>
        Base64UrlEncoding.IsBase64Url(format.ContentEncoding)
            ? Base64Url.EncodeToString(value)
            : Convert.ToBase64String(value);

#if NET6_0_OR_GREATER

    protected override bool TryWriteCore(byte[] value, ReadOnlySpan<char> format, Span<char> destination, out int charsWritten) =>
        Convert.TryToBase64Chars(value, destination, out charsWritten);

    protected override bool TryWriteCore(byte[] value, in LiteralSchemaFormat format, Span<char> destination, out int charsWritten) =>
        Base64UrlEncoding.IsBase64Url(format.ContentEncoding)
            ? Base64Url.TryEncodeToChars(value, destination, out charsWritten)
            : Convert.TryToBase64Chars(value, destination, out charsWritten);

#endif
}
