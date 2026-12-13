#!/usr/bin/env bash
# Builds two download packages from a compiled SukunaMod.dll.
#   dist/SukunaMod-<ver>-r2modman.zip  Thunderstore-format package
#   dist/SukunaMod-<ver>-manual.zip    BepInEx/plugins layout + Steam Deck installer
set -euo pipefail
cd "$(dirname "$0")"

DLL="${1:-bin/Release/netstandard2.1/SukunaMod.dll}"
[ -f "$DLL" ] || { echo "DLL not found: $DLL"; exit 1; }
VERSION="$(grep -oP '(?<=<Version>)[^<]+' Directory.Build.props | head -n1)"
rm -rf package dist
mkdir -p dist

# ---- Manual package ----
mkdir -p package/manual/BepInEx/plugins/SukunaMod
cp "$DLL" package/manual/BepInEx/plugins/SukunaMod/
cp deck/install_on_steam_deck.sh deck/INSTALL.txt package/manual/
(cd package/manual && zip -qr "../../dist/SukunaMod-$VERSION-manual.zip" .)

# ---- Thunderstore / r2modman package ----
mkdir -p package/ts/BepInEx/plugins/SukunaMod
cp "$DLL" package/ts/BepInEx/plugins/SukunaMod/
cp thunderstore/icon.png thunderstore/README.md package/ts/
cat > package/ts/manifest.json <<JSON
{
  "name": "SukunaMod",
  "version_number": "$VERSION",
  "website_url": "https://github.com/latricepickett312-commits/SukunaMod-2-",
  "description": "Cursed-technique powers for Hollow Knight: Silksong, with Steam Deck controls.",
  "dependencies": ["silksong_modding-BepInExPack_Silksong-1.0.3"]
}
JSON
(cd package/ts && zip -qr "../../dist/SukunaMod-$VERSION-r2modman.zip" .)

echo "Built:"
ls -la dist
