using System;
using System.Diagnostics.CodeAnalysis;

namespace RootNamespace.Serialization.Literals;

/// <summary>
/// Converts literals to strings for headers, query parameters, etc.
/// </summary>
/// <typeparam name="T">Type to convert</typeparam>
public abstract class LiteralConverter<T> : LiteralConverter
{
    /// <inheritdoc/>
    public sealed override Type Type { get; } = typeof(T);

    /// <summary>
    /// Read a value from a string.
    /// </summary>
    /// <param name="value">String to read.</param>
    /// <param name="format">Format from the OpenAPI specification.</param>
    /// <returns>Value parsed from the string.</returns>
    [return: NotNullIfNotNull(nameof(value))]
    public abstract T? Read(string? value, string? format);

    /// <summary>
    /// Write a value to a string.
    /// </summary>
    /// <param name="value">Value to write.</param>
    /// <param name="format">Format from the OpenAPI specification.</param>
    /// <returns>Value serialized as a string, or an empty string if null.</returns>
    public abstract string Write(T value, string? format);

    /// <summary>
    /// Read a value from a string, using the schema format and content encoding.
    /// </summary>
    /// <param name="value">String to read.</param>
    /// <param name="format">Format and content encoding from the OpenAPI schema.</param>
    /// <returns>Value parsed from the string.</returns>
    /// <remarks>
    /// Override this method to use <see cref="LiteralSchemaFormat.ContentEncoding"/>. The default implementation
    /// calls <see cref="Read(string?, string?)"/> with <see cref="LiteralSchemaFormat.Format"/>.
    /// </remarks>
    [return: NotNullIfNotNull(nameof(value))]
    public virtual T? Read(string? value, in LiteralSchemaFormat format) =>
        Read(value, format.Format);

    /// <summary>
    /// Try to read a value from a string which may represent a different type, without throwing an exception.
    /// </summary>
    /// <param name="value">String to read.</param>
    /// <param name="format">Format and content encoding from the OpenAPI schema.</param>
    /// <param name="result">Value parsed from the string, if successful.</param>
    /// <returns>True if the string is a valid value, otherwise false.</returns>
    /// <remarks>
    /// Used to choose between the possible types of a union. For this reason the built-in converters only accept the
    /// forms allowed by the OpenAPI specification, while <see cref="Read(string?, in LiteralSchemaFormat)"/> may be more
    /// lenient. The default implementation calls <see cref="Read(string?, in LiteralSchemaFormat)"/> and handles
    /// exceptions for invalid values. It is recommended to override this method for performance reasons.
    /// </remarks>
    public virtual bool TryRead(string value, in LiteralSchemaFormat format, [NotNullWhen(true)] out T? result)
    {
        ArgumentNullException.ThrowIfNull(value);

        try
        {
            result = Read(value, in format);
            return result is not null;
        }
        catch (Exception ex) when (ex is FormatException or OverflowException or ArgumentException)
        {
            result = default;
            return false;
        }
    }

    /// <summary>
    /// Write a value to a string, using the schema format and content encoding.
    /// </summary>
    /// <param name="value">Value to write.</param>
    /// <param name="format">Format and content encoding from the OpenAPI schema.</param>
    /// <returns>Value serialized as a string, or an empty string if null.</returns>
    /// <remarks>
    /// Override this method to use <see cref="LiteralSchemaFormat.ContentEncoding"/>. The default implementation
    /// calls <see cref="Write(T, string?)"/> with <see cref="LiteralSchemaFormat.Format"/>.
    /// </remarks>
    public virtual string Write(T value, in LiteralSchemaFormat format) =>
        Write(value, format.Format);

    /// <inheritdoc />
    internal sealed override bool TryReadObject(string value, in LiteralSchemaFormat format,
        [NotNullWhen(true)] out object? result)
    {
        if (TryRead(value, in format, out T? typedResult))
        {
            result = typedResult;
            return true;
        }

        result = null;
        return false;
    }

    /// <inheritdoc />
    internal sealed override string WriteObject(object value, in LiteralSchemaFormat format) =>
        Write((T)value, in format);

#if NET6_0_OR_GREATER

    /// <inheritdoc />
    internal sealed override bool TryWriteObject(object value, in LiteralSchemaFormat format, Span<char> destination,
        out int charsWritten) =>
        TryWrite((T)value, in format, destination, out charsWritten);

    /// <summary>
    /// Try to write a value to a character buffer.
    /// </summary>
    /// <param name="value">Value to write.</param>
    /// <param name="format">Format from the OpenAPI specification.</param>
    /// <param name="destination">Buffer to write to.</param>
    /// <param name="charsWritten">Number of characters written to the buffer.</param>
    /// <returns>True if the value was successfully written, otherwise false.</returns>
    public virtual bool TryWrite(T value, ReadOnlySpan<char> format, Span<char> destination, out int charsWritten)
    {
        // Fallback implementation for LiteralConverter implementations that don't implement TryWrite.
        // It is recommended to override this method for performance reasons.

        return TryCopyTo(Write(value, format.Length > 0 ? new string(format) : null), destination, out charsWritten);
    }

    /// <summary>
    /// Try to write a value to a character buffer, using the schema format and content encoding.
    /// </summary>
    /// <param name="value">Value to write.</param>
    /// <param name="format">Format and content encoding from the OpenAPI schema.</param>
    /// <param name="destination">Buffer to write to.</param>
    /// <param name="charsWritten">Number of characters written to the buffer.</param>
    /// <returns>True if the value was successfully written, otherwise false.</returns>
    /// <remarks>
    /// Without a content encoding, the default implementation calls
    /// <see cref="TryWrite(T, ReadOnlySpan{char}, Span{char}, out int)"/> with <see cref="LiteralSchemaFormat.Format"/>.
    /// With a content encoding, it calls <see cref="Write(T, in LiteralSchemaFormat)"/> and copies the result, so
    /// converters which only override that method still receive the content encoding.
    /// </remarks>
    public virtual bool TryWrite(T value, in LiteralSchemaFormat format, Span<char> destination, out int charsWritten) =>
        format.ContentEncoding is null
            ? TryWrite(value, format.Format.AsSpan(), destination, out charsWritten)
            : TryCopyTo(Write(value, in format), destination, out charsWritten);

    private protected static bool TryCopyTo(string value, Span<char> destination, out int charsWritten)
    {
        if (!value.TryCopyTo(destination))
        {
            charsWritten = 0;
            return false;
        }

        charsWritten = value.Length;
        return true;
    }

#endif
}
