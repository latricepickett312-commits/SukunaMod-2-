using UnityEngine;

namespace SukunaMod
{
    /// <summary>
    /// "Crimson Sovereign": a built-in colour tint for Hornet (no art files needed).
    /// For fully hand-drawn skins use a sprite-replacement mod (see skin/README.md).
    /// </summary>
    internal sealed class SkinTint
    {
        public static readonly Color Tint = new Color(1.00f, 0.42f, 0.46f, 1f);

        tk2dSprite sprite;
        float nextLookup;

        public void Apply(bool enabled)
        {
            HeroController hc = GameBridge.Hero;
            if (hc == null)
            {
                sprite = null;
                return;
            }

            if (sprite == null)
            {
                if (Time.unscaledTime < nextLookup) return;
                nextLookup = Time.unscaledTime + 1f;
                sprite = hc.GetComponent<tk2dSprite>();
                if (sprite == null) return;
            }

            // Only touch the colour when the game itself is leaving it at plain white (so hit-flashes still work).
            Color cur = sprite.color;
            if (enabled)
            {
                if (cur == Color.white) sprite.color = Tint;
            }
            else if (cur == Tint)
            {
                sprite.color = Color.white;
            }
        }
    }
}
