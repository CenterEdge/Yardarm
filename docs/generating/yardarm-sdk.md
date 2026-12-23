# Yardarm SDK

The Yardarm SDK is designed to easily integrate SDK generation into your MSBuild pipeline.
It provides a familiar `.csproj` style for defining SDK projects which are then built and
managed much like any other C# project.

## Features

- Incremental builds
- Target one or more frameworks
- Extension points for dynamically downloading OpenAPI specifications
- Configure Yardarm extensions
- Automatic NuGet package references
  - Includes support for [Central Package Management](https://devblogs.microsoft.com/nuget/introducing-central-package-management/)
- Include the project in Visual Studio solutions
- Reference the project as a `PackageReference` from other .NET projects
- `dotnet restore`, `dotnet build`, and `dotnet pack` support

## Requirements

- .NET SDK 10.0.400 or later to build the project, whatever frameworks it targets. Beginning in Yardarm SDK
  version `0.8.0-beta.9`, older .NET SDKs fail the build with an error.
- A .NET 10 or later runtime. Yardarm SDK runs its bundled command-line generator with the installed .NET
  runtime, and supports Windows, Linux, and macOS on x64 and ARM64.

On `win-x64`, `win-arm64`, `linux-x64`, `linux-arm64`, `osx-x64` and `osx-arm64`, restore also downloads the
`Yardarm.CommandLine.<rid>` package for the build machine, at the same version as the SDK, and runs that
ReadyToRun build of the generator for faster generation. Your package sources must be able to supply it, the same
way they supply `Yardarm.Sdk`. The download only happens when the .NET installation running the build has a runtime
with the major version the generator targets, because the ReadyToRun code is not used on a newer runtime. Other
platforms, machines without that runtime, and builds before that package is restored, use the bundled portable
generator. Set `<YardarmReadyToRun>false</YardarmReadyToRun>` to skip the download and always use the bundled
generator, for example when building offline.

## Example Project

Create the below as a `.csproj` file and include a `.yaml` or `.json` OpenAPI specification
file in the same directory.

```xml
<Project Sdk="Yardarm.Sdk/0.6.1">

  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
  </PropertyGroup>

  <!--
    Any ".json", ".yaml", or ".yml" file in the same directory is assumed to be the OpenAPI Spec.
    However, if the file is located elsewhere it may be referenced manually.
  -->
  <ItemGroup>
    <OpenApiSpec Include="../my-spec.yaml" />
  </ItemGroup>

</Project>
```

## Multi-targeting

```xml
<Project Sdk="Yardarm.Sdk/0.6.1">

  <PropertyGroup>
    <!-- Note that Yardarm doesn't support net4x targets, except via netstandard2.0 -->
    <TargetFrameworks>netstandard2.0;net6.0</TargetFrameworks>
  </PropertyGroup>

</Project>
```

## Yardarm Extensions

```xml
<Project Sdk="Yardarm.Sdk/0.6.1">

  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>

    <JsonMode>Newtonsoft.Json</JsonMode> <!-- Use Newtonsoft.Json instead of the default System.Text.Json. Set to "None" to disable JSON support. -->
    <DependencyInjectionMode>None</DependencyInjectionMode> <!-- Disable the default Microsoft.Extensions.Http DI extension -->
  </PropertyGroup>

  <ItemGroup>
    <!-- Add one or more other extensions -->
    <YardarmExtension Include="Path/To/My/Extension.dll" />
  </ItemGroup>

</Project>
```

## Project Properties

A wide variety of C# project properties are supported as well. These may also be passed as parameters to a command-line build,
i.e. `dotnet build /p:Version=5.6.7`.

```xml
<Project Sdk="Yardarm.Sdk/0.6.1">

  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>

    <AssemblyName>SomeOtherAssemblyName</AssemblyName>
    <RootNamespace>Some.Other.Namespace</RootNamespace>
    <Version>5.6.7</Version>
    <EmbedAllSources>false</EmbedAllSources> <!-- Defaults to true -->
    <IncludeSymbols>false</IncludeSymbols> <!-- Defaults to true -->
    <GenerateDocumentationFile>false</GenerateDocumentationFile> <!-- Defaults to true -->
    <ProduceReferenceAssembly>true</ProduceReferenceAssembly> <!-- Default varies by target framework, follows C# defaults -->
    <SignAssembly>true</SignAssembly> <!-- Strong name the generated assembly -->
    <AssemblyOriginatorKeyFile>Key.snk</AssemblyOriginatorKeyFile> <!-- Strong naming key, used when SignAssembly is true -->

    <!-- All standard settings related to NuGet packaging apply -->
    <PackageId>ClassLibDotNetStandard</PackageId>
    <Authors>your_name</Authors>
    <Company>your_company</Company>
    <PackageTags>tag1;tag2</PackageTags>
    <Description>This is a long description</Description>

    <!--
      ** Properties to control the Yardarm SDK generation behaviors **
    -->

    <!-- May be "System.Text.Json" (default), "Newtonsoft.Json", or "None" -->
    <JsonMode>Newtonsoft.Json</JsonMode>

    <!-- May be "Microsoft.Extensions.Http" (default) or "None" -->
    <DependencyInjectionMode>None</DependencyInjectionMode>

    <!-- Available in 0.7.0, may be "System" (default), "Legacy", or "NodaTime" -->
    <DateTimeMode>NodaTime</DateTimeMode>

    <!-- Available in 0.7.0, may be "ThrowException" (default) or "ReturnNull" -->
    <UnknownDiscriminatorHandling>ReturnNull</UnknownDiscriminatorHandling>

    <!-- Available in 0.8.0, enable detecting and generating C# 15 unions for externally discriminated unions -->
    <ExternallyDiscriminatedUnions>true</ExternallyDiscriminatedUnions>

    <!-- Available in 0.8.0, enable generating C# 15 unions for schemas which allow more than one simple type -->
    <TypeUnions>true</TypeUnions>

    <!-- Available in 0.7.0, HTTP version used by generated clients, may be "1.1", "2.0", or "3.0", defaults to the runtime default -->
    <DefaultHttpVersion>2.0</DefaultHttpVersion>
    <DefaultHttpVersionPolicy>RequestVersionOrLower</DefaultHttpVersionPolicy>

    <!-- Available in 0.8.0, customize various System.Text.Json settings. See README.md for more information. -->
    <JsonStrict>true</JsonStrict>
    <JsonAllowDuplicateProperties>false</JsonAllowDuplicateProperties>
    <JsonEnforceRequiredProperties>true</JsonEnforceRequiredProperties>
    <JsonNumberHandling>Strict</JsonNumberHandling>
    <JsonPropertyNameCaseInsensitive>false</JsonPropertyNameCaseInsensitive>
    <JsonRespectNullableAnnotations>true</JsonRespectNullableAnnotations>
    <JsonRespectRequiredConstructorParameters>true</JsonRespectRequiredConstructorParameters>
    <JsonUnmappedMemberHandling>Disallow</JsonUnmappedMemberHandling>
  </PropertyGroup>

</Project>
```

## Including Additional C# files

Any `.cs` file in the directory tree with the `.csproj` file will be compiled and included in the generated SDK.
They may freely reference internal types in the generated SDK. However, Intellisense support is limited in IDEs.

`Compile` items may also be used to include files from other directories.

This feature is available beginning in Yardarm SDK version `0.7.0`.

```xml
<Project Sdk="Yardarm.Sdk/0.7.0">

  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <Compile Include="../SharedCode/File1.cs" />
    <Compile Include="../SharedCode/File2.cs" />
  </ItemGroup>
</Project>
```

## Downloading specs dynamically

The OpenAPI spec itself may be coming from an outside source, such as a website
or another project in your build tree. The `CollectOpenApiSpecs` target may be
overridden in MSBuild to dynamically collect spec files via any means available
within MSBuild. When the target is complete, the `OpenApiSpec` item should be
added to the project.

```xml
<Project Sdk="Yardarm.Sdk/0.6.1">

  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
  </PropertyGroup>

  <Target Name="CollectOpenApiSpecs">
    <DownloadFile SourceUrl="https://generator.swagger.io/api/swagger.json"
                  DestinationFolder="$(IntermediateOutputPath)"
                  SkipUnchangedFiles="true">
      <Output TaskParameter="DownloadedFile" ItemName="_DownloadedOpenApiSpec" />
    </DownloadFile>

    <ItemGroup>
      <OpenApiSpec Include="@(_DownloadedOpenApiSpec)" />
      <FileWrites Include="@(_DownloadedOpenApiSpec)" />
    </ItemGroup>
  </Target>

</Project>
```
