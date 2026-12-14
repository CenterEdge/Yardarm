using RootNamespace.Serialization.Literals;

namespace RootNamespace.Serialization;

/// <summary>
/// <see cref="ISerializationData"/> which carries details from the OpenAPI schema of the value being serialized.
/// </summary>
public interface ISchemaSerializationData : ISerializationData
{
    /// <summary>
    /// The schema format, such as <c>date</c>, and content encoding, such as <c>base64</c>, used to write and
    /// read the value as a literal.
    /// </summary>
    LiteralSchemaFormat SchemaFormat { get; }
}
