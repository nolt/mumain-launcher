# Player guide

*[Wersja polska](player-guide.pl.md)*

How to install and run the launcher as a player. (For server admins building and
publishing it, see [Building](building.md) and [Releasing updates](releasing-updates.md).)

## Install

1. Download the launcher from the server's website:
   - **Windows:** `MumainLauncher.exe`
   - **Linux:** `MumainLauncher`
2. Put it **inside your client folder** (the folder with the game files). The
   launcher updates the files next to itself, so its location is the client.
3. Run it. It checks for updates, downloads only what changed, then enables
   **PLAY**.

You only download the launcher once — afterwards it updates itself automatically.

## Settings

Click the **gear icon** in the top-left corner to change the game's
**resolution**, **windowed mode** and **sound / music volume**. Press **Save** and
the changes apply the next time you start the client.

Your `config.ini`, logs, macros and screenshots live in your user folder:
`%APPDATA%\MuMain` on Windows, `~/.local/share/MuMain` on Linux, and
`drive_c/users/<user>/AppData/Roaming/MuMain` inside the Wine prefix. The launcher
only edits those settings there — it never touches your server connection or saved
login. Before the game's first start it creates the file from the client's
`config.ini.template`.

The **i icon** next to the gear shows the launcher version and, under
**Licenses**, the licenses of the launcher and every component it contains.

## Windows

Double-click `MumainLauncher.exe`. When the update finishes, click **PLAY**; the
client starts directly.

If Windows SmartScreen warns about an unrecognised app, choose *More info →
Run anyway* (the launcher isn't code-signed).

## Linux

Run the launcher **natively** — not through Wine:

```sh
chmod +x MumainLauncher   # once, if needed
./MumainLauncher
```

On the first run it asks which client you want:

- **Native Linux (recommended)** — runs the game directly, no Wine. Install its
  runtime libraries first: `sudo apt install libturbojpeg0 libglu1-mesa libglvnd0`.
- **Windows client via Wine** — install Wine first (e.g. `sudo apt install wine`).

You can switch later with the **Client version…** button at the bottom-left of the
launcher. Press **PLAY** when the update completes.

### App icon & menu entry (optional)

If the server ships `icon.png` and `install-linux.sh` next to the launcher, run
the script once to get the launcher's icon and a menu entry:

```sh
./install-linux.sh              # add the icon + menu entry
./install-linux.sh --uninstall  # remove them again
```

This is mainly for **GNOME**, which shows a generic icon until a `.desktop` entry
is registered (a GNOME design choice, unrelated to the launcher). You may need to
log out and back in for the icon to appear. It only adds files under
`~/.local/share/` and never touches the client; `--uninstall` removes exactly
those files.

### Choosing a Wine prefix (optional)

By default the launcher uses your environment's `WINEPREFIX`:

```sh
WINEPREFIX=/home/me/.wine-mu ./MumainLauncher
```

To set it permanently (handy for a desktop shortcut), create `launcher.local.json`
next to the launcher:

```json
{ "winePrefix": "/home/me/.wine-mu", "wineCommand": "wine" }
```

Both fields are optional, and this file is yours — the updater never touches it.

## Notes

- The launcher **never deletes or overwrites your own files** in the user folder —
  `config.ini`, logs, screenshots, settings. It only adds and updates client files,
  and removes client files the server dropped from a release (*Removing old files…*).
- **One exception:** an old `config.ini` next to the game is deleted once a release
  uses the user folder and names its server in `config.ini.template`. You then set
  your options and login again.
- If you see **"Could not download the patch manifest"**, see
  [Troubleshooting](troubleshooting.md) — on Linux the most common cause is
  accidentally running it through Wine instead of directly.
