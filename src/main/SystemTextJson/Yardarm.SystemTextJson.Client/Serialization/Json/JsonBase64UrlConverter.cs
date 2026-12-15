using System;
using System.Buffers;
using System.Buffers.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RootNamespace.Serialization.Json;

/// <summary>
/// Handles reading and writing <c>byte[]</c> properties generated from <c>contentEncoding: base64url</c>, using
/// the URL-safe alphabet with no padding. Input is accepted with or without padding.
/// </summary>
internal sealed class JsonBase64UrlConverter : JsonConverter<byte[]>
{
    private const int StackallocThreshold = 256;

    public override byte[] Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"Cannot get the value of a token type '{reader.TokenType}' as a base64url string.");
        }

        try
        {
            if (!reader.HasValueSequence && !reader.ValueIsEscaped)
            {
                return Base64Url.DecodeFromUtf8(reader.ValueSpan);
            }

            return Base64Url.DecodeFromChars(reader.GetString().AsSpan());
        }
        catch (FormatException ex)
        {
            throw new JsonException("The JSON value is not in a supported base64url format.", ex);
        }
    }

    public override void Write(Utf8JsonWriter writer, byte[] value, JsonSerializerOptions options)
    {
        // The base64url alphabet (A-Z, a-z, 0-9, '-' and '_') never needs escaping in JSON, so the quoted value is
        // written raw, skipping the escaping scan WriteStringValue would do
        int length = Base64Url.GetEncodedLength(value.Length) + 2;

        byte[]? rented = null;
        Span<byte> buffer = length <= StackallocThreshold
            ? stackalloc byte[StackallocThreshold]
            : (rented = ArrayPool<byte>.Shared.Rent(length));

        try
        {
            buffer[0] = (byte)'"';
            int bytesWritten = Base64Url.EncodeToUtf8(value, buffer.Slice(1));
            buffer[bytesWritten + 1] = (byte)'"';

            writer.WriteRawValue(buffer.Slice(0, bytesWritten + 2), skipInputValidation: true);
        }
        finally
        {
            if (rented is not null)
            {
                ArrayPool<byte>.Shared.Return(rented);
            }
        }
    }
}
