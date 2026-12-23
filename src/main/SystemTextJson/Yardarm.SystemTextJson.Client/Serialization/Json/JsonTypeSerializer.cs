using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Threading;
using System.Threading.Tasks;

// ReSharper disable once CheckNamespace
namespace RootNamespace.Serialization.Json;

public class JsonTypeSerializer : ITypeSerializer
{
    internal const string SerializationUnreferencedCodeMessage = "JSON serialization and deserialization might require types that cannot be statically analyzed. Use the overload that takes a JsonTypeInfo or JsonSerializerContext, or make sure all of the required types are preserved.";
    internal const string SerializationDynamicCodeMessage = "JSON serialization and deserialization might require types that cannot be statically analyzed. Use the overload that takes a JsonTypeInfo or JsonSerializerContext.";

    public static string[] SupportedMediaTypes =>
    [
        "application/json",
        "application/json-patch+json",
        "text/json"
    ];

    private readonly JsonSerializerOptions _options;

    [RequiresUnreferencedCode(SerializationUnreferencedCodeMessage)]
    [RequiresDynamicCode(SerializationDynamicCodeMessage)]
    public JsonTypeSerializer()
        : this(JsonSerializerOptions.Default)
    {
    }

    [RequiresUnreferencedCode(SerializationUnreferencedCodeMessage)]
    [RequiresDynamicCode(SerializationDynamicCodeMessage)]
    public JsonTypeSerializer(JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.MakeReadOnly(true);
        _options = options;
    }

    public JsonTypeSerializer(JsonSerializerContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _options = context.Options;
    }

    private JsonTypeSerializer(JsonSerializerContext context, Action<JsonSerializerOptions>? configureOptions = null)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (configureOptions is null)
        {
            _options = context.Options;
        }
        else
        {
            var options = new JsonSerializerOptions(context.Options);
            configureOptions(options);
            options.MakeReadOnly();

            _options = options;
        }
    }

    /// <summary>
    /// Create a new <see cref="JsonTypeSerializer"/> instance with the default configuration.
    /// </summary>
    /// <param name="configureOptions">Optional callback to extend the default <see cref="JsonSerializerOptions"/>.</param>
    /// <returns>A new <see cref="JsonTypeSerializer"/> instance.</returns>
    public static JsonTypeSerializer CreateDefault(Action<JsonSerializerOptions>? configureOptions = null) =>
        new(ModelSerializerContext.Default, configureOptions);

    public HttpContent Serialize<T>(T value, string mediaType, ISerializationData? serializationData = null)
    {
        // The body of a request is always nullable, but the serializer context only has metadata for the underlying type
        // of a value type such as an enum or union. A value which isn't null is the same JSON for either type.
        Type type = value is not null
            ? Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T)
            : typeof(T);

        return JsonContent.Create(value, _options.GetTypeInfo(type),
            new MediaTypeHeaderValue(mediaType) { CharSet = Encoding.UTF8.WebName });
    }

    public ValueTask<T> DeserializeAsync<T>(HttpContent content, ISerializationData? serializationData) =>
        DeserializeAsync<T>(content, serializationData, default);

    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2026",
        Justification = "Incompatible constructors are marked with RequiresUnreferencedCode")]
    [UnconditionalSuppressMessage("Aot", "IL3050",
        Justification = "Incompatible constructors are marked with RequiresDynamicCode")]
    public ValueTask<T> DeserializeAsync<T>(HttpContent content, ISerializationData? serializationData = null,
        // ReSharper disable once MethodOverloadWithOptionalParameter
        CancellationToken cancellationToken = default) =>
        new(content.ReadFromJsonAsync<T>(_options, cancellationToken)!);

    public HttpContent SerializeSequence<TSequence, TElement>(TSequence value, string mediaType,
        ISerializationData? serializationData = null)
        where TSequence : IEnumerable<TElement>
        => Serialize(value, mediaType, serializationData);

    /// <summary>
    /// Deserializes a JSON array as a sequence. If <typeparamref name="TSequence"/> is
    /// <see cref="IAsyncEnumerable{T}"/> of <typeparamref name="TElement"/>, the result is returned immediately and the
    /// content isn't read until the first item is enumerated. Otherwise the array is deserialized as a single value.
    /// </summary>
    public ValueTask<TSequence> DeserializeSequenceAsync<TSequence, TElement>(HttpContent content,
        ISerializationData? serializationData = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (typeof(TSequence) == typeof(IAsyncEnumerable<TElement>))
        {
            return new((TSequence)(object)new JsonStreamingEnumerable<TElement>(content,
                (JsonTypeInfo<TElement>)_options.GetTypeInfo(typeof(TElement)), topLevelValues: false,
                cancellationToken));
        }

        return DeserializeAsync<TSequence>(content, serializationData, cancellationToken);
    }
}
