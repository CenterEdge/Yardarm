# Yardarm.NewtonsoftJson

A [Yardarm](https://github.com/CenterEdge/Yardarm) extension that generates SDKs which use
Newtonsoft.Json for JSON serialization. Use it when the consuming applications already depend on
Newtonsoft.Json. For new SDKs, [Yardarm.SystemTextJson](https://www.nuget.org/packages/Yardarm.SystemTextJson)
is the default.

This package is used at generation time only. The generated SDK references Newtonsoft.Json itself.

## Usage

### Yardarm.Sdk

```xml
<PropertyGroup>
  <JsonMode>Newtonsoft.Json</JsonMode>
</PropertyGroup>
```

### Yardarm.CommandLine

```sh
yardarm generate -i my-spec.yaml -n MySpec -f netstandard2.0 --nupkg output/ -x Yardarm.NewtonsoftJson
```

### Yardarm library

```cs
settings.AddExtension<Yardarm.NewtonsoftJson.NewtonsoftJsonExtension>();
```

## What it adds

- Serialization of `application/json`, `text/json` and `application/*+json` request and response bodies
- Property name and required-property attributes on generated models
- Converters for enums, extensible enums, discriminated (polymorphic) schemas and unions
- `additionalProperties` support on generated models

## Documentation

- [Generating SDKs](https://github.com/CenterEdge/Yardarm/blob/main/docs/generating/README.md)
- [Consuming generated SDKs](https://github.com/CenterEdge/Yardarm/blob/main/docs/consuming/README.md)

## License

Licensed under the [Apache 2.0 License](https://github.com/CenterEdge/Yardarm/blob/main/LICENSE.md).
