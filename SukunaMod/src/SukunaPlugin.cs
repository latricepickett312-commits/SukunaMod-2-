using BepInEx;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SukunaMod
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class SukunaPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.silksongsukuna.kingofcurses";
        public const string PluginName = "SukunaMod";
        public const string PluginVersion = "0.1.2";

        internal static ManualLogSource Log;

        ModConfig cfg;
        AbilitySystem abilities;
        Hud hud;
        SkinTint skin;
        AudioSystem audio;
        bool hudVisible;
        bool reportedOnce;

        void Awake()
        {
            Log = Logger;
            Log.LogInfo("Initializing " + PluginName + " " + PluginVersion + "...");
            cfg = new ModConfig(Config);
            Fx.Init();
            hud = new Hud();
            abilities = new AbilitySystem(cfg);
            abilities.Hud = hud;
            abilities.Toast = hud.ShowToast;
            audio = new AudioSystem(cfg, this, System.IO.Path.Combine(Paths.ConfigPath, "SukunaMod"));
            abilities.Audio = audio;
            skin = new SkinTint();
            SceneManager.sceneLoaded += OnSceneLoaded;
            Log.LogInfo(PluginName + " " + PluginVersion + " loaded. FingerLevel " + cfg.FingerLevel.Value + ", press " + cfg.DiagnosticsKey.Value + " in-game for a status report.");
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Fx.Shutdown();
            audio?.Shutdown();
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            abilities.OnSceneChanged();
            Fx.ClearAll();
            Fx.SyncWithHero();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Perf.Tick(Time.unscaledDeltaTime, cfg.LowEffects.Value);

            bool can = GameBridge.CanAct();
            hudVisible = can;
            audio.Tick();
            audio.SetPaused(!can);

            Fx.Tick(dt);

            if (can)
            {
                Timers.Tick(dt);
                if (!reportedOnce)
                {
                    reportedOnce = true;
                    Fx.SyncWithHero();
                    Diagnostics.Run(cfg, abilities, "first gameplay frame", audio);
                }

                abilities.Update(dt);
            }
            else
            {
                abilities.OnNotActing(GameBridge.HeroDead);
            }

            hud.Tick(Time.unscaledDeltaTime, abilities);

            if (InputMap.DiagnosticsPressed(cfg))
            {
                Diagnostics.Run(cfg, abilities, "F9 pressed", audio);
                hud.ShowToast("Diagnostics written to BepInEx/LogOutput.log");
            }
        }

        void LateUpdate()
        {
            skin.Apply(cfg.TintSkin.Value);
        }

        void OnGUI()
        {
            hud.OnGUI(abilities, cfg, hudVisible);
        }
    }
}
