# Yardarm

Yardarm generates C# SDKs from OpenAPI 3 specifications. It builds the syntax tree with Roslyn and
compiles it in memory, so no C# files are written to disk and MSBuild is not run. The output is an
assembly or a ready-to-publish NuGet package.

This package is the core generator library. Use it to generate SDKs from your own code. To generate
SDKs without writing code, use the [Yardarm.Sdk](https://www.nuget.org/packages/Yardarm.Sdk) MSBuild
SDK or the [Yardarm.CommandLine](https://www.nuget.org/packages/Yardarm.CommandLine) .NET tool.

## Features

- Reads OpenAPI 3 specifications in JSON or YAML
- Generates async methods with cancellation tokens, nullable reference types, polymorphic schemas,
  mockable API interfaces and XML documentation
- Emits a DLL, PDB, XML documentation and reference assembly, or a `.nupkg` and `.snupkg` with
  correct dependencies
- Targets several frameworks in one NuGet package
- Restores the NuGet packages the generated code needs automatically
- Extensible: extensions add services or change the generated syntax

## Usage

```cs
using Microsoft.OpenApi;
using Yardarm;
using Yardarm.MicrosoftExtensionsHttp;
using Yardarm.SystemTextJson;

await using var specStream = File.OpenRead("my-spec.yaml");
OpenApiDocument document = await YardarmOpenApiDocument.LoadAsync(specStream);

await using var nupkg = File.Create("MySpec.1.0.0.nupkg");
await using var snupkg = File.Create("MySpec.1.0.0.snupkg");

var settings = new YardarmGenerationSettings("MySpec")
{
    Version = new Version(1, 0, 0),
    TargetFrameworkMonikers = ["netstandard2.0", "net8.0"],
    NuGetOutput = nupkg,
    NuGetSymbolsOutput = snupkg,
}
    .AddExtension<SystemTextJsonExtension>()
    .AddExtension<MicrosoftDiExtension>();

var generator = new YardarmGenerator(document, settings);
YardarmGenerationResult result = await generator.EmitAsync();

if (!result.Success)
{
    foreach (var diagnostic in result.GetAllDiagnostics())
    {
        Console.WriteLine(diagnostic);
    }
}
```

Generating for more than one target framework requires `NuGetOutput`. For a single framework, set
`DllOutput`, `PdbOutput` and `XmlDocumentationOutput` instead.

Generation behavior is configured through `YardarmGenerationSettings.Properties`, for example
`settings.Properties["ExternallyDiscriminatedUnions"] = "true"`. See the
[generation documentation](https://github.com/CenterEdge/Yardarm/blob/main/docs/generating/README.md#properties)
for the supported properties.

## Extensions

The generated SDK has no JSON serialization unless an extension supplies it. Add one of these:

| Package | Purpose |
| ------- | ------- |
| [Yardarm.SystemTextJson](https://www.nuget.org/packages/Yardarm.SystemTextJson) | System.Text.Json serialization |
| [Yardarm.NewtonsoftJson](https://www.nuget.org/packages/Yardarm.NewtonsoftJson) | Newtonsoft.Json serialization |
| [Yardarm.MicrosoftExtensionsHttp](https://www.nuget.org/packages/Yardarm.MicrosoftExtensionsHttp) | `IHttpClientFactory` dependency injection registration |
| [Yardarm.NodaTime](https://www.nuget.org/packages/Yardarm.NodaTime) | NodaTime types for date and time schemas |

## Documentation

- [Generating SDKs](https://github.com/CenterEdge/Yardarm/blob/main/docs/generating/README.md)
- [Consuming generated SDKs](https://github.com/CenterEdge/Yardarm/blob/main/docs/consuming/README.md)
- [Source code and issues](https://github.com/CenterEdge/Yardarm)

## License

Licensed under the [Apache 2.0 License](https://github.com/CenterEdge/Yardarm/blob/main/LICENSE.md).
