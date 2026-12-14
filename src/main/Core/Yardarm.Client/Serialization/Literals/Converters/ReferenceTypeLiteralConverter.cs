using System;
using System.Diagnostics.CodeAnalysis;

namespace RootNamespace.Serialization.Literals.Converters;

internal abstract class ReferenceTypeLiteralConverter<T> : LiteralConverter<T?> where T : class
{
    [return: NotNullIfNotNull(nameof(value))]
    public override T? Read(string? value, string? format) =>
        value is null ? null : ReadCore(value, format);

    protected abstract T ReadCore(string value, string? format);

    public sealed override string Write(T? value, string? format) =>
        value is null ? "" : WriteCore(value, format);

    protected abstract string WriteCore(T value, string? format);

    [return: NotNullIfNotNull(nameof(value))]
    public override T? Read(string? value, in LiteralSchemaFormat format) =>
        value is null ? null : ReadCore(value, in format);

    /// <summary>
    /// Reads a non-null value using the schema format and content encoding. The default implementation calls
    /// <see cref="ReadCore(string, string?)"/> with <see cref="LiteralSchemaFormat.Format"/>.
    /// </summary>
    protected virtual T ReadCore(string value, in LiteralSchemaFormat format) =>
        ReadCore(value, format.Format);

    public sealed override string Write(T? value, in LiteralSchemaFormat format) =>
        value is null ? "" : WriteCore(value, in format);

    /// <summary>
    /// Writes a non-null value using the schema format and content encoding. The default implementation calls
    /// <see cref="WriteCore(T, string?)"/> with <see cref="LiteralSchemaFormat.Format"/>.
    /// </summary>
    protected virtual string WriteCore(T value, in LiteralSchemaFormat format) =>
        WriteCore(value, format.Format);

#if NET6_0_OR_GREATER

    public override bool TryWrite(T? value, ReadOnlySpan<char> format, Span<char> destination, out int charsWritten)
    {
        if (value is null)
        {
            charsWritten = 0;
            return true;
        }

        return TryWriteCore(value, format, destination, out charsWritten);
    }

    protected abstract bool TryWriteCore(T value, ReadOnlySpan<char> format, Span<char> destination, out int charsWritten);

    public override bool TryWrite(T? value, in LiteralSchemaFormat format, Span<char> destination, out int charsWritten)
    {
        if (value is null)
        {
            charsWritten = 0;
            return true;
        }

        return TryWriteCore(value, in format, destination, out charsWritten);
    }

    /// <summary>
    /// Tries to write a non-null value using the schema format and content encoding. The default implementation
    /// calls <see cref="TryWriteCore(T, ReadOnlySpan{char}, Span{char}, out int)"/> with
    /// <see cref="LiteralSchemaFormat.Format"/>, so converters which use the content encoding override this method
    /// as well as <see cref="WriteCore(T, in LiteralSchemaFormat)"/>.
    /// </summary>
    protected virtual bool TryWriteCore(T value, in LiteralSchemaFormat format, Span<char> destination, out int charsWritten) =>
        TryWriteCore(value, format.Format.AsSpan(), destination, out charsWritten);

#endif
}
