using UnityEngine;

namespace SukunaMod
{
    /// <summary>
    /// Cursed-energy bar + technique tiles, drawn with Unity's built-in immediate-mode GUI (no assets).
    /// Sized from the screen height so it looks right on the Steam Deck's 1280x800 and on big monitors.
    /// </summary>
    internal sealed class Hud
    {
        GUIStyle keyStyle, tagStyle, textStyle;
        string toast = "";
        float toastLeft;
        float flashAlpha;
        Color flashColor = Color.white;
        float domainAlpha;

        public void ShowToast(string msg)
        {
            toast = msg;
            toastLeft = 2.2f;
        }

        public void SetFlash(Color c, float alpha)
        {
            flashColor = c;
            flashAlpha = Mathf.Max(flashAlpha, alpha);
        }

        public void Tick(float dt, AbilitySystem a)
        {
            toastLeft -= dt;
            flashAlpha = Mathf.Max(0f, flashAlpha - dt * 1.6f);
            float target = a.ShrineActive ? 0.16f : 0f;
            domainAlpha = Mathf.MoveTowards(domainAlpha, target, dt * 0.35f);
        }

        static Rect Tile(int i, float s)
        {
            float tile = 54f * s, gap = 6f * s;
            float left = 24f * s, bottom = 22f * s;
            return new Rect(left + i * (tile + gap), Screen.height - bottom - tile, tile, tile);
        }

        static void Box(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
        }

        void EnsureStyles(float s)
        {
            if (keyStyle == null)
            {
                keyStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                tagStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter };
                textStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            }

            keyStyle.fontSize = Mathf.RoundToInt(20f * s);
            tagStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(9.5f * s));
            textStyle.fontSize = Mathf.RoundToInt(15f * s);
        }

        public void OnGUI(AbilitySystem a, ModConfig cfg, bool visible)
        {
            if (!visible) return;
            Event e = Event.current;
            float s = Mathf.Max(0.5f, Screen.height / 800f) * cfg.HudScale.Value;
            EnsureStyles(s); // Toasts can be visible even when the HUD tiles are disabled.

            // touchscreen: tap a tile to cast
            if (visible && e.type == EventType.MouseDown && cfg.TouchTiles.Value && cfg.ShowHud.Value)
            {
                for (int i = 0; i < AbilityInfo.Count; i++)
                {
                    if (Tile(i, s).Contains(e.mousePosition))
                    {
                        a.QueueCast((AbilityId)i);
                        e.Use();
                        return;
                    }
                }
            }

            if (e.type != EventType.Repaint) return;

            Color prev = GUI.color;
            Rect full = new Rect(0f, 0f, Screen.width, Screen.height);
            if (domainAlpha > 0.005f) Box(full, new Color(0.45f, 0f, 0.05f, domainAlpha));
            if (flashAlpha > 0.005f) Box(full, new Color(flashColor.r, flashColor.g, flashColor.b, Mathf.Clamp01(flashAlpha)));

            if (cfg.ShowHud.Value)
            {
                EnsureStyles(s);
                DrawBar(a, s);
                for (int i = 0; i < AbilityInfo.Count; i++) DrawTile(a, cfg, i, s);
            }

            if (toastLeft > 0f)
            {
                float w = 520f * s, h = 34f * s;
                Rect r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.78f, w, h);
                Box(r, new Color(0f, 0f, 0f, 0.55f * Mathf.Clamp01(toastLeft)));
                textStyle.normal.textColor = new Color(1f, 0.9f, 0.9f, Mathf.Clamp01(toastLeft * 2f));
                GUI.color = Color.white;
                GUI.Label(r, toast, textStyle);
            }

            GUI.color = prev;
        }

        void DrawBar(AbilitySystem a, float s)
        {
            Rect first = Tile(0, s);
            Rect last = Tile(AbilityInfo.Count - 1, s);
            float w = last.xMax - first.x;
            float h = 14f * s;
            Rect bar = new Rect(first.x, first.y - 10f * s - h, w, h);
            Box(new Rect(bar.x - 2f * s, bar.y - 2f * s, bar.width + 4f * s, bar.height + 4f * s), new Color(0f, 0f, 0f, 0.65f));
            float frac = Mathf.Clamp01(a.Energy / Mathf.Max(1f, a.MaxEnergy));
            Color fill = a.SurgeActive ? new Color(1f, 0.25f, 0.25f, 1f) : Color.Lerp(new Color(0.45f, 0.03f, 0.1f, 1f), new Color(0.95f, 0.15f, 0.2f, 1f), frac);
            Box(new Rect(bar.x, bar.y, bar.width * frac, bar.height), fill);
        }

        void DrawTile(AbilitySystem a, ModConfig cfg, int i, float s)
        {
            AbilityId id = (AbilityId)i;
            Rect r = Tile(i, s);
            bool unlocked = a.Unlocked(id);
            bool active = (id == AbilityId.Shrine && a.ShrineActive) || (id == AbilityId.Surge && a.SurgeActive);
            bool ready = unlocked && a.Cooldown[i] <= 0f && a.Energy >= a.Cost(id);

            Color border = !unlocked ? new Color(0.25f, 0.25f, 0.25f, 0.8f)
                : active ? new Color(1f, 0.85f, 0.35f, 1f)
                : ready ? new Color(0.9f, 0.12f, 0.2f, 1f)
                : new Color(0.45f, 0.4f, 0.4f, 0.9f);
            float b = 2f * s;
            Box(new Rect(r.x - b, r.y - b, r.width + 2f * b, r.height + 2f * b), border);
            Box(r, new Color(0.04f, 0.02f, 0.03f, 0.82f));

            if (unlocked && a.Cooldown[i] > 0f && a.CooldownMax[i] > 0.01f)
            {
                float frac = Mathf.Clamp01(a.Cooldown[i] / a.CooldownMax[i]);
                Box(new Rect(r.x, r.y, r.width, r.height * frac), new Color(0.5f, 0.5f, 0.55f, 0.45f));
            }

            GUI.color = Color.white;
            keyStyle.normal.textColor = unlocked ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1f);
            GUI.Label(new Rect(r.x, r.y - 4f * s, r.width, r.height), unlocked ? InputMap.Label(cfg.Keys[i].Value) : "LV" + AbilityInfo.UnlockLevel[i], keyStyle);
            tagStyle.normal.textColor = unlocked ? new Color(1f, 0.8f, 0.8f, 1f) : new Color(0.5f, 0.5f, 0.5f, 1f);
            GUI.Label(new Rect(r.x, r.y, r.width, r.height - 2f * s), AbilityInfo.Tag[i], tagStyle);
        }
    }
}
