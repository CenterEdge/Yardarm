namespace Yardarm.Spec;

/// <summary>
/// Describes how a schema represents binary content.
/// </summary>
internal enum BinaryContentKind
{
    /// <summary>
    /// The schema does not describe a supported binary representation.
    /// </summary>
    None,

    /// <summary>
    /// Standard base64 encoded content, from <c>contentEncoding: base64</c> or the legacy <c>format: byte</c>.
    /// </summary>
    Base64,

    /// <summary>
    /// URL-safe base64 encoded content, from <c>contentEncoding: base64url</c>.
    /// </summary>
    /// <remarks>
    /// Currently generated as <see cref="string"/> because the default JSON <c>byte[]</c> converters use
    /// standard base64. See https://github.com/CenterEdge/Yardarm/issues/401.
    /// </remarks>
    Base64Url,

    /// <summary>
    /// Unencoded binary content, from a schema with no <c>type</c> and a <c>contentMediaType</c>, or the legacy
    /// <c>format: binary</c>.
    /// </summary>
    Binary,
}
