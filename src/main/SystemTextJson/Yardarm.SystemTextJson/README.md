# Yardarm.SystemTextJson

A [Yardarm](https://github.com/CenterEdge/Yardarm) extension that generates SDKs which use
System.Text.Json for JSON serialization. The generated SDK uses a source-generated
`JsonSerializerContext` rather than reflection, and is marked as trimmable.

This package is used at generation time only. The generated SDK references System.Text.Json itself.

## Usage

### Yardarm.Sdk

System.Text.Json is the default `JsonMode`, so no configuration is needed.

```xml
<PropertyGroup>
  <JsonMode>System.Text.Json</JsonMode>
</PropertyGroup>
```

### Yardarm.CommandLine

```sh
yardarm generate -i my-spec.yaml -n MySpec -f net8.0 --nupkg output/ -x Yardarm.SystemTextJson
```

### Yardarm library

```cs
settings.AddExtension<Yardarm.SystemTextJson.SystemTextJsonExtension>();
```

## Serialization properties

These generation properties change the generated serializer options. Set them as MSBuild properties
with Yardarm.Sdk, or with `-p NAME=VALUE` on the command line. The defaults shown apply when
`JsonStrict` is not set.

| Property | Effect |
| -------- | ------ |
| `JsonStrict=true` | Starts from `JsonSerializerDefaults.Strict` and enforces required properties. The individual settings below still override it |
| `JsonAllowDuplicateProperties` | Allow duplicate property names. Default `true` |
| `JsonEnforceRequiredProperties` | Fail when a required property is missing. Default `false` |
| `JsonNumberHandling` | `JsonNumberHandling` values, comma-delimited. Default `AllowReadingFromString` |
| `JsonPropertyNameCaseInsensitive` | Match property names without regard to case. Default `true` |
| `JsonRespectNullableAnnotations` | Fail on `null` for non-nullable properties. Default `false` |
| `JsonRespectRequiredConstructorParameters` | Fail when a required constructor parameter is missing. Default `false` |
| `JsonUnmappedMemberHandling` | `Skip` or `Disallow` unknown properties. Default `Skip`, including with `JsonStrict=true` |
| `UnknownDiscriminatorHandling=ReturnNull` | Return `null` instead of throwing for an unknown discriminator value. Not affected by `JsonStrict` |

`JsonStrict=true` does not reject unknown properties, so that clients keep working when a server adds
new properties. To reject them, also set `JsonUnmappedMemberHandling=Disallow`.

## Target frameworks

Include a `net8.0` or later target when generating with this extension. An SDK built only for
`netstandard2.0` can fail when consumed by a modern .NET application because of binary differences
between the System.Text.Json builds. Multi-targeting `netstandard2.0` alongside a modern target is fine.

## Documentation

- [Generating SDKs](https://github.com/CenterEdge/Yardarm/blob/main/docs/generating/README.md)
- [Consuming generated SDKs](https://github.com/CenterEdge/Yardarm/blob/main/docs/consuming/README.md)

## License

Licensed under the [Apache 2.0 License](https://github.com/CenterEdge/Yardarm/blob/main/LICENSE.md).
