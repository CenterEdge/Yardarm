# Generating Yardarm SDKs

## MSBuild SDK

Create the below as a `.csproj` file and include a `.yaml` or `.json` OpenAPI specification
file in the same directory.

```xml
<Project Sdk="Yardarm.Sdk/0.3.0-beta0001">

  <PropertyGroup>
    <TargetFrameworks>netstandard2.0;net6.0</TargetFrameworks>
  </PropertyGroup>

</Project>
```

See [Yardarm SDK](./yardarm-sdk.md) for more information and options.

## Command Line

There are a variety of tools available for generating SDKs from the command line.

### .NET Core Global Tool

```sh
dotnet tool install --global Yardarm.CommandLine --version 0.3.0-beta0001

yardarm help generate
```

### Docker

```sh
docker run -it ghcr.io/centeredge/yardarm:0.3.0-beta0001

yardarm help generate
```

### Example Commands

```sh
# Generate a DLL and related files, with Newtonsoft.Json and DI support
yardarm generate -i my-spec.yaml -n MySpec -v 1.0.0 -o output/directory/ -x Yardarm.NewtonsoftJson Yardarm.MicrosoftExtensionsHttp

# Generate a NuGet package and symbols package, with Newtonsoft.Json and DI support
yardarm generate -i my-spec.json -n MySpec -v 1.0.0 --nupkg output/directory/ -x Yardarm.NewtonsoftJson Yardarm.MicrosoftExtensionsHttp

# Generate a DLL and related files, with System.Text.Json and DI support targeting net6.0
yardarm generate -i my-spec.yaml -n MySpec -v 1.0.0 -f net6.0 -o output/directory/ -x Yardarm.SystemTextJson Yardarm.MicrosoftExtensionsHttp

# Generate a NuGet package and symbols package, with System.Text.Json and DI support targeting net6.0 and netstandard2.0
yardarm generate -i my-spec.json -n MySpec -v 1.0.0 -f net6.0 netstandard2.0 --nupkg output/directory/ -x Yardarm.SystemTextJson Yardarm.MicrosoftExtensionsHttp

# Note the trailing slash on the output directory. If there is no trailing slash, it is assumed to be a DLL or nupkg file name.
# Related files will be output beside that file.
```

## Built-in Extensions

- `Yardarm.NewtonsoftJson` - Newtonsoft.Json based JSON serialization and deserialization
- `Yardarm.SystemTextJson` - System.Text.Json based JSON serialization and deserialization
- `Yardarm.MicrosoftExtensionsHttp` - Adds methods for registering Yardarm APIs as HTTP client factories with Microsoft.Extensions.Http dependency injection
- `Yardarm.NodaTime` - Substitutes NodaTime types, where applicable, for various date and time types

## Properties

Properties to configure behaviors may be passed using the `-p` command line switch in `key=value` format.

- `LegacyDateTimeHandling=true` - Uses `System.DateTime` and `System.TimeSpan` rather than `System.DateOnly` and `System.TimeOnly`.
  This is the default when targeting .NET Standard 2.0, but may be desired when targeting more modern runtimes.
- `DefaultHttpVersion` - Set to `1.1`, `2.0`, or `3.0` to change the default HTTP version used by generated clients. Defaults to the
  runtime default (currently `1.1`).
- `DefaultHttpVersionPolicy` - Set to `RequestVersionOrLower`, `RequestVersionOrHigher`, or `RequestVersionExact` to change the default
  HTTP version policy used by generated clients. Defaults to the runtime default (currently `RequestVersionOrLower`) and is ignored on
  downlevel runtimes that do not support this feature.
