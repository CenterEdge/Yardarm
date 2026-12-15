using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using RootNamespace.Serialization.Literals;

// ReSharper disable once CheckNamespace
namespace RootNamespace.Serialization;

internal static class PathSegmentSerializer
{
    public static string Serialize<T>(string name, T value, PathSegmentStyle style = PathSegmentStyle.Simple, string? format = null) =>
        Serialize(name, value, style, new LiteralSchemaFormat(format));

    public static string Serialize<T>(string name, T value, PathSegmentStyle style, in LiteralSchemaFormat format) =>
        style switch
        {
            PathSegmentStyle.Simple => SerializeSimple(value, format),
            PathSegmentStyle.Label => SerializeLabel(value, format),
            PathSegmentStyle.Matrix => SerializeMatrix(name, value, format),
            _ => throw new InvalidEnumArgumentException(nameof(style), (int)style, typeof(PathSegmentStyle))
        };

    public static string SerializeList<T>(string name, IEnumerable<T>? values, PathSegmentStyle style = PathSegmentStyle.Simple, bool explode = false, string? format = null) =>
        SerializeList(name, values, style, explode, new LiteralSchemaFormat(format));

    public static string SerializeList<T>(string name, IEnumerable<T>? values, PathSegmentStyle style, bool explode, in LiteralSchemaFormat format)
    {
        // A null list is written like an empty one, with only the style prefix, as PathSegmentInterpolatedStringHandler does
        values ??= [];

        if (values is IEnumerable<byte[]?> byteArrays)
        {
            // Lambdas can't capture in parameters
            LiteralSchemaFormat schemaFormat = format;

            // The values are already serialized, so they're joined without a format
            return SerializeListCore(name, byteArrays.Select(p => p is null ? "" : SerializeBytes(p, in schemaFormat)),
                style, explode, format: default);
        }

        return SerializeListCore(name, values, style, explode, in format);
    }

    private static string SerializeListCore<T>(string name, IEnumerable<T> values, PathSegmentStyle style, bool explode, in LiteralSchemaFormat format) =>
        style switch
        {
            PathSegmentStyle.Simple => LiteralSerializer.JoinList(",", values,  format),
            PathSegmentStyle.Label => "." + LiteralSerializer.JoinList(".", values, format),
            PathSegmentStyle.Matrix =>
                $";{name}={LiteralSerializer.JoinList(explode ? $";{name}=" : ",", values, format)}",
            _ => throw new InvalidEnumArgumentException(nameof(style), (int)style, typeof(PathSegmentStyle))
        };

#if NET6_0_OR_GREATER

    public static string Build(PathSegmentInterpolatedStringHandler handler) =>
        handler.ToStringAndClear();

#pragma warning disable IDE0060 // Remove unused parameter
    public static string Build(Span<char> initialBuffer, [InterpolatedStringHandlerArgument(nameof(initialBuffer))] PathSegmentInterpolatedStringHandler handler) =>
        handler.ToStringAndClear();
#pragma warning restore IDE0060 // Remove unused parameter

#endif

    private static string SerializeSimple<T>(T value, in LiteralSchemaFormat format)
    {
        if (value is null)
        {
            return "";
        }

        if (value is string str)
        {
            // Short-circuit for strings
            return str;
        }

        return SerializeScalar(value, format);
    }

    private static string SerializeLabel<T>(T value, in LiteralSchemaFormat format)
    {
        if (value is null)
        {
            return ".";
        }

        if (value is string str)
        {
            // Short-circuit for strings
            return "." + str;
        }

        return "." + SerializeScalar(value, format);
    }

    private static string SerializeMatrix<T>(string name, T value, in LiteralSchemaFormat format)
    {
        if (value is null)
        {
            return $";{name}=";
        }

        if (value is string str)
        {
            // Short-circuit for strings
            return $";{name}={str}";
        }

        return $";{name}={SerializeScalar(value, format)}";
    }

    private static string SerializeScalar<T>(T value, in LiteralSchemaFormat format) =>
        value is byte[] bytes
            ? SerializeBytes(bytes, in format)
            : LiteralSerializer.Serialize(value, format);

    // byte[] values go through the literal converter so it receives the schema format and content encoding.
    // Standard base64 may contain '/', '+' and '=', so it is escaped to stay within one path segment. The base64url
    // alphabet is URL-safe, so it is not escaped.
    private static string SerializeBytes(byte[] value, in LiteralSchemaFormat format)
    {
        string serialized = LiteralSerializer.Serialize(value, in format);

        return Base64UrlEncoding.IsBase64Url(format.ContentEncoding)
            ? serialized
            : Uri.EscapeDataString(serialized);
    }

    internal static string EscapeBase64(byte[] value) =>
        Uri.EscapeDataString(Convert.ToBase64String(value));
}
