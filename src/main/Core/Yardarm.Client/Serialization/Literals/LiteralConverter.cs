using System;
using System.Diagnostics.CodeAnalysis;

namespace RootNamespace.Serialization.Literals;

/// <summary>
/// Non-generic base class for literal converters.
/// </summary>
public abstract class LiteralConverter
{
    /// <summary>
    /// Gets the type being converted by the current converter instance.
    /// </summary>
    public abstract Type? Type { get; }

    // These allow a converter to be used when the type is only known at runtime. This is compatible with AOT, unlike
    // creating a generic type or method at runtime. They are implemented by LiteralConverter<T>.

    /// <summary>
    /// Try to read a value from a string which may represent a different type, without throwing an exception.
    /// </summary>
    internal virtual bool TryReadObject(string value, in LiteralSchemaFormat format, [NotNullWhen(true)] out object? result) =>
        throw new NotSupportedException();

    /// <summary>
    /// Write a value to a string.
    /// </summary>
    internal virtual string WriteObject(object value, in LiteralSchemaFormat format) =>
        throw new NotSupportedException();

#if NET6_0_OR_GREATER

    /// <summary>
    /// Try to write a value to a character buffer.
    /// </summary>
    internal virtual bool TryWriteObject(object value, in LiteralSchemaFormat format, Span<char> destination,
        out int charsWritten) =>
        throw new NotSupportedException();

#endif
}
