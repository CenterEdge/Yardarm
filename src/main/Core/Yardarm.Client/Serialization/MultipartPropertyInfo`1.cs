using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;

namespace RootNamespace.Serialization;

/// <summary>
/// Defines how to serialize multipart/form-data properties.
/// </summary>
/// <typeparam name="T">Type of schema to be serialized.</typeparam>
public abstract class MultipartPropertyInfo<T>
{
    private readonly Func<T, MultipartFieldDetails?> _detailsGetter;

    public string PropertyName { get; }

    public IReadOnlyCollection<string> MediaTypes { get; }

    protected MultipartPropertyInfo(Func<T, MultipartFieldDetails?> detailsGetter,
        string propertyName, params string[] mediaTypes)
    {
        ArgumentNullException.ThrowIfNull(detailsGetter);
        ArgumentNullException.ThrowIfNull(propertyName);
        ArgumentNullException.ThrowIfNull(mediaTypes);

        _detailsGetter = detailsGetter;
        PropertyName = propertyName;
        MediaTypes = new ReadOnlyCollection<string>(mediaTypes);
    }

    public HttpContent Serialize(ITypeSerializerRegistry typeSerializerRegistry, T value)
    {
        string mediaType = _detailsGetter(value)?.ContentType ?? MediaTypes.First();

        return Serialize(typeSerializerRegistry, mediaType, value);
    }

    protected abstract HttpContent Serialize(ITypeSerializerRegistry typeSerializerRegistry,
        string mediaType, T value);

    public MultipartFieldDetails? GetDetails(T value) => _detailsGetter(value);

    public static MultipartPropertyInfo<T> Create<TProperty>(
        Func<T, TProperty> propertyGetter, Func<T, MultipartFieldDetails?> detailsGetter,
        string propertyName, params string[] mediaTypes) =>
        new MultipartPropertyInfo<T, TProperty>(propertyGetter, detailsGetter, propertyName, mediaTypes);

    /// <summary>
    /// Creates a property whose part body is encoded with the given <c>contentEncoding</c>, such as <c>base64</c>.
    /// The part is sent with a matching <c>Content-Transfer-Encoding</c> header.
    /// </summary>
    public static MultipartPropertyInfo<T> CreateWithContentEncoding<TProperty>(
        Func<T, TProperty> propertyGetter, Func<T, MultipartFieldDetails?> detailsGetter,
        string propertyName, string contentEncoding, params string[] mediaTypes) =>
        new MultipartPropertyInfo<T, TProperty>(propertyGetter, detailsGetter, propertyName, mediaTypes)
        {
            ContentEncoding = contentEncoding
        };
}
