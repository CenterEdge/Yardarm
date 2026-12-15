using System;

namespace RootNamespace.Serialization;

/// <summary>
/// Identifies <c>contentEncoding: base64url</c>. Values with this encoding use <c>System.Buffers.Text.Base64Url</c>,
/// the URL-safe alphabet from RFC 4648 §5 with no padding, which is built into .NET 9 and later and comes from the
/// <c>Microsoft.Bcl.Memory</c> package on older frameworks.
/// </summary>
internal static class Base64UrlEncoding
{
    /// <summary>
    /// The <c>contentEncoding</c> for base64url values.
    /// </summary>
    public const string ContentEncoding = "base64url";

    public static bool IsBase64Url(string? contentEncoding) =>
        string.Equals(contentEncoding, ContentEncoding, StringComparison.OrdinalIgnoreCase);
}
