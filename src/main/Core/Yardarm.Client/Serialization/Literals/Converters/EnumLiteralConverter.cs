using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.Serialization;
using RootNamespace.Internal;

namespace RootNamespace.Serialization.Literals.Converters;

/// <summary>
/// Literal converter for enums which uses the <see cref="EnumMemberAttribute"/> value of each member as its
/// wire value, falling back to the member name when the attribute is absent.
/// </summary>
/// <typeparam name="T">Enum type to convert.</typeparam>
/// <remarks>
/// The <see cref="DynamicallyAccessedMembersAttribute"/> on <typeparamref name="T"/> preserves the enum's fields
/// and their attributes when trimming, so the reflection used to build the mapping is trim and AOT compatible.
/// The mapping is built once per converter instance, and <see cref="LiteralConverterRegistry"/> caches converters.
/// </remarks>
internal sealed class EnumLiteralConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] T>
    : ValueTypeLiteralConverter<T>
    where T : struct, Enum
{
    private readonly FrozenDictionary<T, string> _wireValues;
    private readonly FrozenDictionary<string, T> _members;

    public EnumLiteralConverter()
    {
        Dictionary<T, string> wireValues = [];
        Dictionary<string, T> members = new(StringComparer.Ordinal);

        foreach (FieldInfo field in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            T value = (T)field.GetValue(null)!;
            string wireValue = field.GetCustomAttribute<EnumMemberAttribute>()?.Value ?? field.Name;

            // For duplicate values or wire values the first declared member wins
            wireValues.TryAdd(value, wireValue);
            members.TryAdd(wireValue, value);
        }

        _wireValues = wireValues.ToFrozenDictionary();
        _members = members.ToFrozenDictionary(StringComparer.Ordinal);
    }

    /// <inheritdoc />
    protected override T ReadCore(string value, string? format)
    {
        if (_members.TryGetValue(value, out T result))
        {
            return result;
        }

        // Fall back to parsing the C# member name, which was the only accepted form before wire values
        // were supported, or a numeric value.
        return Enum.Parse<T>(value);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Accepts only the wire values. The fallbacks in <see cref="ReadCore"/> would accept any integer.
    /// </remarks>
    public override bool TryRead(string value, in LiteralSchemaFormat format, out T result) =>
        _members.TryGetValue(value, out result);

    /// <inheritdoc />
    public override string Write(T value, string? format) =>
        // Fall back to the default formatting for values which are not known members, such as undefined numeric values
        _wireValues.TryGetValue(value, out string? wireValue) ? wireValue : value.ToString();

#if NET6_0_OR_GREATER

    /// <inheritdoc />
    public override bool TryWrite(T value, ReadOnlySpan<char> format, Span<char> destination, out int charsWritten)
    {
        if (!_wireValues.TryGetValue(value, out string? wireValue))
        {
            // Not a known member, such as an undefined numeric value, so use the default formatting
#if NET8_0_OR_GREATER
            return Enum.TryFormat(value, destination, out charsWritten);
#else
            wireValue = value.ToString();
#endif
        }

        if (wireValue.TryCopyTo(destination))
        {
            charsWritten = wireValue.Length;
            return true;
        }

        charsWritten = 0;
        return false;
    }

#endif
}
