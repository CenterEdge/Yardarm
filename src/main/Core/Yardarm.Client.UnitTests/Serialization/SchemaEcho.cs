#nullable enable

using System;
using RootNamespace.Serialization.Literals;
using RootNamespace.Serialization.Literals.Converters;

namespace Yardarm.Client.UnitTests.Serialization
{
    /// <summary>
    /// A value whose literal converter echoes the <see cref="LiteralSchemaFormat"/> it receives, so tests can check
    /// that the schema format and content encoding reach custom converters.
    /// </summary>
    [LiteralConverter(typeof(SchemaEchoConverter))]
    internal readonly record struct SchemaEcho(string Text);

    internal sealed class SchemaEchoConverter : ValueTypeLiteralConverter<SchemaEcho>
    {
        // Converters still implement the string format overloads, which are marked to show which overload ran.
        public override string Write(SchemaEcho value, string? format) => $"string:{format}|{value.Text}";

        protected override SchemaEcho ReadCore(string value, string? format) => new($"string:{format}|{value}");

        public override string Write(SchemaEcho value, in LiteralSchemaFormat format) =>
            $"{format.Format}|{format.ContentEncoding}|{value.Text}";

        protected override SchemaEcho ReadCore(string value, in LiteralSchemaFormat format) =>
            new($"{format.Format}|{format.ContentEncoding}|{value}");
    }

    /// <summary>
    /// The reference type counterpart of <see cref="SchemaEcho"/>, for the <see cref="ReferenceTypeLiteralConverter{T}"/>
    /// schema-aware core methods.
    /// </summary>
    [LiteralConverter(typeof(SchemaEchoReferenceConverter))]
    internal sealed record SchemaEchoReference(string Text);

    internal sealed class SchemaEchoReferenceConverter : ReferenceTypeLiteralConverter<SchemaEchoReference>
    {
        // The string format overloads are marked to show which overload ran.
        protected override SchemaEchoReference ReadCore(string value, string? format) => new($"string:{format}|{value}");

        protected override string WriteCore(SchemaEchoReference value, string? format) => $"string:{format}|{value.Text}";

        protected override SchemaEchoReference ReadCore(string value, in LiteralSchemaFormat format) =>
            new($"{format.Format}|{format.ContentEncoding}|{value}");

        protected override string WriteCore(SchemaEchoReference value, in LiteralSchemaFormat format) =>
            $"{format.Format}|{format.ContentEncoding}|{value.Text}";

#if NET6_0_OR_GREATER

        protected override bool TryWriteCore(SchemaEchoReference value, ReadOnlySpan<char> format,
            Span<char> destination, out int charsWritten) =>
            TryCopy($"string:{format}|{value.Text}", destination, out charsWritten);

        protected override bool TryWriteCore(SchemaEchoReference value, in LiteralSchemaFormat format,
            Span<char> destination, out int charsWritten) =>
            TryCopy(WriteCore(value, in format), destination, out charsWritten);

        private static bool TryCopy(string text, Span<char> destination, out int charsWritten)
        {
            if (text.AsSpan().TryCopyTo(destination))
            {
                charsWritten = text.Length;
                return true;
            }

            charsWritten = 0;
            return false;
        }

#endif
    }
}
