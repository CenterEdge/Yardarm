namespace RootNamespace.Serialization;

/// <summary>
/// <see cref="ISerializationData"/> which carries details from the OpenAPI schema of the value being serialized.
/// </summary>
public interface ISchemaSerializationData : ISerializationData
{
    /// <summary>
    /// The schema format, such as <c>date</c>, or <c>null</c> if the schema has no format.
    /// </summary>
    string? Format { get; }
}
