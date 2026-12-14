using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using RootNamespace.Serialization.Literals;

// ReSharper disable once CheckNamespace
namespace RootNamespace.Serialization;

public class PlainTextSerializer : ITypeSerializer
{
    public static string[] SupportedMediaTypes => [MediaTypeNames.Text.Plain];

    public HttpContent Serialize<T>(T value, string mediaType, ISerializationData? serializationData = null)
    {
        if (value is Stream stream)
        {
            // Stream is generated from binary schemas, so its bytes are sent as-is
            return new StreamContent(stream)
            {
                Headers = { ContentType = new MediaTypeHeaderValue(mediaType) }
            };
        }

        // byte[] is generated from contentEncoding: base64 or format: byte, so it is sent as standard base64 text.
        // Check the runtime type because LiteralSerializer finds converters by T, which may be object.
        string text = value is byte[] bytes
            ? Convert.ToBase64String(bytes)
            // Other scalars use the same literal formatting as parameters, so enums are sent as their wire values
            // and the schema format, such as date, is applied
            : LiteralSerializer.Serialize(value, GetFormat(serializationData));

        return new StringContent(text, Encoding.UTF8, mediaType);
    }

    public ValueTask<T> DeserializeAsync<T>(HttpContent content, ISerializationData? serializationData) =>
        DeserializeAsync<T>(content, serializationData, default);

    public async ValueTask<T> DeserializeAsync<T>(HttpContent content, ISerializationData? serializationData = null,
        // ReSharper disable once MethodOverloadWithOptionalParameter
        CancellationToken cancellationToken = default)
    {
        if (typeof(T) == typeof(Stream))
        {
#if NET5_0_OR_GREATER
            return (T)(object)await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
#else
            cancellationToken.ThrowIfCancellationRequested();
            return (T)(object)await content.ReadAsStreamAsync().ConfigureAwait(false);
#endif
        }

#if NET5_0_OR_GREATER
        string value = await content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
#else
        cancellationToken.ThrowIfCancellationRequested();
        string value = await content.ReadAsStringAsync().ConfigureAwait(false);
#endif

        // Scalars use the same literal parsing as parameters, so enums are read by their wire values
        return LiteralSerializer.Deserialize<T>(value, GetFormat(serializationData));
    }

    private static string? GetFormat(ISerializationData? serializationData) =>
        (serializationData as PlainTextSerializationData)?.Format;

    public HttpContent SerializeSequence<TSequence, TElement>(TSequence value, string mediaType,
        ISerializationData? serializationData = null)
        where TSequence : IEnumerable<TElement>
        => Serialize(value, mediaType, serializationData);

    public ValueTask<TSequence> DeserializeSequenceAsync<TSequence, TElement>(HttpContent content,
        ISerializationData? serializationData = null, CancellationToken cancellationToken = default)
        => DeserializeAsync<TSequence>(content, serializationData, cancellationToken);
}
