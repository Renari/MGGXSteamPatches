# MGGXSteamPatches

A BepInEx 6 IL2CPP plugin for the Windows x64 Steam build of Muv-Luv Girls Garden.
It uses HarmonyX hooks on the generated Il2CppInterop wrappers. GameAssembly.dll stays unchanged on disk.

## Install

1. Install [BepInEx Unity IL2CPP win-x64](https://builds.bepinex.dev/projects/bepinex_be) in the game directory. The plugin builds against 6.0.0-be.794. On Proton, set the game’s Steam launch options to `WINEDLLOVERRIDES="winhttp=n,b" %command%` if you have no existing winhttp override.
2. Close the game. Download [MGGXSteamPatches.dll](https://github.com/Renari/MGGXSteamPatches/releases/latest/download/MGGXSteamPatches.dll) and place it in `BepInEx/plugins`.
3. Launch once to generate the config. Check `BepInEx/LogOutput.log` for hook installation messages.

## Configuration

Edit `BepInEx/config/local.mgg.steampatches.cfg` while the game is closed. Set any switch to `false` to skip its hooks on the next launch.

On upgrade, the plugin moves `local.mgg.camera.cfg` to the new filename. If both files exist, it keeps the settings in `local.mgg.steampatches.cfg` and removes the old file.

```ini
[Features]
Cockpit = true
UncensoredAssets = true
Mosaic = true
SteamworksRefresh = true
```

- **Cockpit** — Unlocks the cockpit camera in battles and the cockpit view in the character illustration viewer.
- **UncensoredAssets** — Loads the uncensored artwork instead of the Steam variants.
- **Mosaic** — Removes the pixelated mosaic effect from character artwork.
- **SteamworksRefresh** — Fixes a Steam error that can prevent the game from reloading when you refresh.

When enabled, `UncensoredAssets` creates or updates `StreamingAssets/ffs.neko` on launch. Disable it and launch once before uninstalling to restore the previous file or remove the copy the plugin created. An existing enabled file is left alone.

## Build and release

Run `./build.sh` on Linux with the .NET 10 SDK, curl, sha256sum and unzip. It verifies the pinned BepInEx package and writes `dist/MGGXSteamPatches.dll`. No game files are required to compile.

GitHub Actions builds pull requests and pushes to main. Update the plugin version and add a matching heading such as `## v2.3.0` to [CHANGELOG.md](CHANGELOG.md). Commit both changes, then push the matching tag (e.g. `v2.3.0`). GitHub Actions publishes the DLL with the Markdown under that heading up to the next `##` heading. Missing, empty, or duplicate entries block publication.

To recover a missed tag event, run **Build and release** on main with the existing version tag in `release_tag`. The build uses that tag for the DLL and the changelog on main for release notes.
