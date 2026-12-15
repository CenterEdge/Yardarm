using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using RootNamespace.Serialization.Literals;

// ReSharper disable once CheckNamespace
namespace RootNamespace.Serialization;

internal ref struct QueryStringBuilder(string uri)
{
    private readonly StringBuilder _stringBuilder = new(uri);
    private bool _hasFirstParameter = false;

    public override readonly string ToString() => _stringBuilder.ToString();

    /// <summary>
    /// Append a primitive.
    /// </summary>
    /// <typeparam name="T">Type of primitive.</typeparam>
    /// <param name="name">Name of the query parameter. Should be URL encoded.</param>
    /// <param name="value">Value to serialize.</param>
    /// <param name="allowReserved">If true, do not URL encode RFC 3986 reserved characters in the serialized value. See <see cref="EscapeAllowReserved(string)"/>.</param>
    /// <param name="format">Open API format specifier, i.e. "date" or "date-time".</param>
    /// <remarks>
    /// Null values are ignored.
    /// </remarks>
    public void AppendPrimitive<T>(string name, T value, bool allowReserved, string? format = null) =>
        AppendPrimitive(name, value, allowReserved, new LiteralSchemaFormat(format));

    /// <inheritdoc cref="AppendPrimitive{T}(string, T, bool, string?)"/>
    /// <param name="format">OpenAPI schema format and content encoding.</param>
    public void AppendPrimitive<T>(string name, T value, bool allowReserved, in LiteralSchemaFormat format)
    {
        if (value is null)
        {
            return;
        }

        Append(name, EscapeValue(value, allowReserved, format));
    }

    /// <summary>
    /// Append a list of primitives.
    /// </summary>
    /// <typeparam name="T">Type of primitive.</typeparam>
    /// <param name="name">Name of the query parameter. Should be URL encoded.</param>
    /// <param name="list">List of values to serialize.</param>
    /// <param name="explode">If true, add a separate query parameter for each item in the list.</param>
    /// <param name="delimiter">If <paramref name="explode"/> is <c>false</c>, this string separates each value.</param>
    /// <param name="allowReserved">If true, do not URL encode RFC 3986 reserved characters in the serialized values. See <see cref="EscapeAllowReserved(string)"/>.</param>
    /// <param name="format">Open API format specifier, i.e. "date" or "date-time".</param>
    /// <remarks>
    /// Null values are ignored. Also, <paramref name="delimiter"/> is not url-encoded, special characters should be encoded in advance.
    /// </remarks>
    public void AppendList<T>(string name, IEnumerable<T>? list, bool explode, string delimiter, bool allowReserved, string? format = null) =>
        AppendList(name, list, explode, delimiter, allowReserved, new LiteralSchemaFormat(format));

    /// <inheritdoc cref="AppendList{T}(string, IEnumerable{T}?, bool, string, bool, string?)"/>
    /// <param name="format">OpenAPI schema format and content encoding.</param>
    public void AppendList<T>(string name, IEnumerable<T>? list, bool explode, string delimiter, bool allowReserved, in LiteralSchemaFormat format)
    {
        if (list is null)
        {
            return;
        }

        if (explode)
        {
            foreach (T item in list)
            {
                if (item is not null)
                {
                    Append(name, EscapeValue(item, allowReserved, format));
                }
            }
        }
        else
        {
            // Append without a value first, leaves a trailing "="
            Append(name, "");

            bool first = true;
            foreach (T item in list)
            {
                if (item is not null)
                {
                    if (first)
                    {
                        first = false;
                    }
                    else
                    {
                        _stringBuilder.Append(delimiter);
                    }

                    _stringBuilder.Append(EscapeValue(item, allowReserved, format));
                }
            }
        }
    }

    /// <summary>
    /// Append an object as a set of key/value pairs.
    /// </summary>
    /// <typeparam name="T">Type of property values.</typeparam>
    /// <param name="name">Name of the query parameter. Should be URL encoded.</param>
    /// <param name="properties">Property names and values to serialize.</param>
    /// <param name="explode">If true, add a separate query parameter for each property, named by the property key.</param>
    /// <param name="delimiter">If <paramref name="explode"/> is <c>false</c>, this string separates each key and value.</param>
    /// <param name="allowReserved">If true, do not URL encode RFC 3986 reserved characters in the serialized values, or in the keys when not exploded. See <see cref="EscapeAllowReserved(string)"/>.</param>
    /// <param name="format">Open API format specifier, i.e. "date" or "date-time".</param>
    /// <remarks>
    /// Null values are ignored. Also, <paramref name="delimiter"/> is not url-encoded, special characters should be encoded in advance.
    /// When exploded, property keys are always URL encoded since they become query parameter names.
    /// </remarks>
    public void AppendObject<T>(string name, IEnumerable<KeyValuePair<string, T>>? properties, bool explode, string delimiter, bool allowReserved, string? format = null) =>
        AppendObject(name, properties, explode, delimiter, allowReserved, new LiteralSchemaFormat(format));

    /// <inheritdoc cref="AppendObject{T}(string, IEnumerable{KeyValuePair{string, T}}?, bool, string, bool, string?)"/>
    /// <param name="format">OpenAPI schema format and content encoding.</param>
    public void AppendObject<T>(string name, IEnumerable<KeyValuePair<string, T>>? properties, bool explode, string delimiter, bool allowReserved, in LiteralSchemaFormat format)
    {
        if (properties is null)
        {
            return;
        }

        if (explode)
        {
            foreach (KeyValuePair<string, T> property in properties)
            {
                if (property.Value is not null)
                {
                    Append(Uri.EscapeDataString(property.Key), EscapeValue(property.Value, allowReserved, format));
                }
            }
        }
        else
        {
            bool first = true;
            foreach (KeyValuePair<string, T> property in properties)
            {
                if (property.Value is not null)
                {
                    if (first)
                    {
                        // Delay appending the parameter name so objects without values are omitted
                        Append(name, "");
                        first = false;
                    }
                    else
                    {
                        _stringBuilder.Append(delimiter);
                    }

                    _stringBuilder.Append(Escape(property.Key, allowReserved));
                    _stringBuilder.Append(delimiter);
                    _stringBuilder.Append(EscapeValue(property.Value, allowReserved, format));
                }
            }
        }
    }

    /// <summary>
    /// Serialize a property value for use with <see cref="AppendObject{T}"/>.
    /// </summary>
    /// <typeparam name="T">Type of the value.</typeparam>
    /// <param name="value">Value to serialize.</param>
    /// <param name="format">Open API format specifier, i.e. "date" or "date-time".</param>
    /// <returns>The serialized value, or <c>null</c> if <paramref name="value"/> is <c>null</c>.</returns>
    /// <remarks>
    /// When <typeparamref name="T"/> is <see cref="object"/>, such as System.Text.Json additional properties,
    /// boxed booleans and date/time values are serialized with their typed literal converter so they match
    /// declared properties of the same type.
    /// </remarks>
    public static string? SerializeProperty<T>(T value, string? format = null) =>
        SerializeProperty(value, new LiteralSchemaFormat(format));

    /// <inheritdoc cref="SerializeProperty{T}(T, string?)"/>
    /// <param name="format">OpenAPI schema format and content encoding.</param>
    public static string? SerializeProperty<T>(T value, in LiteralSchemaFormat format)
    {
        if (value is null)
        {
            return null;
        }

        // typeof(T) is a JIT-time constant, so this branch is removed for every other T and value types are
        // never boxed. When T is object the value is already boxed and the cast is a no-op.
        if (typeof(T) == typeof(object))
        {
            return SerializeBoxed((object)value, in format);
        }

        return LiteralSerializer.Serialize(value, in format);
    }

    // The literal converter is selected by the static type, so a boxed value must be unboxed to its runtime
    // type to use its typed converter.
    private static string SerializeBoxed(object value, in LiteralSchemaFormat format) =>
        value switch
        {
            bool b => LiteralSerializer.Serialize(b, format),
            DateTime dateTime => LiteralSerializer.Serialize(dateTime, format),
            DateTimeOffset dateTimeOffset => LiteralSerializer.Serialize(dateTimeOffset, format),
            TimeSpan timeSpan => LiteralSerializer.Serialize(timeSpan, format),
            byte[] bytes => LiteralSerializer.Serialize(bytes, format),
#if NET6_0_OR_GREATER
            DateOnly dateOnly => LiteralSerializer.Serialize(dateOnly, format),
            TimeOnly timeOnly => LiteralSerializer.Serialize(timeOnly, format),
#endif
            _ => LiteralSerializer.Serialize(value, format)
        };

    /// <summary>
    /// Combine serialized declared properties with additional properties for use with <see cref="AppendObject{T}"/>.
    /// </summary>
    /// <typeparam name="T">Type of the additional property values.</typeparam>
    /// <param name="properties">Declared properties, already serialized with <see cref="SerializeProperty{T}"/>.</param>
    /// <param name="additionalProperties">Additional properties to serialize after the declared properties.</param>
    /// <param name="format">Open API format specifier for the additional property values, i.e. "date" or "date-time".</param>
    /// <returns>The declared properties followed by the serialized additional properties.</returns>
    public static IEnumerable<KeyValuePair<string, string?>> SerializeProperties<T>(
        IEnumerable<KeyValuePair<string, string?>> properties,
        IEnumerable<KeyValuePair<string, T>>? additionalProperties,
        string? format = null) =>
        SerializeProperties(properties, additionalProperties, new LiteralSchemaFormat(format));

    /// <inheritdoc cref="SerializeProperties{T}(IEnumerable{KeyValuePair{string, string?}}, IEnumerable{KeyValuePair{string, T}}?, string?)"/>
    /// <param name="format">OpenAPI schema format and content encoding for the additional property values.</param>
    public static IEnumerable<KeyValuePair<string, string?>> SerializeProperties<T>(
        IEnumerable<KeyValuePair<string, string?>> properties,
        IEnumerable<KeyValuePair<string, T>>? additionalProperties,
        LiteralSchemaFormat format) // Iterators can't have in parameters
    {
        foreach (KeyValuePair<string, string?> property in properties)
        {
            yield return property;
        }

        if (additionalProperties is not null)
        {
            foreach (KeyValuePair<string, T> property in additionalProperties)
            {
                yield return new KeyValuePair<string, string?>(property.Key, SerializeProperty(property.Value, format));
            }
        }
    }

    private void Append(string name, string value)
    {
        if (_hasFirstParameter)
        {
            _stringBuilder.Append('&');
        }
        else
        {
            _stringBuilder.Append('?');
            _hasFirstParameter = true;
        }

        _stringBuilder.Append(name);
        _stringBuilder.Append('=');
        _stringBuilder.Append(value);
    }

    private static string EscapeValue<T>(T value, bool allowReserved, in LiteralSchemaFormat format) =>
        Escape(LiteralSerializer.Serialize(value, format), allowReserved);

    /// <summary>
    /// Percent-encode a string for use in a query string.
    /// </summary>
    /// <param name="value">Value to encode.</param>
    /// <param name="allowReserved">
    /// If true, leave RFC 3986 reserved characters and valid percent-encoded triplets unencoded,
    /// see <see cref="EscapeAllowReserved(string)"/>. Otherwise, encode everything except unreserved characters.
    /// </param>
    /// <returns>The encoded value.</returns>
    public static string Escape(string value, bool allowReserved) =>
        allowReserved
            ? EscapeAllowReserved(value)
            : Uri.EscapeDataString(value);

    /// <summary>
    /// Percent-encode a string for a parameter with <c>allowReserved</c> set to true.
    /// </summary>
    /// <param name="value">Value to encode.</param>
    /// <returns>The encoded value.</returns>
    /// <remarks>
    /// <para>
    /// This follows RFC 6570 reserved expansion, which OpenAPI uses to define <c>allowReserved</c>.
    /// RFC 3986 unreserved characters (<c>A-Z a-z 0-9 - . _ ~</c>) and reserved characters
    /// (<c>: / ? # [ ] @ ! $ &amp; ' ( ) * + , ; =</c>) are left unencoded. All other characters,
    /// including space, <c>"</c>, <c>&lt;</c>, <c>&gt;</c>, <c>\</c>, <c>^</c>, <c>`</c>, <c>{</c>,
    /// <c>|</c>, <c>}</c>, control characters and non-ASCII characters, are percent-encoded as UTF-8.
    /// </para>
    /// <para>
    /// A <c>%</c> followed by two hexadecimal digits is treated as an existing percent-encoded triplet
    /// and passed through unchanged, so pre-encoded values are not double-encoded. Any other <c>%</c>
    /// is encoded as <c>%25</c>.
    /// </para>
    /// </remarks>
    public static string EscapeAllowReserved(string value)
    {
        // Allocated on the first character which requires encoding
        StringBuilder? builder = null;

        // Start of the pending run of characters which are allowed as-is
        int copyStart = 0;

        int i = 0;
        while (i < value.Length)
        {
            if (!RequiresEscape(value, i))
            {
                i++;
                continue;
            }

            // Find the end of the run of characters which require encoding. Encoding the run as a unit
            // keeps surrogate pairs together so they are encoded as a single UTF-8 sequence.
            int escapeStart = i;
            do
            {
                i++;
            } while (i < value.Length && RequiresEscape(value, i));

            builder ??= new StringBuilder(value.Length + 16);
            builder.Append(value, copyStart, escapeStart - copyStart);
            builder.Append(Uri.EscapeDataString(value.Substring(escapeStart, i - escapeStart)));
            copyStart = i;

            if (i < value.Length)
            {
                // The do/while stopped on a character which is allowed as-is, skip checking it again
                i++;
            }
        }

        if (builder is null)
        {
            // Nothing required encoding
            return value;
        }

        builder.Append(value, copyStart, value.Length - copyStart);
        return builder.ToString();
    }

    private static bool RequiresEscape(string value, int index)
    {
        char ch = value[index];

        if (ch == '%')
        {
            // Pass through valid percent-encoded triplets
            return index + 2 >= value.Length
                || !IsHexDigit(value[index + 1])
                || !IsHexDigit(value[index + 2]);
        }

        return !IsUnreservedOrReserved(ch);
    }

    // Bitmasks of the ASCII characters allowed unencoded: RFC 3986 unreserved (A-Z a-z 0-9 - . _ ~),
    // gen-delims (: / ? # [ ] @) and sub-delims (! $ & ' ( ) * + , ; =). Bit N of the low mask is
    // char N (0-63), bit N of the high mask is char N + 64 (64-127). '%' is not set, it is handled separately.
    private const ulong UnreservedOrReservedLowMask = 0xAFFF_FFDA_0000_0000;
    private const ulong UnreservedOrReservedHighMask = 0x47FF_FFFE_AFFF_FFFF;

    private static bool IsUnreservedOrReserved(char ch) =>
        ch < 64
            ? ((UnreservedOrReservedLowMask >> ch) & 1) != 0
            : ch < 128 && ((UnreservedOrReservedHighMask >> (ch - 64)) & 1) != 0;

    // Setting bit 0x20 folds 'A'-'F' onto 'a'-'f'. No other char lands in 'a'-'f' (0x61-0x66): that
    // would need bits outside 0x20 to differ from 'a'-'f', which the OR leaves unchanged. The unsigned
    // subtraction turns each range test into a single comparison, since values below the range wrap high.
    private static bool IsHexDigit(char ch) =>
        (uint)(ch - '0') <= '9' - '0'
        || (uint)((ch | 0x20) - 'a') <= 'f' - 'a';

    [return: NotNullIfNotNull(nameof(uri))]
    public static Uri? AppendQueryParameter(Uri? uri, string name, string value)
    {
        if (uri is null)
        {
            return null;
        }

        var builder = new UriBuilder(uri);

        if (builder.Query.Length > 0)
        {
            builder.Query = $"{builder.Query}&{Uri.EscapeDataString(name)}={Uri.EscapeDataString(value)}";
        }
        else
        {
            builder.Query = $"?{Uri.EscapeDataString(name)}={Uri.EscapeDataString(value)}";
        }

        return builder.Uri;
    }
}
