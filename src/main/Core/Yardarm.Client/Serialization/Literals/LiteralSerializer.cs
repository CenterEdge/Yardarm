using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;

// ReSharper disable once CheckNamespace
namespace RootNamespace.Serialization.Literals;

/// <summary>
/// Converts literals to strings for headers, query parameters, etc.
/// </summary>
public static class LiteralSerializer
{
    public static string Serialize<T>(T value, string? format = null) =>
        Serialize(value, new LiteralSchemaFormat(format));

    /// <summary>
    /// Serializes a value using the schema format and content encoding.
    /// </summary>
    public static string Serialize<T>(T value, in LiteralSchemaFormat format)
    {
        if (LiteralConverterRegistry.Instance.TryGet(out LiteralConverter<T>? converter))
        {
            return converter.Write(value, in format);
        }

        if (value is IFormattable)
        {
            return ((IFormattable)value).ToString(format: null, CultureInfo.InvariantCulture); // constrained call avoiding boxing for value types
        }

        return value?.ToString() ?? "";
    }

#if NET6_0_OR_GREATER

    // Kept separate from the LiteralSchemaFormat overload rather than forwarding to it, since forwarding
    // would allocate a string for the format. Path interpolation passes formats as spans, often slices.
    public static bool TrySerialize<T>(T value, ReadOnlySpan<char> format, Span<char> destination, out int charsWritten)
    {
        if (LiteralConverterRegistry.Instance.TryGet(out LiteralConverter<T>? converter))
        {
            return converter.TryWrite(value, format, destination, out charsWritten);
        }

        return TrySerializeWithoutConverter(value, destination, out charsWritten);
    }

    /// <summary>
    /// Tries to serialize a value to a character buffer using the schema format and content encoding.
    /// </summary>
    public static bool TrySerialize<T>(T value, in LiteralSchemaFormat format, Span<char> destination, out int charsWritten)
    {
        if (LiteralConverterRegistry.Instance.TryGet(out LiteralConverter<T>? converter))
        {
            return converter.TryWrite(value, in format, destination, out charsWritten);
        }

        return TrySerializeWithoutConverter(value, destination, out charsWritten);
    }

    private static bool TrySerializeWithoutConverter<T>(T value, Span<char> destination, out int charsWritten)
    {
        string? strValue = null;

        if (value is not null)
        {
            if (value is IFormattable)
            {
                if (value is ISpanFormattable)
                {
                    return ((ISpanFormattable)value).TryFormat(destination, out charsWritten, format: default, provider: CultureInfo.InvariantCulture); // constrained call avoiding boxing for value types
                }

                strValue = ((IFormattable)value).ToString(format: null, CultureInfo.InvariantCulture); // constrained call avoiding boxing for value types
            }
            else
            {
                strValue = value.ToString();
            }
        }

        if (strValue is null)
        {
            charsWritten = 0;
            return true;
        }
        if (strValue.TryCopyTo(destination))
        {
            charsWritten = strValue.Length;
            return true;
        }

        charsWritten = 0;
        return false;
    }

#endif

    [return: NotNullIfNotNull(nameof(value))]
    public static T? Deserialize<T>(string? value, string? format = null) =>
        Deserialize<T>(value, new LiteralSchemaFormat(format));

    /// <summary>
    /// Deserializes a value using the schema format and content encoding.
    /// </summary>
    [return: NotNullIfNotNull(nameof(value))]
    public static T? Deserialize<T>(string? value, in LiteralSchemaFormat format)
    {
        if (LiteralConverterRegistry.Instance.TryGet(out LiteralConverter<T>? converter))
        {
            return converter.Read(value, in format);
        }

        if (value is null)
        {
            return default;
        }

        // A schema without a type, such as array items without an items schema, has nothing to parse
        // the value into, so keep the raw string
        if (typeof(T) == typeof(object))
        {
            return (T)(object)value;
        }

        // Fallback logic to cover enums without a literal converter. Enums generated from the OpenAPI specification
        // have a generated converter which maps their wire values, so this only applies to other enums.
        if (typeof(T).IsEnum)
        {
            return (T)Enum.Parse(typeof(T), value)!;
        }

        // Also check for nullable enums
        Type? underlyingType = Nullable.GetUnderlyingType(typeof(T));
        if (underlyingType is { IsEnum: true })
        {
            return (T)Enum.Parse(underlyingType, value);
        }

        ThrowHelper.ThrowInvalidOperationException($"Type '{typeof(T).FullName}' is not supported for deserialization by {nameof(LiteralSerializer)}.");
        return default!; // unreachable
    }

    public static string JoinList<T>(string separator, IEnumerable<T> list, string? format = null) =>
        JoinList(separator, list, new LiteralSchemaFormat(format));

    /// <summary>
    /// Serializes each value using the schema format and content encoding, and joins them with a separator.
    /// </summary>
    public static string JoinList<T>(string separator, IEnumerable<T> list, in LiteralSchemaFormat format)
    {
        LiteralSchemaFormat schemaFormat = format; // in parameters can't be captured by lambdas
        return string.Join(separator, list
            .Select(p => Serialize(p, in schemaFormat)));
    }

    public static List<T> DeserializeList<T>(IEnumerable<string> values, string? format = null) =>
        DeserializeList<T>(values, new LiteralSchemaFormat(format));

    /// <summary>
    /// Deserializes each value using the schema format and content encoding.
    /// </summary>
    public static List<T> DeserializeList<T>(IEnumerable<string> values, in LiteralSchemaFormat format)
    {
        LiteralSchemaFormat schemaFormat = format; // in parameters can't be captured by lambdas
        return [.. values.Select(p => Deserialize<T>(p, in schemaFormat))];
    }
}
