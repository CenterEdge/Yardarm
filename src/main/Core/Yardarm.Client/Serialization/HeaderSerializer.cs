using System;
using System.Collections.Generic;
using RootNamespace.Serialization.Literals;

// ReSharper disable once CheckNamespace
namespace RootNamespace.Serialization;

public static class HeaderSerializer
{
    public static string SerializePrimitive<T>(T value, string? format = null) =>
        SerializePrimitive(value, new LiteralSchemaFormat(format));

    public static string SerializePrimitive<T>(T value, in LiteralSchemaFormat format)
    {
        if (value == null)
        {
            return "";
        }

        if (value is string str)
        {
            // Short-circuit for strings
            return str;
        }

        return LiteralSerializer.Serialize(value, in format);
    }

    public static string SerializeList<T>(IEnumerable<T>? list, string? format = null) =>
        SerializeList(list, new LiteralSchemaFormat(format));

    public static string SerializeList<T>(IEnumerable<T>? list, in LiteralSchemaFormat format)
    {
        if (list == null)
        {
            return "";
        }

        return LiteralSerializer.JoinList(",", list, in format);
    }

    public static T DeserializePrimitive<T>(IEnumerable<string> values, string? format = null) =>
        DeserializePrimitive<T>(values, new LiteralSchemaFormat(format));

    public static T DeserializePrimitive<T>(IEnumerable<string> values, in LiteralSchemaFormat format)
    {
        // Rejoin the values from the header into a simple string
#if NET6_0_OR_GREATER
        string value = string.Join(',', values);
#else
        string value = string.Join(",", values);
#endif

        if (typeof(T) == typeof(string))
        {
            // Short-circuit for strings
            return (T)(object)value;
        }

        // We're not dealing with a list, so join the values back together
        return LiteralSerializer.Deserialize<T>(value, in format);
    }

    public static List<T> DeserializeList<T>(IEnumerable<string> values, string? format = null) =>
        DeserializeList<T>(values, new LiteralSchemaFormat(format));

    public static List<T> DeserializeList<T>(IEnumerable<string> values, in LiteralSchemaFormat format)
    {
        ArgumentNullException.ThrowIfNull(values);

        // Simple style header lists may arrive as one header per item, as one comma-separated
        // header, or as a mix of both. Split each value into items, trim optional whitespace,
        // and skip empty elements as required for HTTP list-based fields (RFC 9110 5.6.1).
        // Items are located by index and trimmed before a substring is taken, so each item
        // allocates at most one string, and an untrimmed single-item value reuses the original.
        List<T> result = [];
        foreach (string value in values)
        {
            int start = 0;
            while (start <= value.Length)
            {
                int end = value.IndexOf(',', start);
                if (end < 0)
                {
                    end = value.Length;
                }

                int itemStart = start;
                int itemEnd = end;
                while (itemStart < itemEnd && IsWhitespace(value[itemStart]))
                {
                    itemStart++;
                }
                while (itemEnd > itemStart && IsWhitespace(value[itemEnd - 1]))
                {
                    itemEnd--;
                }

                if (itemEnd > itemStart)
                {
                    string item = itemStart == 0 && itemEnd == value.Length
                        ? value
                        : value.Substring(itemStart, itemEnd - itemStart);

                    result.Add(LiteralSerializer.Deserialize<T>(item, in format)!);
                }

                start = end + 1;
            }
        }

        return result;
    }

    private static bool IsWhitespace(char c) => c is ' ' or '\t';
}
