using System.Text;
using UnityEngine;

namespace SukunaMod
{
    /// <summary>Press F9 (or it runs once automatically on your first moment of gameplay) to print a status report to the log.</summary>
    internal static class Diagnostics
    {
        static readonly string[] HitFields = { "Source", "AttackType", "DamageDealt", "Multiplier", "MagnitudeMultiplier", "Direction" };

        public static void Run(ModConfig cfg, AbilitySystem abilities, string reason, AudioSystem audio)
        {
            var sb = new StringBuilder(1024);
            sb.AppendLine();
            sb.AppendLine("================ SukunaMod diagnostics (" + reason + ") ================");
            sb.AppendLine("Mod version : " + SukunaPlugin.PluginVersion);
            sb.AppendLine("Game version: " + Application.version + "   Unity " + Application.unityVersion + "   Platform " + Application.platform);
            sb.AppendLine("Screen      : " + Screen.width + "x" + Screen.height + "   avg frame " + (Perf.AverageFrame * 1000f).ToString("0.0") + " ms   fx budget " + Fx.Budget.ToString("0.00"));
            sb.AppendLine("Hero found  : " + GameBridge.HeroExists + "   CanAct: " + GameBridge.CanAct());
            sb.AppendLine("Terrain mask: " + GameBridge.TerrainMask + (GameBridge.TerrainMask == 0 ? "  (layer 'Terrain' not found - Fuga will pass through walls)" : ""));

            foreach (string f in HitFields)
            {
                sb.AppendLine("HitInstance." + f + " : " + (GameBridge.HasMember(typeof(HitInstance), f) ? "ok" : "MISSING"));
            }

            sb.AppendLine("HealthManager.hp : " + (GameBridge.HasMember(typeof(HealthManager), "hp") ? "ok" : "missing (Cleave falls back to flat damage)"));

            Targeting.Refresh(true);
            sb.AppendLine("Enemies nearby    : " + Targeting.List.Count);
            sb.AppendLine("Hits delivered    : " + Damage.Applied);
            sb.AppendLine("Energy            : " + abilities.Energy.ToString("0") + "/" + abilities.MaxEnergy.ToString("0") + "   FingerLevel " + cfg.FingerLevel.Value);
            sb.AppendLine("Active fx objects : " + Fx.ActiveCount);
            sb.AppendLine("Audio             : " + (audio != null ? audio.Summary() : "off"));
            sb.AppendLine("=======================================================================");
            SukunaPlugin.Log.LogInfo(sb.ToString());
        }
    }

    /// <summary>Watches the framerate and thins out effects if the Deck is struggling (e.g. in a big boss fight).</summary>
    internal static class Perf
    {
        public static float AverageFrame = 1f / 60f;

        public static void Tick(float unscaledDt, bool lowEffects)
        {
            if (unscaledDt <= 0f || unscaledDt > 0.5f) return;
            AverageFrame = Mathf.Lerp(AverageFrame, unscaledDt, 0.05f);
            float ceiling = lowEffects ? 0.4f : 1f;

            if (AverageFrame > 0.045f) Fx.Budget = Mathf.Max(0.25f, Fx.Budget - 0.5f * unscaledDt);
            else if (AverageFrame < 0.038f) Fx.Budget = Mathf.Min(ceiling, Fx.Budget + 0.25f * unscaledDt);

            if (Fx.Budget > ceiling) Fx.Budget = ceiling;
        }
    }
}
