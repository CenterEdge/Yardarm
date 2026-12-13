# Yardarm.MicrosoftExtensionsHttp

A [Yardarm](https://github.com/CenterEdge/Yardarm) extension that adds `IServiceCollection` registration
methods to generated SDKs. The generated APIs are registered as typed clients with
`IHttpClientFactory` from Microsoft.Extensions.Http.

This package is used at generation time only. The generated SDK references Microsoft.Extensions.Http itself.

## Usage

### Yardarm.Sdk

Microsoft.Extensions.Http is the default `DependencyInjectionMode`, so no configuration is needed.
Set it to `None` to leave the extension out.

### Yardarm.CommandLine

```sh
yardarm generate -i my-spec.yaml -n MySpec -f net8.0 --nupkg output/ \
  -x Yardarm.SystemTextJson Yardarm.MicrosoftExtensionsHttp
```

### Yardarm library

```cs
settings.AddExtension<Yardarm.MicrosoftExtensionsHttp.MicrosoftDiExtension>();
```

## Using the generated SDK

The registration method is named `Add{AssemblyName}Apis`, with any dots removed from the assembly
name. For an SDK named `MySpec`:

```cs
services.AddMySpecApis()
    .ConfigureBaseAddress(new Uri("https://api.example.com/"))
    .AddAllApis();
```

The returned `IApiBuilder` also configures authenticators, the `HttpClient`, the primary
`HttpMessageHandler`, additional `DelegatingHandler` instances and header redaction in logs, for all
APIs or for individual APIs. Inject the generated API interfaces, such as `IPetsApi`, where they are needed.

## Documentation

- [Consuming SDKs with dependency injection](https://github.com/CenterEdge/Yardarm/blob/main/docs/consuming/dependency-injection.md)
- [Generating SDKs](https://github.com/CenterEdge/Yardarm/blob/main/docs/generating/README.md)

## License

Licensed under the [Apache 2.0 License](https://github.com/CenterEdge/Yardarm/blob/main/LICENSE.md).
