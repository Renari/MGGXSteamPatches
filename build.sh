#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
if [[ ! -f .deps/dotnet/System.Private.CoreLib.dll ]]; then
  mkdir -p .deps
  curl -fsSL --retry 3 'https://builds.bepinex.dev/projects/bepinex_be/794/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.794%2B54792c7.zip' -o .deps/be.zip
  echo '0db23e255f957d8c8e1eb5fa4c3a02487b14b9440eb2864abf30e9ec76ca1f60  .deps/be.zip' | sha256sum -c -
  unzip -oq .deps/be.zip -d .deps
fi
sdk=$(dotnet --version)
root=$(dotnet --list-sdks | awk -v v="$sdk" '$1==v {gsub(/[][]/,"",$2); print $2}')
mkdir -p dist
dotnet "$root/$sdk/Roslyn/bincore/csc.dll" -nologo -nostdlib -target:library \
  -optimize+ -deterministic -pathmap:"$PWD"=/_/ -out:dist/MGGXSteamPatches.dll \
  -r:.deps/dotnet/{System.Private.CoreLib,System.Runtime,netstandard}.dll \
  -r:.deps/BepInEx/core/{BepInEx.Core,BepInEx.Unity.IL2CPP,0Harmony,Il2CppInterop.Runtime}.dll Plugin.cs AssetFile.cs
