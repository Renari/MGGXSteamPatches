# MGGXSteamPatches

A BepInEx 6 IL2CPP plugin for the Windows x64 Steam build of Muv-Luv Girls Garden.
It uses HarmonyX hooks on the generated Il2CppInterop wrappers. GameAssembly.dll stays unchanged on disk.

## Install

1. Install [BepInEx Unity IL2CPP win-x64](https://builds.bepinex.dev/projects/bepinex_be) in the game directory. The plugin builds against 6.0.0-be.794. On Proton, set the game’s Steam launch options to `WINEDLLOVERRIDES="winhttp=n,b" %command%` if you have no existing winhttp override.
2. Close the game. Download [MGGXSteamPatches.dll](https://github.com/Renari/MGGXSteamPatches/releases/latest/download/MGGXSteamPatches.dll) and place it in `BepInEx/plugins`. Keep only one copy, including older versions named MGG.dll.
3. Launch once to generate the config. Check `BepInEx/LogOutput.log` for hook installation messages.

If upgrading from the legacy MGG proxy, move **only that proxy's** dbghelp.dll out of the game directory. Leave unrelated game or system DLLs alone. Restore any previously modified GameAssembly.dll from a clean copy. Independent patches can otherwise remain active when the plugin features are disabled.

## Configuration

Edit `BepInEx/config/local.mgg.camera.cfg` while the game is closed. Set any switch to `false` to skip its hooks on the next launch.

```ini
[Features]
Cockpit = true
Mosaic = true
SteamworksRefresh = true
```

- **Cockpit** selects the alternate platform variant during battle model updates, illustration viewer refreshes and asset environment creation.
- **Mosaic** sets a nonmatching pass keyword so renderers take the regular draw path.
- **SteamworksRefresh** skips duplicate SteamClient.Init calls while SteamClient.IsValid is true. Initial setup and reinitialization after shutdown still run.

## Build and release

Run `./build.sh` on Linux with the .NET 10 SDK, curl, sha256sum and unzip. It verifies the pinned BepInEx package and writes `dist/MGGXSteamPatches.dll`. No game files are required to compile.

GitHub Actions builds pull requests and pushes to main. After updating the plugin version, push a matching tag such as `v2.1.0` to build and publish the DLL on GitHub Releases.

To recover a missed tag event, run **Build and release** on main with the existing version tag in `release_tag`. The build checks out that tag.
