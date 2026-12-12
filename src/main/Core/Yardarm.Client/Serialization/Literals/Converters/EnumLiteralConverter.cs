using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.Serialization;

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
    private readonly Dictionary<T, string> _wireValues = [];
    private readonly Dictionary<string, T> _members = new(StringComparer.Ordinal);

    public EnumLiteralConverter()
    {
        foreach (FieldInfo field in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            T value = (T)field.GetValue(null)!;
            string wireValue = field.GetCustomAttribute<EnumMemberAttribute>()?.Value ?? field.Name;

            // For duplicate values or wire values the first declared member wins
            if (!_wireValues.ContainsKey(value))
            {
                _wireValues.Add(value, wireValue);
            }

            if (!_members.ContainsKey(wireValue))
            {
                _members.Add(wireValue, value);
            }
        }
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
        return (T)Enum.Parse(typeof(T), value);
    }

    /// <inheritdoc />
    public override string Write(T value, string? format) =>
        // Fall back to the default formatting for values which are not known members, such as undefined numeric values
        _wireValues.TryGetValue(value, out string? wireValue) ? wireValue : value.ToString();

#if NET6_0_OR_GREATER

    /// <inheritdoc />
    public override bool TryWrite(T value, ReadOnlySpan<char> format, Span<char> destination, out int charsWritten)
    {
        string wireValue = Write(value, null);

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
