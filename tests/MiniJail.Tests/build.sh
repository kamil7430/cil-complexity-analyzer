#!/bin/sh
# Kompiluje programy testowe C# do tests/bin/. Potrzebuje .NET SDK 10, działa też na macOS.
set -eu
cd "$(dirname "$0")"
for source in *.cs; do
    name=${source%.cs}
    dotnet build -c Release "$source" -o "bin/$name" --nologo -v quiet
done
