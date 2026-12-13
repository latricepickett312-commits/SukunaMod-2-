# SukunaMod — cursed techniques for Hollow Knight: Silksong

SukunaMod adds eight cursed techniques, a cursed-energy gauge, a configurable HUD, original synthesized sound effects, and Steam Deck-friendly input options.

> **Development status:** This is a repaired development build, not yet a verified release. The repository has not been confirmed to compile against the current Silksong game libraries or tested in a live game session. A green GitHub build is the next gate; in-game testing is still required afterward.

## Techniques

| Default key | Technique | Behaviour |
|---|---|---|
| J (hold = barrage) | Dismantle | Three forward slashes |
| K | Cleave | Locks the nearest enemy and adapts damage to its remaining HP |
| L (hold and release) | Fuga | Charge and fire an explosive flame arrow |
| U | Spiderweb | Three pulses of surrounding cuts |
| I | Malevolent Shrine | Temporary domain that repeatedly damages enemies in range |
| O | Reverse Cursed Technique | Restores masks |
| H | Cursed Energy Surge | Temporary damage and energy-regeneration boost |
| P | World Cutting Slash | Wind-up followed by a long-range slash |

The default Finger Level is 20, which unlocks every technique. Lower it in the BepInEx configuration to unlock techniques gradually.

## Build from GitHub

1. Open the repository's **Actions** tab.
2. Select the newest **Build SukunaMod** run.
3. Wait for the build and packaging jobs to finish.
4. When the run succeeds, open its **Artifacts** section and download **SukunaMod-downloads**.
5. Extract the artifact ZIP. It contains:
   - `SukunaMod-0.1.0-r2modman.zip` — import into r2modman/Gale.
   - `SukunaMod-0.1.0-manual.zip` — manual BepInEx layout plus the Steam Deck installer.

If the build fails, open the failed job, expand the failing step, and save or copy the error log. The first meaningful NuGet or C# error is usually the most useful.

## Install on Steam Deck

Use Desktop Mode.

### Option A — r2modman / Gale

1. Install r2modman or Gale and create a Hollow Knight: Silksong profile.
2. Make sure the profile includes `BepInExPack_Silksong`.
3. Import `SukunaMod-0.1.0-r2modman.zip` as a local mod.
4. Launch Silksong through the mod manager.

### Option B — manual

1. Launch Silksong normally once, then close it.
2. Extract `SukunaMod-0.1.0-manual.zip`.
3. Open a terminal in the extracted folder and run:
   `bash install_on_steam_deck.sh`
4. Follow the launch-option and Proton instructions printed by the installer.
5. Start the game and inspect `BepInEx/LogOutput.log`.

The script installs BepInEx only when it cannot find an existing installation. It does not delete existing files.

## Steam Deck controls

The mod listens for keyboard keys. In Steam Input, bind the back grips or trackpad to the default keys:

- L4 = J (Dismantle)
- R4 = K (Cleave)
- L5 = L (Fuga)
- R5 = I (Malevolent Shrine)
- Trackpad touch menu = U, O, H, P (Spiderweb, Reverse, Surge, World Slash)

The HUD also has touchscreen tiles. If the legacy keyboard input API is unavailable in the game build, use the touchscreen tiles or Steam Input keyboard mapping and check the log.

## Configuration

After the first successful launch, edit:

`BepInEx/config/com.silksongsukuna.kingofcurses.cfg`

Damage, costs, cooldowns, range, energy, HUD size, input, and audio are configurable.

## Diagnostics and required testing

1. Enter active gameplay with Hornet.
2. Press F9.
3. Quit the game.
4. Send `BepInEx/LogOutput.log` for review.

The diagnostic report records the game/Unity version, whether the player controller was found, expected HitInstance members, nearby enemies, number of damage calls, energy state, active effects, and audio state.

Before calling this mod a full release, test each technique against ordinary enemies and bosses, verify it through death/respawn and area transitions, and test the HUD and controls in Steam Deck Gaming Mode. A successful compile alone does not establish that the attacks work in game.

## Audio

The mod generates original placeholder sound effects. Optional user-owned audio can be placed in:

`BepInEx/config/SukunaMod/audio/`

Use the cue names listed in the README.txt created on first launch. Only use audio that you have permission to use; do not bundle copyrighted anime audio or voice clips.
