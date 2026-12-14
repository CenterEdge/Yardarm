namespace RootNamespace.Serialization.Literals;

/// <summary>
/// Details from the OpenAPI schema which control how a literal is written and read.
/// </summary>
/// <param name="Format">The schema <c>format</c>, such as <c>date</c>, or <c>null</c> if the schema has no format.</param>
/// <param name="ContentEncoding">
/// The schema <c>contentEncoding</c>, such as <c>base64</c>, or <c>null</c> if the schema has no content encoding.
/// </param>
public readonly record struct LiteralSchemaFormat(string? Format, string? ContentEncoding = null);
