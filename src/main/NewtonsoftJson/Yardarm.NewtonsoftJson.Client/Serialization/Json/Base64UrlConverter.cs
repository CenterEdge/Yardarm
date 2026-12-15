using System;
using System.Buffers.Text;
using Newtonsoft.Json;

namespace RootNamespace.Serialization.Json
{
    /// <summary>
    /// Handles reading and writing <c>byte[]</c> properties generated from <c>contentEncoding: base64url</c>, using
    /// the URL-safe alphabet with no padding. Input is accepted with or without padding.
    /// </summary>
    internal sealed class Base64UrlConverter : JsonConverter<byte[]>
    {
        public override byte[]? ReadJson(JsonReader reader, Type objectType, byte[]? existingValue,
            bool hasExistingValue, JsonSerializer serializer)
        {
            switch (reader.TokenType)
            {
                case JsonToken.Null:
                    return null;

                case JsonToken.String:
                    try
                    {
                        return Base64Url.DecodeFromChars(((string)reader.Value!).AsSpan());
                    }
                    catch (FormatException ex)
                    {
                        throw new JsonSerializationException("The JSON value is not in a supported base64url format.", ex);
                    }

                default:
                    throw new JsonSerializationException(
                        $"Unexpected token {reader.TokenType} when reading a base64url string.");
            }
        }

        public override void WriteJson(JsonWriter writer, byte[]? value, JsonSerializer serializer)
        {
            if (value is null)
            {
                writer.WriteNull();
            }
            else
            {
                writer.WriteValue(Base64Url.EncodeToString(value));
            }
        }
    }
}
