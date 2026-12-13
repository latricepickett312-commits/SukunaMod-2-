# SukunaMod — cursed techniques for Hollow Knight: Silksong (Steam Deck friendly)

You don't need to write any code. The game-side work is done; you just **build it in the cloud (free, ~10 min, once)** and **install it**.

> **Honest status:** I couldn't launch Silksong while writing this, so it has not been play-tested. The code compiles against
> stand-ins for the game, and every game call it makes is one I checked against a real, working Silksong mod. Expect to need
> one or two small fix-ups after your first launch. That is normal for a first build — see **Troubleshooting**; fixes take minutes.

## What you get

| Key | Technique | What it does |
|---|---|---|
| **J** (hold = barrage) | Dismantle | Three razor slashes forward, long range |
| **K** | Cleave | Locks the nearest enemy and carves a % of its HP — scales with toughness |
| **L** (hold to charge) | Fuga | Flame arrow: bigger charge = bigger blast. Burns enemies afterwards |
| **U** | Spiderweb | Crisscross cuts in a circle around Hornet |
| **I** | Malevolent Shrine | **Domain expansion.** Huge zone that carves everything; Dismantle/Cleave/Spiderweb cost nothing while open. Has its own music |
| **O** | Reverse Cursed Technique | Heals a mask |
| **H** | Cursed Energy Surge | 12 s of extra damage and faster energy |
| **P** | World Cutting Slash | Ultimate: screen-wide slash after a short wind-up (costs the full gauge) |

* Cursed-energy bar + technique tiles at the bottom-left. **On the Steam Deck you can tap a tile with the touchscreen to cast.**
* **Finger Level** (config, 1–20, default **20 = everything unlocked**). Lower it if you want to "earn" techniques.
* Hornet gets a crimson tint (toggle in config). See `skin/README.md` for real custom skins.
* Everything (damage, cost, cooldown, range, keys) is in `BepInEx/config/com.silksongsukuna.kingofcurses.cfg` after the first launch.

## Step 1 — Build it (once)

1. Make a free account at **github.com**.
2. Top-right **+** → **New repository** → name it `SukunaMod` → **Create repository**.
3. Click **uploading an existing file**, then drag in *everything inside this folder* (all files and sub-folders) → **Commit changes**.
4. Open the **Actions** tab. If you see **Build SukunaMod**, great. If not (hidden folders often get skipped on upload): go back to **Code** → **Add file → Create new file**, type the name `.github/workflows/build.yml`, paste in the contents of `BUILD_WORKFLOW_COPY.txt`, **Commit**.
5. In **Actions**, open the newest run. Wait for the green ✓ (2–4 min). Scroll to **Artifacts** → download **SukunaMod-downloads** → unzip. You get two files:
   * `SukunaMod-0.1.0-r2modman.zip` ← for r2modman
   * `SukunaMod-0.1.0-manual.zip` ← for the Deck script / manual install
6. **Red ✗ instead?** Click the run, copy the red error text and send it to me. (Usually a one-line fix.)

## Step 2 — Install (pick ONE)

### Path A — r2modman (recommended)
1. Install **r2modman**, choose the game **Hollow Knight: Silksong**, create a profile. On Steam Deck do this in **Desktop Mode** (get the Linux build from r2modman's project page). It will show a one-time note about launching under Proton — follow what it says.
2. In r2modman install **BepInExPack_Silksong** (it usually does this automatically as a dependency).
3. **Settings → Import local mod** (menu names can shift between versions), pick `SukunaMod-0.1.0-r2modman.zip`. If it asks for details: Name `SukunaMod`, Version `0.1.0`.
4. **Start modded.** Your audio folder lives in the profile: *Settings → Browse profile folder → BepInEx/config/SukunaMod/audio*.

### Path B — Steam Deck script (no mod manager)
1. Launch Silksong once, quit. Switch to **Desktop Mode**.
2. Unzip `SukunaMod-0.1.0-manual.zip`. In that folder: right-click → **Open Terminal Here** → `bash install_on_steam_deck.sh`.
3. It finds the game, installs BepInEx, copies the mod, and prints two Steam settings to apply (launch option `WINEDLLOVERRIDES="winhttp=n,b" %command%` and **Proton 9+** under Compatibility). Do those, return to **Gaming Mode**.

### Path C — Windows PC
Install BepInExPack_Silksong, then copy the `BepInEx` folder from the manual zip into the game folder.

## Step 3 — Steam Deck controls

The mod listens for keyboard keys; **Steam Input turns Deck buttons into those keys**:

1. **Gaming Mode:** Steam button → Silksong → controller icon → **Edit Layout** (or *Controller Settings*).
2. Click **L4** → **Keyboard** tab → press **J**. Do the same: **R4 = K**, **L5 = L**, **R5 = I**.
3. Right trackpad → set it to a **Touch Menu** with **U, O, H, P** on its slots (Spiderweb, Reverse, Surge, World Slash).
4. Save the layout. Or skip all of this and **tap the on-screen tiles**.

Optional: `ControllerCombos = true` in the config lets you hold **L3** and press face buttons — but the pressed button also does its normal game action, so the back-grip route is cleaner.

## Sound & music

* Everything has an **original synthesised sound** (whooshes, thuds, bells, a dark looping drone for the Shrine) — nothing to install.
* **Your own music/voice lines:** I can't include the anime's soundtrack or voice clips. Put files you own in
  `BepInEx/config/SukunaMod/audio/` using the names in the `README.txt` that appears there after first launch
  (`domain_open`, `domain_loop`, `domain_close`, `dismantle`, `cleave`, …). `.wav` always works; `.ogg`/`.mp3` work if the game build supports them.
  Please don't upload a mod package that contains copyrighted audio.
* Volumes: config section **7. Audio**.

## Troubleshooting

1. Play until you can move Hornet, press **F9**, quit.
2. Open `BepInEx/LogOutput.log` in the game folder (or r2modman: *Settings → Browse profile folder → BepInEx*).
3. Send me the log (or the block between `SukunaMod diagnostics` lines). It tells me exactly which game member needs adjusting.

| Symptom | Likely cause |
|---|---|
| Nothing in the log about SukunaMod | BepInEx not loading — recheck the launch option / Proton version |
| HUD shows but techniques do no damage | A game field was renamed — send the log, one-line fix |
| Keys do nothing | Key clash with a game binding — change it in the config, or use the touch tiles |
| Slight lag in big fights | Set `LowEffects = true` (it also self-adjusts if FPS drops) |

After a Silksong update, if the build breaks, send me the error — only `src/GameBridge.cs` ever touches game code.
