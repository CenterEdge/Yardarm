using System;
using System.Buffers.Text;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;

namespace RootNamespace.Serialization;

/// <summary>
/// Defines how to serialize multipart/form-data properties.
/// </summary>
/// <typeparam name="T">Type of schema to be serialized.</typeparam>
/// <typeparam name="TProperty">Type of the property to be serialized.</typeparam>
internal sealed class MultipartPropertyInfo<T, TProperty> : MultipartPropertyInfo<T>
{
    private readonly Func<T, TProperty> _propertyGetter;

    public MultipartPropertyInfo(Func<T, TProperty> propertyGetter,
        Func<T, MultipartFieldDetails?> detailsGetter,
        string propertyName,
        params string[] mediaTypes)
        : base(detailsGetter, propertyName, mediaTypes)
    {
        ArgumentNullException.ThrowIfNull(propertyGetter);

        _propertyGetter = propertyGetter;
    }

    /// <summary>
    /// The JSON Schema <c>contentEncoding</c> of the part, or null if the part is not encoded.
    /// </summary>
    public string? ContentEncoding { get; set; }

    protected override HttpContent Serialize(ITypeSerializerRegistry typeSerializerRegistry,
        string mediaType, T value)
    {
        TProperty property = _propertyGetter(value);

        // OpenAPI treats contentEncoding on a multipart part as the equivalent Content-Transfer-Encoding,
        // so the part body stays base64 text rather than raw bytes.
        if (property is byte[] bytes && string.Equals(ContentEncoding, "base64", StringComparison.OrdinalIgnoreCase))
        {
            var content = new ByteArrayContent(Encoding.ASCII.GetBytes(Convert.ToBase64String(bytes)));
            content.Headers.ContentType = MediaTypeHeaderValue.Parse(mediaType);
            content.Headers.TryAddWithoutValidation("Content-Transfer-Encoding", "base64");
            return content;
        }

        // MIME has no base64url Content-Transfer-Encoding, so the part is sent as base64url text with no header
        if (property is byte[] urlBytes && Base64UrlEncoding.IsBase64Url(ContentEncoding))
        {
            var contentType = MediaTypeHeaderValue.Parse(mediaType);

            // A JSON part holds the text as a JSON string. The base64url alphabet never needs escaping in JSON.
            string text = IsJsonMediaType(contentType.MediaType)
                ? $"\"{Base64Url.EncodeToString(urlBytes)}\""
                : Base64Url.EncodeToString(urlBytes);

            var content = new ByteArrayContent(Encoding.ASCII.GetBytes(text));
            content.Headers.ContentType = contentType;
            return content;
        }

        return typeSerializerRegistry.Serialize(property, mediaType);
    }

    private static bool IsJsonMediaType(string? mediaType) =>
        mediaType is not null
        && (string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase)
            || mediaType.EndsWith("+json", StringComparison.OrdinalIgnoreCase));
}
