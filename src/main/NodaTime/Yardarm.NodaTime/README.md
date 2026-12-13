# Yardarm.NodaTime

A [Yardarm](https://github.com/CenterEdge/Yardarm) extension that generates SDKs which use
[NodaTime](https://nodatime.org) types for date and time schemas instead of `DateTimeOffset`,
`DateOnly`, `TimeOnly` and `TimeSpan`.

This package is used at generation time only. Use it together with a JSON extension. The generated
SDK references the matching NodaTime serialization package itself:

| JSON extension | Package referenced by the generated SDK |
| -------------- | --------------------------------------- |
| [Yardarm.SystemTextJson](https://www.nuget.org/packages/Yardarm.SystemTextJson) | NodaTime.Serialization.SystemTextJson |
| [Yardarm.NewtonsoftJson](https://www.nuget.org/packages/Yardarm.NewtonsoftJson) | NodaTime.Serialization.JsonNet |

## Type mapping

| Schema `format` | NodaTime type |
| --------------- | ------------- |
| `date-time` | `OffsetDateTime` |
| `date-time-local` | `LocalDateTime` |
| `date`, `full-date` | `LocalDate` |
| `partial-time` | `LocalTime` |
| `time`, `full-time` | `OffsetTime` |
| `duration` | `Period` |

## Usage

### Yardarm.Sdk

```xml
<PropertyGroup>
  <DateTimeMode>NodaTime</DateTimeMode>
</PropertyGroup>
```

### Yardarm.CommandLine

```sh
yardarm generate -i my-spec.yaml -n MySpec -f net8.0 --nupkg output/ \
  -x Yardarm.SystemTextJson Yardarm.NodaTime
```

### Yardarm library

```cs
settings
    .AddExtension<Yardarm.SystemTextJson.SystemTextJsonExtension>()
    .AddExtension<Yardarm.NodaTime.NodaTimeExtension>();
```

## Documentation

- [Generating SDKs](https://github.com/CenterEdge/Yardarm/blob/main/docs/generating/README.md)
- [Consuming generated SDKs](https://github.com/CenterEdge/Yardarm/blob/main/docs/consuming/README.md)

## License

Licensed under the [Apache 2.0 License](https://github.com/CenterEdge/Yardarm/blob/main/LICENSE.md).
