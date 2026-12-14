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
}
