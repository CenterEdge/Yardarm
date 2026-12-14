using RootNamespace.Serialization.Literals;

namespace RootNamespace.Serialization;

/// <summary>
/// Provides <see cref="ISerializationData"/> for the <see cref="PlainTextSerializer"/>.
/// </summary>
public sealed class PlainTextSerializationData : ISchemaSerializationData
{
    /// <summary>
    /// The schema format, such as <c>date</c>, used to write and read the value as a literal, the same as a parameter.
    /// </summary>
    public string? Format { get; init; }

    /// <summary>
    /// The schema content encoding, such as <c>base64</c>, used to write and read <c>byte[]</c> values.
    /// </summary>
    public string? ContentEncoding { get; init; }

    /// <inheritdoc />
    LiteralSchemaFormat ISchemaSerializationData.SchemaFormat => new(Format, ContentEncoding);
}
