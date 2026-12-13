#!/usr/bin/env bash
# SukunaMod installer for Steam Deck / SteamOS / Linux (Proton route - the one that works best with Deck controls).
# Safe to run more than once. It never deletes anything.
set -u

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
GAME_NAME="Hollow Knight Silksong"

say()  { printf '\n\033[1;31m==>\033[0m %s\n' "$*"; }
warn() { printf '\033[1;33m!!\033[0m  %s\n' "$*"; }
die()  { printf '\033[1;31mXX\033[0m  %s\n' "$*"; exit 1; }

for tool in curl unzip python3; do
  command -v "$tool" >/dev/null 2>&1 || die "'$tool' is missing. On SteamOS it is normally preinstalled."
done

# ---------- 1. find the game ----------
say "Looking for $GAME_NAME ..."
GAME_DIR="${GAME_DIR:-}"   # you can pre-set this:  GAME_DIR=/path/to/game bash install_on_steam_deck.sh
candidates=(
  "$HOME/.local/share/Steam/steamapps/common/$GAME_NAME"
  "$HOME/.steam/steam/steamapps/common/$GAME_NAME"
  "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam/steamapps/common/$GAME_NAME"
)
if [ -z "$GAME_DIR" ]; then for d in "${candidates[@]}"; do [ -d "$d" ] && GAME_DIR="$d" && break; done; fi
if [ -z "$GAME_DIR" ]; then
  # SD card / other drives
  GAME_DIR="$(find /run/media /mnt /media "$HOME" -maxdepth 6 -type d -name "$GAME_NAME" -path '*steamapps/common*' 2>/dev/null | head -n1)"
fi
[ -n "$GAME_DIR" ] || die "Couldn't find the game folder. Install it in Steam first, or run:  GAME_DIR=/path/to/game bash $0"
[ -d "$GAME_DIR" ] || die "That folder does not exist: $GAME_DIR"
echo "Found: $GAME_DIR"

# ---------- 2. BepInEx (the mod loader) ----------
if [ -f "$GAME_DIR/winhttp.dll" ] && [ -d "$GAME_DIR/BepInEx" ]; then
  say "BepInEx is already installed - skipping download."
else
  say "Downloading BepInEx for Silksong from Thunderstore ..."
  TMP="$(mktemp -d)"
  trap 'rm -rf "$TMP"' EXIT
  URL="$(curl -fsSL "https://thunderstore.io/api/experimental/package/silksong_modding/BepInExPack_Silksong/" \
        | python3 -c 'import sys,json; print(json.load(sys.stdin)["latest"]["download_url"])' 2>/dev/null)"
  if [ -z "$URL" ]; then
    warn "Couldn't reach Thunderstore automatically."
    warn "Download the 'BepInExPack_Silksong' zip by hand from https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/BepInExPack_Silksong/"
    warn "Unzip it, open the folder that contains 'winhttp.dll', and copy EVERYTHING in it into: $GAME_DIR"
    warn "Then run this script again to add SukunaMod."
  else
    curl -fsSL -o "$TMP/bepinex.zip" "$URL" || die "Download failed."
    unzip -q "$TMP/bepinex.zip" -d "$TMP/bep" || die "Unzip failed."
    SRC="$(dirname "$(find "$TMP/bep" -name winhttp.dll | head -n1)")"
    [ -d "$SRC" ] || die "Unexpected BepInEx package layout (no winhttp.dll)."
    cp -r "$SRC"/. "$GAME_DIR"/
    echo "BepInEx installed."
  fi
fi

# ---------- 3. the mod ----------
say "Installing SukunaMod ..."
if [ -f "$HERE/BepInEx/plugins/SukunaMod/SukunaMod.dll" ]; then
  mkdir -p "$GAME_DIR/BepInEx/plugins/SukunaMod"
  cp -f "$HERE/BepInEx/plugins/SukunaMod/SukunaMod.dll" "$GAME_DIR/BepInEx/plugins/SukunaMod/"
  echo "Copied SukunaMod.dll"
else
  die "SukunaMod.dll not found next to this script (expected BepInEx/plugins/SukunaMod/SukunaMod.dll)."
fi

# ---------- 4. what's left to do by hand ----------
say "Almost done. Two things Steam has to be told (the script can't safely edit Steam's settings):"
cat <<MSG

  1) In Steam (Desktop Mode or Gaming Mode):  $GAME_NAME -> Properties -> General -> Launch Options.  Paste exactly:

        WINEDLLOVERRIDES="winhttp=n,b" %command%

  2) Same window -> Compatibility -> tick "Force the use of a specific Steam Play compatibility tool" -> Proton 9 or newer.

Then start the game. You should see "SukunaMod 0.1.0 loaded" in:
  $GAME_DIR/BepInEx/LogOutput.log

Your own audio files go in:  $GAME_DIR/BepInEx/config/SukunaMod/audio/   (a README.txt appears there after the first launch)
MSG
