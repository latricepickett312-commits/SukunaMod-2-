using BepInEx.Configuration;
using UnityEngine;

namespace SukunaMod
{
    /// <summary>Every tweakable value. BepInEx writes these to BepInEx/config/com.silksongsukuna.kingofcurses.cfg</summary>
    internal sealed class ModConfig
    {
        // --- General ---
        public readonly ConfigEntry<int> FingerLevel;
        public readonly ConfigEntry<float> DamageMultiplier;
        public readonly ConfigEntry<bool> TintSkin;

        // --- Cursed energy ---
        public readonly ConfigEntry<float> EnergyMax;
        public readonly ConfigEntry<float> EnergyRegen;
        public readonly ConfigEntry<float> EnergyOnHit;

        // --- Interface / Steam Deck ---
        public readonly ConfigEntry<bool> ShowHud;
        public readonly ConfigEntry<float> HudScale;
        public readonly ConfigEntry<bool> TouchTiles;
        public readonly ConfigEntry<bool> LowEffects;

        // --- Input ---
        public readonly ConfigEntry<KeyCode>[] Keys = new ConfigEntry<KeyCode>[AbilityInfo.Count];
        public readonly ConfigEntry<KeyCode> DiagnosticsKey;
        public readonly ConfigEntry<bool> ControllerCombos;
        public readonly ConfigEntry<int> ComboModifierButton;
        public readonly ConfigEntry<int>[] Buttons = new ConfigEntry<int>[AbilityInfo.Count];

        // --- Balance ---
        public readonly ConfigEntry<float>[] Cost = new ConfigEntry<float>[AbilityInfo.Count];
        public readonly ConfigEntry<float>[] Cooldown = new ConfigEntry<float>[AbilityInfo.Count];
        public readonly ConfigEntry<float>[] Damage = new ConfigEntry<float>[AbilityInfo.Count];

        public readonly ConfigEntry<float> DismantleRange;
        public readonly ConfigEntry<float> CleaveRange;
        public readonly ConfigEntry<float> CleaveHpPercent;
        public readonly ConfigEntry<float> WebRadius;
        public readonly ConfigEntry<float> FugaRadius;
        public readonly ConfigEntry<float> FugaChargeSeconds;
        public readonly ConfigEntry<float> ShrineRadius;
        public readonly ConfigEntry<float> ShrineDuration;
        public readonly ConfigEntry<float> SurgeDuration;
        public readonly ConfigEntry<float> WorldSlashWindup;

        // --- Audio ---
        public readonly ConfigEntry<bool> AudioEnabled;
        public readonly ConfigEntry<float> AudioVolume;
        public readonly ConfigEntry<float> MusicVolume;
        public readonly ConfigEntry<bool> DomainMusic;

