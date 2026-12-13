#!/usr/bin/env bash
# Builds the two download packages from a compiled SukunaMod.dll.
#   dist/SukunaMod-<ver>-r2modman.zip   Thunderstore-format (import into r2modman / Gale / Thunderstore Mod Manager)
#   dist/SukunaMod-<ver>-manual.zip     BepInEx/plugins layout + Steam Deck installer script
set -euo pipefail
cd "$(dirname "$0")"
DLL="${1:-bin/Release/netstandard2.1/SukunaMod.dll}"
[ -f "$DLL" ] || { echo "DLL not found: $DLL"; exit 1; }
VERSION="$(grep -oP '(?<=<Version>)[^<]+' Directory.Build.props | head -n1)"
rm -rf package dist; mkdir -p dist

# ---- manual package ----
mkdir -p package/manual/BepInEx/plugins/SukunaMod
cp "$DLL" package/manual/BepInEx/plugins/SukunaMod/
cp deck/install_on_steam_deck.sh deck/INSTALL.txt package/manual/
(cd package/manual && zip -qr "../../dist/SukunaMod-$VERSION-manual.zip" .)

# ---- r2modman / Thunderstore package ----
mkdir -p package/ts
cp "$DLL" package/ts/SukunaMod.dll
cp thunderstore/icon.png thunderstore/README.md package/ts/
cat > package/ts/manifest.json <<JSON
{
  "name": "SukunaMod",
  "version_number": "$VERSION",
  "website_url": "",
  "description": "Cursed-technique powers (Dismantle, Cleave, Fuga, Malevolent Shrine, World Slash) with domain music, a crimson Hornet tint and Steam Deck controls.",
  "dependencies": ["silksong_modding-BepInExPack_Silksong-1.0.3"]
}
JSON
(cd package/ts && zip -qr "../../dist/SukunaMod-$VERSION-r2modman.zip" .)

echo "Built:"; ls -la dist