- `ExternallyDiscriminatedUnions=true` - When set to `true`, externally discriminated unions using C# 15 union types will be generated when the schema matches the correct pattern. Polyfills are used for downlevel runtimes that do not include union types.
- `TypeUnions=true` - When set to `true`, schemas that allow more than one simple type are generated as C# 15 union types. See
  [Type Unions](#type-unions).

### Type Unions

When `TypeUnions=true` is set, a union is generated for these schemas:

- A `oneOf` with two or more alternatives, such as `oneOf: [{ type: string, format: uuid }, { type: integer }]`
- An array of types, such as `type: [string, number]`. Any `format` applies to the types which define it.

For example, a `petId` path parameter that is either a UUID or an integer accepts either type:

```csharp
// Generated as: public union PetIdModel(System.Guid, long)
var request = new GetPetRequest { PetId = 5 };
var otherRequest = new GetPetRequest { PetId = Guid.NewGuid() };
```

The conversions above require C# 15 or later in the project which uses the SDK. For earlier language versions, call the
constructor instead, such as `PetId = new(5)`.

Unions are supported in paths, query strings, headers, `text/plain` bodies, and JSON when using `Yardarm.SystemTextJson`.
`Yardarm.NewtonsoftJson` does not support them in JSON.

- Every alternative must be a `string`, `integer`, `number`, `boolean`, or `null`, and must generate a different C# type. A `null`
  alternative makes the union nullable. An alternative may be a `$ref` to a component schema, including an enum.
- Inline enums, binary strings, objects, arrays, and `anyOf` are not supported. These schemas are generated as if `TypeUnions` is not set.
- Values are read as the most specific type that accepts them. For example, `5` is read as an integer and not as a string or
  a floating point number. As a result, a string that looks like one of the other types is read back as that type from
  text that doesn't distinguish them, such as a header.
- In OpenAPI 3.0, `nullable: true` is ignored unless the same schema also has a `type`. For a `oneOf`, set it on one of the
  alternatives.
- An `allOf` which contains only a `$ref` to a union is generated as that union.
- Polyfills are used for downlevel runtimes that do not include union types.

### System.Text.Json Properties

- `JsonStrict=true` - Enables strict JSON serialization and deserialization, which will throw an exception in the following scenarios:
  - A required property is missing from an object
  - Non-nullable properties have an explicit `null` value
  - Property names are not in the correct case
  - Duplicate property names are present in an object
  - Numbers are provided as a string rather than a numeric value
  - Individual settings below will override the strict behavior, but the default is to be strict when this property is set to `true`.
- `JsonAllowDuplicateProperties=false` - Allows duplicate property names in JSON objects. Defaults to `true` unless `JsonStrict=true` is set.
- `JsonEnforceRequiredProperties=true` - Enforces that all required properties are present in JSON objects. Defaults to `false` unless `JsonStrict=true` is set.
- `JsonNumberHandling=Strict` - Comma-delimited list of JsonNumberHandling enumeration values. Defaults to `AllowReadingFromString` unless `JsonStrict=true` is set.
- `JsonPropertyNameCaseInsensitive=false` - Determines whether property names are matched case-insensitively. Defaults to `true` unless `JsonStrict=true` is set.
- `JsonRespectNullableAnnotations=true` - Determines whether nullable annotations are respected. Defaults to `false` unless `JsonStrict=true` is set.
- `JsonRespectRequiredConstructorParameters=true` - Determines whether required constructor parameters are respected. Defaults to `false` unless `JsonStrict=true` is set.
- `JsonUnmappedMemberHandling=Disallow` - Determines how unmapped members are handled during deserialization. Defaults to `Skip`.
- `UnknownDiscriminatorHandling=ReturnNull` - Will cause discriminated objects where the discriminator value
  is unknown to return null rather than throwing an exception during deserialization.

## Source Code

Source code for the generated SDKs is created dynamically, in-memory and is never persisted
to disk. This is an intentional decision for performance. However, the source code itself
may be useful. Perhaps a decompiler would like to offer a better-formatted look at your
generated SDK. Or perhaps the SDK consumer would like to step through the SDK code in their
debugger.

This is supported using the `--embed` command line switch. When this switch is set, the generated
code will be formatted with standard whitespace and embedded in the PDB file with any symbols
output. If generating a NuGet package, they will be included in the `snupkg` file. This makes
the source code available to modern debuggers and decompilers.

> :info: To debug into a generated SDK in Visual Studio, be sure to uncheck Just My Code in the
> debugging options of Visual Studio.

## Reference assemblies

To improve build speed of SDK consumers, a reference assembly is created when:

1. `--ref file.dll` is passed to specify a specific location for a reference assembly.
2. `-o path/` is used to output to a directory. A `ref` subdirectory will be created for the reference assembly.
3. `--nupkg` is  used to create a NuGet package. A reference assembly will be embedded in the package for each target framework.

See [Reference Assemblies](https://docs.microsoft.com/en-us/dotnet/standard/assembly/reference-assemblies) for more
information.

## Including Additional C# files

To include additional C# files in the generated SDK project, use the `--include` command line
option. Multiple files may be listed with this option. The files will be included in the generated project
and compiled alongside the generated code. They are also embedded in the PDB if `--embed` is used.

```sh
yardarm generate -i my-spec.yaml -n MySpec -v 1.0.0 -o output/directory/ --include file1.cs file2.cs
```

## Binary strings

Schemas that describe binary content are generated as `byte[]` or `System.IO.Stream`. Both the OpenAPI 3.0
`format` values and the OpenAPI 3.1+ JSON Schema `contentEncoding` and `contentMediaType` keywords are supported.
The first matching rule applies:

| Schema | Generated type |
| ------ | -------------- |
| `type: string`, `contentEncoding: base64` | `byte[]` |
| `type: string`, `contentEncoding: base64url` | `byte[]` |
| `type: string`, `format: byte` | `byte[]` |
| `type: string`, `format: binary` | `Stream` |
| No `type`, `contentMediaType`, no `contentEncoding` | `Stream` |

- `contentEncoding: base64` or `base64url` takes precedence over `format`. For example, `format: binary` with
  `contentEncoding: base64` is generated as `byte[]`.
- Other `contentEncoding` values are ignored, and the `format` mapping applies.
- A `type: string` schema with `contentMediaType` and no `contentEncoding` is text, so it is generated from its
  `format` as usual, usually as `string`. OpenAPI 3.1 describes raw binary by leaving out `type`.

`byte[]` values are sent as standard base64 strings in JSON and `text/plain` bodies and in path, query and header
parameters. In a path, the base64 is percent-encoded so that `/`, `+` and `=` stay within one segment.

`byte[]` values from `contentEncoding: base64url` use the URL-safe alphabet (`-` and `_`) with no padding in JSON
properties, in `text/plain` request and response bodies, in path, query and header parameters, in response headers
and in multipart parts. Input is accepted with or without padding.

base64url support uses `System.Buffers.Text.Base64Url`, which is built into .NET 9 and later. For older target
frameworks, such as `netstandard2.0` and `net8.0`, the generated package references `Microsoft.Bcl.Memory`.

In `multipart/form-data` and `application/x-www-form-urlencoded` bodies, the default content type of a part follows
the OpenAPI Encoding Object, which ignores `contentMediaType`:

- A part generated as `Stream` defaults to `application/octet-stream`, and its bytes are sent unencoded.
- A part generated as `byte[]` from `contentEncoding: base64` defaults to `application/octet-stream`. Its body is
  sent as base64 text with a `Content-Transfer-Encoding: base64` header, which OpenAPI treats as equivalent to
  `contentEncoding`.
- A part generated as `byte[]` from `contentEncoding: base64url` defaults to `text/plain` and is sent as base64url
  text with no `Content-Transfer-Encoding` header, because MIME has no base64url transfer encoding.
- An enum with `contentEncoding` is sent as text.
- A legacy `format: byte` part defaults to `text/plain` and is sent as base64 text.

An `encoding` entry on the request body overrides the default content type.

`contentEncoding` and `contentMediaType` are only read from OpenAPI 3.1 and later documents.

## Plain text bodies

A `text/plain` request or response body is typed when its schema is a primitive: a string, number, integer or
boolean, an enum, base64 text, or raw binary. Requests use an `{Operation}PlainTextRequest` class with a typed `Body`
property, and responses have a typed `GetBodyAsync` method. Values are written and read as literals, the same as
parameters: enums use their wire values, and the schema `format` is applied, so a `format: date` value is sent as
`yyyy-MM-dd` even when it is generated as `DateTime`.

The media type alone never implies base64. A body is only base64 when its schema declares it with
`contentEncoding: base64` or `format: byte`, which generates `byte[]` sent as base64 text, or with
`contentEncoding: base64url`, which generates `byte[]` sent as base64url text. Raw binary, such as
`format: binary` or a schema with `contentMediaType` and no `type`, generates `Stream` and is sent and read as the
unencoded bytes. A `type: string` with neither is plain text.

`text/plain` has a lower priority than JSON and multipart, so a typed response body prefers those media types when
they are also offered, and requests ask for `text/plain` with `q=0.5` in `Accept`. A `text/plain` body with no
schema, or with an object, array or composed (`allOf`, `anyOf` or `oneOf`) schema, is not typed, so it uses an
`{Operation}HttpContentRequest` class or has no typed response body.

## A note on System.Text.Json support

When using System.Text.Json, it is recommended that you target net6.0 at a minimum. Multi-targeting and including
netstandard2.0 in your NuGet package is fine, but standalone targeting of netstandard2.0 or netcoreapp3.1 have problems.

This is because there are some binary breaking changes between the netstandard2.0 and net6.0 of System.Text.Json.dll
published by Microsoft. The net6.0 version includes public init-only properties, while in netstandard2.0 they have
traditional setters. This means that a Yardarm SDK built against netstandard2.0 may fail if it is ever consumed by a
net6.0 application. Ensuring that you include a net6.0 target avoids this problem.
