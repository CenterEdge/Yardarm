#!/bin/bash

set -e

mkdir -p ./bin
curl -sSL https://api.adv.centeredge.io/v1/swagger/api/swagger.json -o ./bin/mashtub.json

httpext=src/artifacts/bin/Yardarm.MicrosoftExtensionsHttp/release_net10.0/Yardarm.MicrosoftExtensionsHttp.dll

for extension in "Yardarm.SystemTextJson" "Yardarm.NewtonsoftJson"; do
    jsonext=src/artifacts/bin/$extension/release_net10.0/$extension.dll

    dotnet run --no-build --no-launch-profile -c Release --project src/main/Core/Yardarm.CommandLine -- \
    restore -n TestSTJ -x $jsonext $httpext -p ExternallyDiscriminatedUnions=true TypeUnions=true -f netstandard2.0 net8.0 net10.0 net11.0 --intermediate-dir ./obj/

    dotnet run --no-build --no-launch-profile -c Release --project src/main/Core/Yardarm.CommandLine -- \
    generate --no-restore -n TestSTJ -x $jsonext $httpext -f netstandard2.0 net8.0 net10.0 net11.0 --embed --intermediate-dir ./obj/ --nupkg ./bin/ -v 1.0.0 -i ./bin/mashtub.json

    dotnet run --no-build --no-launch-profile -c Release --project src/main/Core/Yardarm.CommandLine -- \
    generate --no-restore -n TestSTJ -x $jsonext $httpext -p ExternallyDiscriminatedUnions=true TypeUnions=true -f netstandard2.0 net8.0 net10.0 net11.0 --embed --intermediate-dir ./obj/ --nupkg ./bin/ -v 1.0.0 -i ./src/main/Core/Yardarm.CommandLine/swagger.json

    dotnet run --no-build --no-launch-profile -c Release --project src/main/Core/Yardarm.CommandLine -- \
    generate --no-restore -n TestSTJ -x $jsonext $httpext -p ExternallyDiscriminatedUnions=true TypeUnions=true -f netstandard2.0 net8.0 net10.0 net11.0 --embed --intermediate-dir ./obj/ --nupkg ./bin/ -v 1.0.0 -i ./src/main/Core/Yardarm.CommandLine/swagger.3.1.json
done
