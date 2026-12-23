namespace Yardarm.Internal;

internal class GenerationOptions
{
    public bool LegacyDateTimeHandling { get; set; }
    public string? DefaultHttpVersion { get; set; }
    public string? DefaultHttpVersionPolicy { get; set; }
    public bool ExternallyDiscriminatedUnions { get; set; }
    public bool TypeUnions { get; set; }
}