        public ModConfig(ConfigFile c)
        {
            const string general = "1. General";
            FingerLevel = c.Bind(general, "FingerLevel", 20,
                new ConfigDescription(
                    "Power level, 1-20. 20 = every technique unlocked at full strength (default). " +
                    "Lower it if you want to 'earn' techniques: Dismantle 1, Reverse 3, Cleave 5, Surge 7, Fuga 9, Spiderweb 12, Shrine 16, World Slash 20.",
                    new AcceptableValueRange<int>(1, 20)));
            DamageMultiplier = c.Bind(general, "DamageMultiplier", 1f,
                new ConfigDescription("Multiplies ALL technique damage. 0.5 = easier game feel, 2 = overpowered.",
                    new AcceptableValueRange<float>(0.1f, 10f)));
            TintSkin = c.Bind(general, "CrimsonSovereignTint", true,
                "Applies the built-in crimson 'Cursed King' colour tint to Hornet. For fully custom art see skin/README.md.");

            const string energy = "2. Cursed energy";
            EnergyMax = c.Bind(energy, "MaxEnergy", 100f, new ConfigDescription("Size of the cursed-energy gauge.", new AcceptableValueRange<float>(20f, 500f)));
            EnergyRegen = c.Bind(energy, "RegenPerSecond", 10f, new ConfigDescription("Energy regained per second.", new AcceptableValueRange<float>(0f, 100f)));
            EnergyOnHit = c.Bind(energy, "EnergyPerHit", 0.4f, new ConfigDescription("Energy refunded every time a technique lands a hit.", new AcceptableValueRange<float>(0f, 10f)));

            const string ui = "3. Interface and Steam Deck";
            ShowHud = c.Bind(ui, "ShowHud", true, "Show the cursed-energy bar and technique tiles.");
            HudScale = c.Bind(ui, "HudScale", 1f, new ConfigDescription("Size of the HUD. The HUD already scales with screen height (tuned for the Deck's 1280x800).", new AcceptableValueRange<float>(0.5f, 2.5f)));
            TouchTiles = c.Bind(ui, "TouchscreenTiles", true, "Steam Deck touchscreen: tap a technique tile to cast it.");
            LowEffects = c.Bind(ui, "LowEffects", false, "Fewer visual effects. The mod also lowers effects by itself if the framerate drops.");

            const string input = "4. Input";
            for (int i = 0; i < AbilityInfo.Count; i++)
            {
                string keyDescription = i == 0
                    ? "Keyboard key for this technique. On Steam Deck, bind the keys to back grips or trackpad through Steam Input (see README)."
                    : "Keyboard key used to activate this technique.";
                Keys[i] = c.Bind(input, AbilityInfo.Names[i] + " key", AbilityInfo.DefaultKey[i], keyDescription);
            }
            DiagnosticsKey = c.Bind(input, "Diagnostics key", KeyCode.F9, "Writes a status report to BepInEx/LogOutput.log (send it if something does not work).");
            ControllerCombos = c.Bind(input, "ControllerCombos", false,
                "Hold the modifier button and press another button to cast. Off by default because the pressed button ALSO does its normal game action.");
            ComboModifierButton = c.Bind(input, "ComboModifierButton", 8, new ConfigDescription("Joystick button number to hold (8 = left-stick click on the Proton/Windows layout).", new AcceptableValueRange<int>(0, 19)));
            for (int i = 0; i < AbilityInfo.Count; i++)
            {
                Buttons[i] = c.Bind(input, AbilityInfo.Names[i] + " combo button", AbilityInfo.DefaultButton[i],
                    new ConfigDescription("Joystick button index used for this technique's controller combo.", new AcceptableValueRange<int>(0, 19)));
            }

            const string balance = "5. Balance";
            for (int i = 0; i < AbilityInfo.Count; i++)
            {
                string n = AbilityInfo.Names[i];
                Cost[i] = c.Bind(balance, n + " energy cost", AbilityInfo.DefaultCost[i],
                    new ConfigDescription("Cursed energy consumed when this technique is used.", new AcceptableValueRange<float>(0f, 500f)));
                Cooldown[i] = c.Bind(balance, n + " cooldown (s)", AbilityInfo.DefaultCooldown[i],
                    new ConfigDescription("Time in seconds before this technique can be used again.", new AcceptableValueRange<float>(0f, 300f)));
                string dmgNote = i == (int)AbilityId.Reverse ? "masks healed" : i == (int)AbilityId.Surge ? "damage multiplier while active" : "damage";
                Damage[i] = c.Bind(balance, n + " " + dmgNote, AbilityInfo.DefaultDamage[i],
                    new ConfigDescription("Base value used by this technique's damage or healing calculation.", new AcceptableValueRange<float>(0f, 5000f)));
            }

            const string tuning = "6. Technique tuning";
            DismantleRange = c.Bind(tuning, "Dismantle range", 14f, new ConfigDescription("Maximum range for Dismantle.", new AcceptableValueRange<float>(3f, 60f)));
            CleaveRange = c.Bind(tuning, "Cleave range", 12f, new ConfigDescription("Maximum range for Cleave.", new AcceptableValueRange<float>(3f, 40f)));
            CleaveHpPercent = c.Bind(tuning, "Cleave % of target HP", 0.18f, new ConfigDescription("Cleave adapts to toughness: it deals this fraction of the target's current HP (never less than its base damage).", new AcceptableValueRange<float>(0f, 1f)));
            WebRadius = c.Bind(tuning, "Spiderweb radius", 9f, new ConfigDescription("Area radius of Spiderweb.", new AcceptableValueRange<float>(2f, 30f)));
            FugaRadius = c.Bind(tuning, "Fuga blast radius", 4.5f, new ConfigDescription("Area radius of the Fuga blast.", new AcceptableValueRange<float>(1f, 20f)));
            FugaChargeSeconds = c.Bind(tuning, "Fuga full charge time (s)", 1.2f, new ConfigDescription("Hold the key to charge; release to fire.", new AcceptableValueRange<float>(0.2f, 5f)));
            ShrineRadius = c.Bind(tuning, "Shrine radius", 12f, new ConfigDescription("Area radius of Malevolent Shrine.", new AcceptableValueRange<float>(4f, 40f)));
            ShrineDuration = c.Bind(tuning, "Shrine duration (s)", 8f, new ConfigDescription("While the Shrine is open, Dismantle, Cleave, and Spiderweb cost no energy.", new AcceptableValueRange<float>(2f, 60f)));
            SurgeDuration = c.Bind(tuning, "Surge duration (s)", 12f, new ConfigDescription("How long Cursed Energy Surge remains active.", new AcceptableValueRange<float>(2f, 120f)));
            WorldSlashWindup = c.Bind(tuning, "World Slash wind-up (s)", 0.55f, new ConfigDescription("Charge-up delay before World Cutting Slash is released.", new AcceptableValueRange<float>(0.1f, 3f)));

            const string audio = "7. Audio";
            AudioEnabled = c.Bind(audio, "EnableSounds", true, "Technique sound effects and domain music. Your own files go in BepInEx/config/SukunaMod/audio (see README.txt there).");
            AudioVolume = c.Bind(audio, "SfxVolume", 0.7f, new ConfigDescription("Master volume of this mod's sounds.", new AcceptableValueRange<float>(0f, 1f)));
            MusicVolume = c.Bind(audio, "DomainMusicVolume", 0.8f, new ConfigDescription("Extra volume multiplier for the looping domain music.", new AcceptableValueRange<float>(0f, 1f)));
            DomainMusic = c.Bind(audio, "PlayDomainMusic", true, "Loop music while Malevolent Shrine is open.");
        }

        /// <summary>Damage scaling from Finger Level: 0.525 at level 1 up to 1.0 at level 20.</summary>
        public float FingerScale => 0.5f + 0.5f * (FingerLevel.Value / 20f);
    }
}
