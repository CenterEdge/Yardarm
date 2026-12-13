# Yardarm.CommandLine

A .NET tool that generates C# SDKs from OpenAPI 3 specifications with
[Yardarm](https://github.com/CenterEdge/Yardarm). It produces either an assembly with its PDB, XML
documentation and reference assembly, or a NuGet package and symbols package ready to publish.

## Installation

```sh
dotnet tool install --global Yardarm.CommandLine
```

The tool command is `yardarm`. Run `yardarm help generate` to list every option.

## Usage

```sh
# Generate a NuGet package and symbols package with System.Text.Json and dependency injection support
yardarm generate -i my-spec.yaml -n MySpec -v 1.0.0 -f netstandard2.0 net8.0 --nupkg output/ \
  -x Yardarm.SystemTextJson Yardarm.MicrosoftExtensionsHttp

# Generate a DLL and related files with Newtonsoft.Json support
yardarm generate -i my-spec.json -n MySpec -v 1.0.0 -f net8.0 -o output/ -x Yardarm.NewtonsoftJson
```

A trailing slash on `-o` or `--nupkg` marks a directory. Without it, the value is the output file name.

## Common options

| Option | Description |
| ------ | ----------- |
| `-i`, `--input` | OpenAPI 3 specification, JSON or YAML |
| `-n`, `--name` | Generated assembly name |
| `-v`, `--version` | Generated assembly and package version, default `1.0.0` |
| `-f`, `--frameworks` | Target framework monikers. More than one requires `--nupkg` |
| `-x`, `--extension` | Extensions to enable, by assembly name or `.dll` path |
| `-p`, `--property` | Generation properties in `NAME=VALUE` format, separated by semicolons |
| `-o`, `--output` | Output directory or `.dll` file |
| `--nupkg` | Output directory or `.nupkg` file |
| `--embed` | Embed generated source in the PDB for debugging |
| `--include` | Additional C# files to compile into the SDK |
| `--keyfile` | Strong name key file |

## Built-in extensions

- `Yardarm.SystemTextJson` - System.Text.Json serialization
- `Yardarm.NewtonsoftJson` - Newtonsoft.Json serialization
- `Yardarm.MicrosoftExtensionsHttp` - `IHttpClientFactory` dependency injection registration
- `Yardarm.NodaTime` - NodaTime types for date and time schemas

## Alternatives

- [Yardarm.Sdk](https://www.nuget.org/packages/Yardarm.Sdk) generates the SDK as part of an MSBuild project.
- A Docker image is published at `ghcr.io/centeredge/yardarm`.

## Documentation

- [Generating SDKs](https://github.com/CenterEdge/Yardarm/blob/main/docs/generating/README.md)
- [Consuming generated SDKs](https://github.com/CenterEdge/Yardarm/blob/main/docs/consuming/README.md)

## License

Licensed under the [Apache 2.0 License](https://github.com/CenterEdge/Yardarm/blob/main/LICENSE.md).
