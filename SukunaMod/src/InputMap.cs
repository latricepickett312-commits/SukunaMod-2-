using System;
using UnityEngine;

namespace SukunaMod
{
    /// <summary>Keyboard keys (what Steam Input emits for back grips / trackpads) plus optional controller combos.</summary>
    internal static class InputMap
    {
        static bool inputBroken;

        static KeyCode Joy(int button) => (KeyCode)((int)KeyCode.JoystickButton0 + Mathf.Clamp(button, 0, 19));

        static bool ComboHeld(ModConfig c)
        {
            return c.ControllerCombos.Value && SafeGet(Joy(c.ComboModifierButton.Value));
        }

        static bool SafeGet(KeyCode k)
        {
            if (inputBroken || k == KeyCode.None) return false;
            try { return Input.GetKey(k); }
            catch (Exception e) { Break(e); return false; }
        }

        static bool SafeDown(KeyCode k)
        {
            if (inputBroken || k == KeyCode.None) return false;
            try { return Input.GetKeyDown(k); }
            catch (Exception e) { Break(e); return false; }
        }

        static void Break(Exception e)
        {
            inputBroken = true;
            GameBridge.WarnOnce("input", "Unity's legacy Input is unavailable (" + e.GetType().Name + "). Keyboard/controller shortcuts are off; touchscreen tiles still work.");
        }

        public static bool Down(ModConfig c, AbilityId id)
        {
            int i = (int)id;
            if (SafeDown(c.Keys[i].Value)) return true;
            return ComboHeld(c) && SafeDown(Joy(c.Buttons[i].Value));
        }

        public static bool Held(ModConfig c, AbilityId id)
        {
            int i = (int)id;
            if (SafeGet(c.Keys[i].Value)) return true;
            return ComboHeld(c) && SafeGet(Joy(c.Buttons[i].Value));
        }

        public static bool DiagnosticsPressed(ModConfig c) => SafeDown(c.DiagnosticsKey.Value);

        /// <summary>Short text for a HUD tile, e.g. Alpha1 -> "1", J -> "J".</summary>
        public static string Label(KeyCode k)
        {
            string s = k.ToString();
            if (s.StartsWith("Alpha")) return s.Substring(5);
            if (s.StartsWith("Keypad")) return "N" + s.Substring(6);
            return s.Length <= 3 ? s : s.Substring(0, 3);
        }
    }
}
