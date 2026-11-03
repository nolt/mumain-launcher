# Manifest format

*[Wersja polska](manifest-format.pl.md)*

Reference for the two JSON files the launcher reads from the patch host.

## `version.json` — client manifest

Lists every client file with the hash the launcher should match.

```json
{
  "version": "2026.06.10",
  "generatedAtUtc": "2026-06-03T21:57:05Z",
  "baseUrl": "",
  "files": [
    { "path": "Data/Player/player.bmd", "hash": "cd34…", "size": 2048 },
    { "path": "main.exe", "hash": "ab12…", "size": 8123456 }
  ]
}
```

Rules:

- **`path`** — client-relative path, always with `/` separators. The launcher
  resolves it under its own folder, and the download URL relative to the manifest.
- **`hash`** — lowercase hex SHA-256 of the file contents. This is the only thing
  that decides whether a file is downloaded; size is just a fast pre-check.
- **`baseUrl`** — where files live relative to the manifest. Empty means "next to
  `version.json`" (the default layout); `"files/"` would put them in a subfolder.
- **`version`** / **`generatedAtUtc`** — informational, shown in the UI and logs.
- **`files`** is sorted by path so an unchanged release produces an identical
  manifest.

What the generator deliberately leaves out (so the launcher never overwrites a
player's own files): `config.ini`, `*.log`, `imgui.ini`, and the manifest itself.
`config.ini.template` *is* included — it ships with the client.

The launcher adds and updates the files listed here. A file an earlier manifest
listed and this one no longer does is deleted after a successful update, if the
launcher installed it — see
[Removing files from the client](releasing-updates.md#removing-files-from-the-client).

## `version-linux.json` — native Linux client manifest

Optional second manifest, in the **same format** as `version.json` and produced by
the same generator (`build.sh manifest --input <dir> --output <dir>/version-linux.json`).
It lists the **native Linux client** — the bare `Main` ELF and
`MUnique.Client.Library.so` — in place of `Main.exe` and its Windows DLLs; the
`Data/` entries are otherwise the same.

Those `Data/` entries share the exact paths **and hashes** with `version.json`, so a
player who already has the assets (e.g. from the Wine client) downloads only the two
native binaries when switching. Keep the shared files byte-identical between the two
manifests — if a `Data/` file differs, it re-downloads on every native↔Wine switch.
See [Releasing updates](releasing-updates.md).

## `launcher.json` — launcher manifest

Describes the latest launcher build, one binary per runtime identifier.

```json
{
  "version": "2026.06.10",
  "files": {
    "win-x64":   { "path": "MumainLauncher.exe", "hash": "…", "size": 49655545 },
    "linux-x64": { "path": "MumainLauncher",      "hash": "…", "size": 49332195 }
  }
}
```

Rules:

- **`version`** — must match the version stamped into the published binaries
  (`build.sh publish [VERSION]` keeps them in sync). The launcher updates itself
  whenever its own version differs from this.
- **`files`** keys are runtime identifiers (`win-x64`, `linux-x64`). Each `path`
  is resolved next to `launcher.json` and follows `LAUNCHER_NAME` (default
  `MumainLauncher`); the uploaded files must be named to match. `hash` is verified
  after download.
