#nullable enable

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
}
