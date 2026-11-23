# Przewodnik gracza

*[English version](player-guide.md)*

Jak zainstalować i uruchomić launcher jako gracz. (Dla administratorów budujących
i publikujących: [Budowanie](building.pl.md) i [Wydawanie aktualizacji](releasing-updates.pl.md).)

## Instalacja

1. Pobierz launcher ze strony serwera:
   - **Windows:** `MumainLauncher.exe`
   - **Linux:** `MumainLauncher`
2. Umieść go **w folderze klienta** (tam, gdzie pliki gry). Launcher aktualizuje
   pliki obok siebie, więc jego lokalizacja to klient.
3. Uruchom. Sprawdzi aktualizacje, pobierze tylko to, co się zmieniło, a potem
   odblokuje **GRAJ**.

Launcher pobierasz tylko raz — później aktualizuje się sam.

## Ustawienia

Kliknij **ikonę koła zębatego** w lewym górnym rogu, aby zmienić
**rozdzielczość**, **tryb okienkowy** oraz **głośność dźwięku / muzyki**. Naciśnij
**Zapisz** — zmiany zadziałają przy następnym uruchomieniu klienta.

Twój `config.ini`, logi, makra i zrzuty ekranu leżą w folderze użytkownika:
`%APPDATA%\MuMain` na Windows, `~/.local/share/MuMain` na Linuksie oraz
`drive_c/users/<użytkownik>/AppData/Roaming/MuMain` w prefiksie Wine. Launcher
edytuje tam tylko te ustawienia — nie rusza połączenia z serwerem ani zapamiętanego
logowania. Przed pierwszym startem gry tworzy plik z `config.ini.template` klienta.

**Ikona „i”** obok koła zębatego pokazuje wersję launchera, a pod **Licencje** —
licencje launchera i wszystkich składników, które zawiera.

## Windows

Kliknij dwukrotnie `MumainLauncher.exe`. Po zakończeniu aktualizacji kliknij
**GRAJ**; klient uruchomi się bezpośrednio.

Jeśli Windows SmartScreen ostrzega o nieznanej aplikacji, wybierz *Więcej
informacji → Uruchom mimo to* (launcher nie jest podpisany cyfrowo).

## Linux

Uruchom launcher **natywnie** — nie przez Wine:

```sh
chmod +x MumainLauncher   # raz, w razie potrzeby
./MumainLauncher
```

Przy pierwszym starcie zapyta, którego klienta chcesz:

- **Native Linux (zalecane)** — uruchamia grę bezpośrednio, bez Wine. Zainstaluj
  najpierw jego biblioteki: `sudo apt install libturbojpeg0 libglu1-mesa libglvnd0`.
- **Klient Windows przez Wine** — zainstaluj najpierw Wine (np. `sudo apt install wine`).

Możesz to zmienić później przyciskiem **Wersja klienta…** na dole po lewej stronie
launchera. Kliknij **GRAJ** po zakończeniu aktualizacji.

### Ikona i wpis w menu (opcjonalnie)

Jeśli serwer dołącza obok launchera `icon.png` i `install-linux.sh`, uruchom skrypt
raz, aby dostać ikonę launchera i wpis w menu aplikacji:

```sh
./install-linux.sh              # dodaje ikonę + wpis w menu
./install-linux.sh --uninstall  # usuwa je z powrotem
```

To głównie dla **GNOME**, które pokazuje generyczną ikonę, dopóki nie zarejestruje
się wpisu `.desktop` (to decyzja projektowa GNOME, niezależna od launchera). Może
być potrzebne wylogowanie i ponowne zalogowanie, aby ikona się pojawiła. Skrypt
dodaje pliki tylko w `~/.local/share/` i nie rusza klienta; `--uninstall` usuwa
dokładnie te pliki.

### Wybór prefixu Wine (opcjonalnie)

Domyślnie launcher używa `WINEPREFIX` ze środowiska:

```sh
WINEPREFIX=/home/ja/.wine-mu ./MumainLauncher
```

Aby ustawić go na stałe (wygodne przy skrócie na pulpicie), utwórz obok launchera
plik `launcher.local.json`:

```json
{ "winePrefix": "/home/ja/.wine-mu", "wineCommand": "wine" }
```

Oba pola są opcjonalne, a ten plik jest Twój — updater go nie rusza.

## Uwagi

- Launcher **nigdy nie usuwa ani nie nadpisuje Twoich plików** w folderze
  użytkownika — `config.ini`, logów, zrzutów ekranu, ustawień. Tylko dodaje
  i aktualizuje pliki klienta oraz usuwa pliki klienta, które serwer wycofał
  z wydania (*Removing old files…*).
- **Jeden wyjątek:** stary `config.ini` obok gry jest usuwany, gdy wydanie korzysta
  z folderu użytkownika i ma adres serwera w `config.ini.template`. Opcje i login
  ustawiasz wtedy od nowa.
- Jeśli widzisz **„Could not download the patch manifest"**, zobacz
  [Rozwiązywanie problemów](troubleshooting.pl.md) — na Linuksie najczęstszą
  przyczyną jest przypadkowe uruchomienie przez Wine zamiast bezpośrednio.
