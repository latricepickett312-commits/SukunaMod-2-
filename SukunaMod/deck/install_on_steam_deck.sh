#!/usr/bin/env bash
# SukunaMod installer for Steam Deck / SteamOS / Linux (Windows game under Proton).
# Safe to re-run: repairs incomplete BepInEx installs and does not delete game files.
set -Eeuo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
GAME_NAME="Hollow Knight Silksong"
PACK_PAGE="https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/BepInExPack_Silksong/"
PACK_API="https://thunderstore.io/api/experimental/package/silksong_modding/BepInExPack_Silksong/"

say()  { printf '\n==> %s\n' "$*"; }
warn() { printf '\nWARNING: %s\n' "$*" >&2; }
die()  { printf '\nERROR: %s\n' "$*" >&2; exit 1; }

for tool in curl unzip python3 find cp; do
  command -v "$tool" >/dev/null 2>&1 || die "Required command '$tool' was not found."
done

say "Looking for $GAME_NAME ..."
GAME_DIR="${GAME_DIR:-}"
if [[ -z "$GAME_DIR" ]]; then
  candidates=(
    "$HOME/.local/share/Steam/steamapps/common/$GAME_NAME"
    "$HOME/.steam/steam/steamapps/common/$GAME_NAME"
    "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam/steamapps/common/$GAME_NAME"
  )
  for d in "${candidates[@]}"; do
    if [[ -d "$d" ]]; then GAME_DIR="$d"; break; fi
  done
fi
if [[ -z "$GAME_DIR" ]]; then
  GAME_DIR="$(find /run/media /mnt /media "$HOME" -maxdepth 7 -type d -name "$GAME_NAME" -path '*steamapps/common*' -print -quit 2>/dev/null || true)"
fi
[[ -n "$GAME_DIR" && -d "$GAME_DIR" ]] || die "Could not find the game folder. Set GAME_DIR=/full/path and run this installer again."

if [[ ! -f "$GAME_DIR/Hollow Knight Silksong.exe" ]]; then
  warn "I did not find 'Hollow Knight Silksong.exe' directly inside: $GAME_DIR"
  warn "Make sure this is the folder Steam launches (Steam > game > Manage > Browse local files)."
  die "Stopping instead of installing into a possibly incorrect folder."
fi
printf 'Game folder: %s\n' "$GAME_DIR"

# winhttp.dll alone is NOT proof BepInEx is installed. The core loader must exist too.
if [[ -s "$GAME_DIR/winhttp.dll" && -s "$GAME_DIR/doorstop_config.ini" && -s "$GAME_DIR/BepInEx/core/BepInEx.dll" ]]; then
  say "BepInEx core is present. Keeping the existing loader."
else
  say "BepInEx is incomplete (or missing). Downloading the official Silksong pack ..."
  TMP="$(mktemp -d)"
  trap 'rm -rf "$TMP"' EXIT
  curl -fsSL "$PACK_API" -o "$TMP/package.json" || die "Could not reach Thunderstore. Download BepInExPack_Silksong manually from $PACK_PAGE."

  URL="$(python3 - "$TMP/package.json" <<'PY'
import json, sys
with open(sys.argv[1], encoding='utf-8') as f:
    data = json.load(f)
print(data.get('latest', {}).get('download_url', ''))
PY
)"
  [[ -n "$URL" ]] || die "Thunderstore did not return a package download URL."
  curl -fL --retry 2 -o "$TMP/bepinex.zip" "$URL" || die "BepInEx package download failed."
  mkdir -p "$TMP/unpacked"
  unzip -q "$TMP/bepinex.zip" -d "$TMP/unpacked" || die "Could not extract the BepInEx package."

  SRC=""
  while IFS= read -r winhttp; do
    candidate="$(dirname "$winhttp")"
    if [[ -s "$candidate/BepInEx/core/BepInEx.dll" && -s "$candidate/doorstop_config.ini" ]]; then
      SRC="$candidate"
      break
    fi
  done < <(find "$TMP/unpacked" -type f -name winhttp.dll -print)

  [[ -n "$SRC" ]] || {
    echo "Files found in the downloaded pack:" >&2
    find "$TMP/unpacked" -maxdepth 5 -type f | sed -n '1,100p' >&2
    die "Downloaded archive did not contain the expected loader layout."
  }
  cp -a "$SRC"/. "$GAME_DIR"/
  [[ -s "$GAME_DIR/winhttp.dll" ]] || die "winhttp.dll is still missing after copy."
  [[ -s "$GAME_DIR/doorstop_config.ini" ]] || die "doorstop_config.ini is still missing after copy."
  [[ -s "$GAME_DIR/BepInEx/core/BepInEx.dll" ]] || die "BepInEx core is still missing after copy."
  say "BepInEx loader installed and verified."
fi

PLUGIN_SOURCE="$HERE/BepInEx/plugins/SukunaMod/SukunaMod.dll"
[[ -s "$PLUGIN_SOURCE" ]] || die "SukunaMod.dll was not found in this extracted installer. Extract the entire ZIP and run this script from that folder."
say "Installing SukunaMod plugin ..."
mkdir -p "$GAME_DIR/BepInEx/plugins/SukunaMod"
cp -f "$PLUGIN_SOURCE" "$GAME_DIR/BepInEx/plugins/SukunaMod/SukunaMod.dll"
[[ -s "$GAME_DIR/BepInEx/plugins/SukunaMod/SukunaMod.dll" ]] || die "SukunaMod.dll copy failed."

say "Installation files verified:"
printf '  FOUND: %s\n' "$GAME_DIR/winhttp.dll"
printf '  FOUND: %s\n' "$GAME_DIR/doorstop_config.ini"
printf '  FOUND: %s\n' "$GAME_DIR/BepInEx/core/BepInEx.dll"
printf '  FOUND: %s\n' "$GAME_DIR/BepInEx/plugins/SukunaMod/SukunaMod.dll"

cat <<MSG

In Steam > Hollow Knight: Silksong > Properties:

1) General > Launch Options:
   WINEDLLOVERRIDES="winhttp=n,b" %command%

2) Compatibility > Force a specific Steam Play compatibility tool > Proton 9 or newer.

Launch the game once, then close it. Check:
   $GAME_DIR/BepInEx/LogOutput.log

File copying does not prove the plugin loaded; the log confirms that.
MSG
