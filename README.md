# MuMain Launcher

*[Wersja polska](Readme.pl.md)*

Cross-platform launcher and auto-updater for the [MuMain](https://github.com/Mutizens/MuMain)
game client. It keeps a player's client files in sync with a patch server over
HTTP(S), then starts the client.

![MuMain Launcher — default theme](docs/assets/screenshot.jpg)

*The default theme, captured mid-update on Linux (the **Client version…** button
appears only there). Everything you see — colours, background, name, size — is
configurable; see [Branding](docs/branding.md).*

## How updating works

1. The launcher downloads a **manifest** (`version.json`) from the patch server.
   The manifest lists every client file with its SHA-256 hash and size.
2. It compares each file against the local copy and downloads only what is new
   or changed, verifying the hash of every download.
3. It launches the client — directly on Windows, via Wine on Linux.

After a successful update the launcher deletes the client files a newer release
no longer lists — only files it installed itself from an earlier manifest (it keeps
a record in `local-state.json`). The player's `config.ini`, logs and screenshots
live in a separate user folder and were never in a manifest, so they are left
untouched. See
[Removing files from the client](docs/releasing-updates.md#removing-files-from-the-client).

On Linux the player chooses once, in the launcher, between the **native** client
(`Main` + `.so`, from `version-linux.json`) run directly and the **Windows** client
via Wine (from `version.json`). The two share their `Data/` assets, so switching
re-downloads only the differing binaries (and removes the other client's ones). See the [Player guide](docs/player-guide.md).

## Projects

| Project          | Role                                                                |
| ---------------- | ------------------------------------------------------------------- |
| `PatchManifest`  | Console tool: scans a release directory and writes `version.json`.  |
| `Launcher.Core`  | UI-free core: manifest parsing, diffing, downloading, verification. |
| `Launcher.App`   | Avalonia GUI: progress window and client launch.                    |

## Quickstart — from zero to a launcher

You only need **Docker** on the build machine (no local .NET SDK). For a Windows
host, use Docker Desktop and run `build.sh` from Git Bash/WSL.

```sh
# 1. Point the launcher at your patch host (one-time edit)
#    src/Launcher.Core/LauncherConfig.cs → ManifestUrl, LauncherManifestUrl

# 2. (optional) Brand it — colours, background, name/logo, size
#    src/Launcher.App/Branding/Branding.axaml  +  src/Launcher.App/Assets/

# 3. Build the launcher binaries (file name defaults to MumainLauncher;
#    brand it per server with LAUNCHER_NAME, e.g. LAUNCHER_NAME=MyServer ./build.sh publish 2026.06.10)
./build.sh publish 2026.06.10

# 4. Take the binaries out of ./out/launcher/  (named after LAUNCHER_NAME)
#    MumainLauncher.exe → Windows players
#    MumainLauncher     → Linux players
#    launcher.json      → upload to the patch host for self-update

# 5. Generate the client manifest over your built client and upload everything
./build.sh manifest --input /path/to/client
```

Full walkthrough: **[Building & extracting](docs/building.md)**.

## Documentation

- **[Building & extracting](docs/building.md)** — Docker setup, every `build.sh`
  command, where the output lands and which file to ship, plus a local test recipe.
- **[Branding](docs/branding.md)** — change colours, background, fonts, a text
  title or logo, window size and the frame — all from one file.
- **[Releasing updates](docs/releasing-updates.md)** — admin workflow: patch URLs,
  publishing a client update, publishing a new launcher, server directory layout.
- **[Manifest format](docs/manifest-format.md)** — reference for `version.json`,
  `version-linux.json` and `launcher.json`.
- **[Player guide](docs/player-guide.md)** — how an end player installs and runs it.
- **[Troubleshooting](docs/troubleshooting.md)** — native client, Wine, Linux and
  packaging gotchas.

## Roadmap

See [docs/ROADMAP.md](docs/ROADMAP.md) for status and optional future work.

## License

- **Launcher.** MIT — see [LICENSE](LICENSE). Use, modify and redistribute it
  freely; just keep the copyright and licence notice in copies and forks.
- **Dependencies.** .NET runtime, Avalonia, SkiaSharp, HarfBuzzSharp and the rest
  are MIT or BSD-style; the Inter font is SIL Open Font License. Full texts in
  [THIRD-PARTY-LICENSES.md](THIRD-PARTY-LICENSES.md). The launcher carries that file
  and its own `LICENSE` inside the binary (About → Licenses), so nothing has to be
  shipped next to it.

Original author: [Nolt](https://github.com/nolt).
