using UnityEngine;

namespace SukunaMod
{
    internal enum AbilityId
    {
        Dismantle = 0,
        Cleave = 1,
        Spiderweb = 2,
        Fuga = 3,
        Shrine = 4,
        Reverse = 5,
        Surge = 6,
        WorldSlash = 7,
    }

    /// <summary>Static tables describing every ability. Defaults here become the values in the config file.</summary>
    internal static class AbilityInfo
    {
        public const int Count = 8;

        public static readonly string[] Names =
        {
            "Dismantle", "Cleave", "Spiderweb", "Fuga (Flame Arrow)",
            "Malevolent Shrine", "Reverse Cursed Technique", "Cursed Energy Surge", "World Cutting Slash",
        };

        // Four-to-six letter labels for the HUD tiles.
        public static readonly string[] Tag = { "DISM", "CLEAVE", "WEB", "FUGA", "SHRINE", "RCT", "SURGE", "WORLD" };

        // "Finger Level" needed for each ability. Default FingerLevel is 20 = everything unlocked.
        public static readonly int[] UnlockLevel = { 1, 5, 12, 9, 16, 3, 7, 20 };

        public static readonly KeyCode[] DefaultKey =
        {
            KeyCode.J, KeyCode.K, KeyCode.U, KeyCode.L, KeyCode.I, KeyCode.O, KeyCode.H, KeyCode.P,
        };

        // Joystick button numbers (Xbox-style layout under Proton): 0=A 1=B 2=X 3=Y 4=LB 5=RB 6=View 7=Menu 8=L3 9=R3
        public static readonly int[] DefaultButton = { 0, 1, 4, 2, 6, 3, 5, 7 };

        public static readonly float[] DefaultCost = { 6f, 18f, 28f, 35f, 80f, 30f, 20f, 100f };
        public static readonly float[] DefaultCooldown = { 0.25f, 1.2f, 4f, 6f, 30f, 5f, 20f, 45f };

        // Meaning differs per ability: damage per hit / per pulse, except Reverse = masks healed, Surge = damage multiplier.
        public static readonly float[] DefaultDamage = { 3f, 8f, 4f, 30f, 3f, 1f, 1.5f, 150f };
    }
}
