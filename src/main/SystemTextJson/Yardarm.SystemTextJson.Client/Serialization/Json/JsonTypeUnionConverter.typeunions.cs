using System;
using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using RootNamespace.Serialization.Literals;

namespace RootNamespace.Serialization.Json;

/// <summary>
/// A <see cref="JsonConverter{T}"/> for unions of simple types, such as <c>union PetId(Guid, long)</c>. The union is
/// serialized as the value it contains.
/// </summary>
/// <remarks>
/// The case is chosen by the kind of JSON value and then as the first case, in the order listed by
/// <typeparamref name="TCases"/>, which accepts it. Values are read and written by the <see cref="LiteralConverter{T}"/>
/// registered for the type of the case, so they have the same format in JSON as in paths, query strings, and headers. The exception is <see cref="Uri"/>,
/// which is written as its original string to match System.Text.Json.
/// </remarks>
/// <typeparam name="TUnion">Type of the union.</typeparam>
/// <typeparam name="TCases">Type which lists the cases of the union.</typeparam>
internal sealed class JsonTypeUnionConverter<TUnion, TCases> : JsonConverter<TUnion>
    where TUnion : struct, IUnion
    where TCases : struct, ITypeUnionCases<TUnion>
{
    private readonly TypeUnionCase<TUnion>[] _cases = default(TCases).Cases;

    /// <inheritdoc />
    public override TUnion Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        TUnion result;
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                string stringValue = reader.GetString()!;
                if (TryRead(TypeUnionCaseKind.String, stringValue, out result)
                    || ((options.NumberHandling & JsonNumberHandling.AllowReadingFromString) != 0
                        && TryRead(TypeUnionCaseKind.Number, stringValue, out result)))
                {
                    return result;
                }
                break;

            case JsonTokenType.Number:
                if (TryRead(TypeUnionCaseKind.Number, GetNumberLiteral(in reader), out result))
                {
                    return result;
                }
                break;

            case JsonTokenType.True:
                if (TryRead(TypeUnionCaseKind.Boolean, "true", out result))
                {
                    return result;
                }
                break;

            case JsonTokenType.False:
                if (TryRead(TypeUnionCaseKind.Boolean, "false", out result))
                {
                    return result;
                }
                break;
        }

        // Don't include the value, since it may be sensitive
        ThrowJsonException($"The JSON {reader.TokenType} is not valid for any case of union type '{typeof(TUnion).FullName}'.");
        return default;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TUnion value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(options);

        object? caseValue = value.Value;
        if (caseValue is null)
        {
            ThrowJsonException($"Union type '{typeof(TUnion).FullName}' may not contain a null value.");
        }

        foreach (TypeUnionCase<TUnion> unionCase in _cases)
        {
            if (unionCase.IsMatch(caseValue))
            {
                Write(writer, unionCase, caseValue, options);
                return;
            }
        }

        ThrowJsonException(
            $"Union type '{typeof(TUnion).FullName}' does not have a case with type '{caseValue.GetType().FullName}'.");
    }

    private static void Write(Utf8JsonWriter writer, TypeUnionCase<TUnion> unionCase, object value, JsonSerializerOptions options)
    {
        switch (unionCase.Kind)
        {
            case TypeUnionCaseKind.Boolean when value is bool boolValue:
                writer.WriteBooleanValue(boolValue);
                break;

            case TypeUnionCaseKind.Number when (options.NumberHandling & JsonNumberHandling.WriteAsString) == 0:
                WriteNumber(writer, unionCase, value);
                break;

            case TypeUnionCaseKind.String when value is Uri uriValue:
                // The literal is unescaped, which could make it an invalid URI
                writer.WriteStringValue(uriValue.OriginalString);
                break;

            default:
                writer.WriteStringValue(unionCase.Write(value));
                break;
        }
    }

    private static void WriteNumber(Utf8JsonWriter writer, TypeUnionCase<TUnion> unionCase, object value)
    {
        switch (value)
        {
            // Literals for these types don't round-trip on .NET Framework, but the writer accounts for that
            case double doubleValue:
                writer.WriteNumberValue(doubleValue);
                break;

            case float floatValue:
                writer.WriteNumberValue(floatValue);
                break;

            default:
                writer.WriteRawValue(unionCase.Write(value));
                break;
        }
    }

    private bool TryRead(TypeUnionCaseKind kind, string value, out TUnion result)
    {
        foreach (TypeUnionCase<TUnion> unionCase in _cases)
        {
            if (unionCase.Kind == kind && unionCase.TryRead(value, out result))
            {
                return true;
            }
        }

        result = default;
        return false;
    }

    private static string GetNumberLiteral(in Utf8JsonReader reader)
    {
#if NET6_0_OR_GREATER
        return reader.HasValueSequence
            ? Encoding.UTF8.GetString(reader.ValueSequence)
            : Encoding.UTF8.GetString(reader.ValueSpan);
#else
        return Encoding.UTF8.GetString(reader.HasValueSequence
            ? reader.ValueSequence.ToArray()
            : reader.ValueSpan.ToArray());
#endif
    }

    [DoesNotReturn]
    private static void ThrowJsonException(string message) => throw new JsonException(message);
}
