# Yardarm.Sdk

An MSBuild SDK that generates a C# SDK from an OpenAPI 3 specification with
[Yardarm](https://github.com/CenterEdge/Yardarm). The project builds, packs and references like any
other .NET project, so the generated client fits into an existing solution and build pipeline.

## Features

- `dotnet restore`, `dotnet build` and `dotnet pack` support, with incremental builds
- One or more target frameworks
- Reference from other projects with `ProjectReference`, or publish as a NuGet package
- Automatic NuGet package references, including Central Package Management
- Extra C# files in the project directory are compiled into the SDK
- An overridable target to download the specification during the build

## Requirements

- .NET SDK 10.0.400 or later to build the project, whatever frameworks it targets. Older SDKs fail
  the build with an error.
- A .NET 10 or later runtime, which runs the bundled generator. Windows, Linux and macOS are
  supported on x64 and ARM64.

## Usage

Create a `.csproj` beside a `.json`, `.yaml` or `.yml` OpenAPI specification. Replace `x.y.z` with the
package version.

```xml
<Project Sdk="Yardarm.Sdk/x.y.z">

  <PropertyGroup>
    <TargetFrameworks>netstandard2.0;net8.0</TargetFrameworks>
  </PropertyGroup>

</Project>
```

To use a specification stored elsewhere, add it as an item:

```xml
<ItemGroup>
  <OpenApiSpec Include="../specs/my-spec.yaml" />
</ItemGroup>
```

## Configuration

| Property | Values | Default |
| -------- | ------ | ------- |
| `JsonMode` | `System.Text.Json`, `Newtonsoft.Json`, `None` | `System.Text.Json` |
| `DependencyInjectionMode` | `Microsoft.Extensions.Http`, `None` | `Microsoft.Extensions.Http` |
| `DateTimeMode` | `System`, `Legacy`, `NodaTime` | `System` |
| `UnknownDiscriminatorHandling` | `ThrowException`, `ReturnNull` | `ThrowException` |
| `ExternallyDiscriminatedUnions` | `true`, `false` | `false` |
| `TypeUnions` | `true`, `false` | `false` |
| `DefaultHttpVersion` | `1.1`, `2.0`, `3.0` | Runtime default |
| `JsonStrict` | `true`, `false` | `false` |

Standard project properties such as `AssemblyName`, `RootNamespace`, `Version` and `PackageId` also
apply. To strong-name the generated assembly, use the standard signing properties:

```xml
<PropertyGroup>
  <SignAssembly>true</SignAssembly>
  <AssemblyOriginatorKeyFile>MyKey.snk</AssemblyOriginatorKeyFile>
</PropertyGroup>
```

`DelaySign`, `PublicSign` and `KeyContainerName` are also passed to the generator.

Custom extensions are added with `YardarmExtension` items:

```xml
<ItemGroup>
  <YardarmExtension Include="path/to/MyExtension.dll" />
</ItemGroup>
```

## Documentation

- [Yardarm SDK reference](https://github.com/CenterEdge/Yardarm/blob/main/docs/generating/yardarm-sdk.md)
- [Consuming generated SDKs](https://github.com/CenterEdge/Yardarm/blob/main/docs/consuming/README.md)

## License

Licensed under the [Apache 2.0 License](https://github.com/CenterEdge/Yardarm/blob/main/LICENSE.md).
