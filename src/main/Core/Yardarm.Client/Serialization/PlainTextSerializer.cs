using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Mime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// ReSharper disable once CheckNamespace
namespace RootNamespace.Serialization;

public class PlainTextSerializer : ITypeSerializer
{
    public static string[] SupportedMediaTypes => [MediaTypeNames.Text.Plain];

    public HttpContent Serialize<T>(T value, string mediaType, ISerializationData? serializationData = null) =>
        new StringContent(Serialize(value), Encoding.UTF8, mediaType);

    // byte[] is generated from contentEncoding: base64 or format: byte, so it is sent as standard base64 text
    private static string Serialize<T>(T value) =>
        value switch
        {
            null => "",
            byte[] bytes => Convert.ToBase64String(bytes),
            _ => value.ToString() ?? ""
        };

    public ValueTask<T> DeserializeAsync<T>(HttpContent content, ISerializationData? serializationData) =>
        DeserializeAsync<T>(content, serializationData, default);

    public async ValueTask<T> DeserializeAsync<T>(HttpContent content, ISerializationData? serializationData = null,
        // ReSharper disable once MethodOverloadWithOptionalParameter
        CancellationToken cancellationToken = default)
    {
#if NET5_0_OR_GREATER
        string value = await content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
#else
        cancellationToken.ThrowIfCancellationRequested();
        string value = await content.ReadAsStringAsync().ConfigureAwait(false);
#endif

        return Deserialize<T>(value);
    }

    public HttpContent SerializeSequence<TSequence, TElement>(TSequence value, string mediaType,
        ISerializationData? serializationData = null)
        where TSequence : IEnumerable<TElement>
        => Serialize(value, mediaType, serializationData);

    public ValueTask<TSequence> DeserializeSequenceAsync<TSequence, TElement>(HttpContent content,
        ISerializationData? serializationData = null, CancellationToken cancellationToken = default)
        => DeserializeAsync<TSequence>(content, serializationData, cancellationToken);

    private static T Deserialize<T>(string value)
    {
        if (typeof(T) == typeof(string) || typeof(T) == typeof(object))
        {
            return (T)(object)value;
        }

        if (typeof(T) == typeof(byte[]))
        {
            return (T)(object)Convert.FromBase64String(value);
        }

        ThrowHelper.ThrowInvalidOperationException($"Type '{typeof(T).FullName}' is not supported for deserialization by {nameof(PlainTextSerializer)}.");
        return default; // unreachable
    }
}
