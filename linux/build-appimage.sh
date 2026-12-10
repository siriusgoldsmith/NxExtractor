#!/usr/bin/env bash
# Builds dist/NxExtractor-x86_64.AppImage. Needs the .NET 8 SDK and appimagetool
# (on PATH, or APPIMAGETOOL=/path/to/appimagetool).
set -euo pipefail
cd "$(dirname "$0")/.."
app=dist/NxExtractor.AppDir
rm -rf "$app" dist/linux
dotnet publish macos/NxExtractor.Mac.csproj -c Release -r linux-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist/linux
mkdir -p "$app/usr/bin"
cp dist/linux/NxExtractor "$app/usr/bin/"
cp docs/icon.png "$app/nxextractor.png"
cp linux/nxextractor.desktop "$app/"
printf '#!/bin/sh\nexec "$(dirname "$(readlink -f "$0")")/usr/bin/NxExtractor" "$@"\n' > "$app/AppRun"
chmod +x "$app/AppRun" "$app/usr/bin/NxExtractor"
ARCH=x86_64 "${APPIMAGETOOL:-appimagetool}" "$app" dist/NxExtractor-x86_64.AppImage
