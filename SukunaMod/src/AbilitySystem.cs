using System.Collections.Generic;
using UnityEngine;

namespace SukunaMod
{
    /// <summary>Cursed-energy gauge, cooldowns, input dispatch. The techniques themselves live in the partial files.</summary>
    internal sealed partial class AbilitySystem
    {
        readonly ModConfig cfg;
        readonly bool[] queued = new bool[AbilityInfo.Count];
        float toastThrottle;

        public float Energy;
        public readonly float[] Cooldown = new float[AbilityInfo.Count];
        public readonly float[] CooldownMax = new float[AbilityInfo.Count];

        /// <summary>Set by the plugin so the HUD can show messages.</summary>
        public System.Action<string> Toast;
        public Hud Hud;
        public AudioSystem Audio;

        public AbilitySystem(ModConfig config)
        {
            cfg = config;
            Energy = config.EnergyMax.Value;
        }

        public float MaxEnergy => cfg.EnergyMax.Value;
        public bool Unlocked(AbilityId id) => cfg.FingerLevel.Value >= AbilityInfo.UnlockLevel[(int)id];

        /// <summary>Called by the touchscreen tiles.</summary>
        public void QueueCast(AbilityId id) => queued[(int)id] = true;

        public float Cost(AbilityId id)
        {
            if (ShrineActive && (id == AbilityId.Dismantle || id == AbilityId.Cleave || id == AbilityId.Spiderweb)) return 0f;
            return cfg.Cost[(int)id].Value;
        }

        /// <summary>Final damage number for an ability after finger level, global multiplier and Surge.</summary>
        int ScaledDamage(AbilityId id, float extra = 1f)
        {
            float v = cfg.Damage[(int)id].Value * cfg.DamageMultiplier.Value * cfg.FingerScale * extra;
            if (SurgeActive) v *= cfg.Damage[(int)AbilityId.Surge].Value;
            return Mathf.Max(1, Mathf.RoundToInt(v));
        }

        void GainEnergyOnHit()
        {
            Energy = Mathf.Min(MaxEnergy, Energy + cfg.EnergyOnHit.Value);
        }

        void Say(string msg)
        {
            if (toastThrottle > 0f) return;
            toastThrottle = 0.9f;
            Toast?.Invoke(msg);
        }

        // ------------------------------------------------------------------ per-frame

        public void Update(float dt)
        {
            toastThrottle -= dt;
            for (int i = 0; i < Cooldown.Length; i++)
            {
                if (Cooldown[i] > 0f) Cooldown[i] = Mathf.Max(0f, Cooldown[i] - dt);
            }

            float regen = cfg.EnergyRegen.Value * (SurgeActive ? 2.5f : 1f);
            Energy = Mathf.Min(MaxEnergy, Energy + regen * dt);

            TickSurge(dt);
            TickShrine(dt);
            TickArrows(dt);
            TickBurns(dt);
            HandleInput(dt);
        }

        /// <summary>Called instead of Update while the game is paused / in a cutscene / Hornet is dead.</summary>
        public void OnNotActing(bool heroDead)
        {
            CancelFugaCharge();
            for (int i = 0; i < queued.Length; i++) queued[i] = false;
            if (heroDead)
            {
                Timers.Clear();
                worldSlashBusy = false;
                arrows.Clear();
                burns.Clear();
                SurgeActive = false;
                SurgeLeft = 0f;
                EndShrine(false);
            }
        }

        public void OnSceneChanged()
        {
            CancelFugaCharge();
            EndShrine(false);
            SurgeActive = false;
            SurgeLeft = 0f;
            arrows.Clear();
            burns.Clear();
            worldSlashBusy = false;
            Timers.Clear();
            Targeting.Invalidate();
        }

        // ------------------------------------------------------------------ input

        void HandleInput(float dt)
        {
            for (int i = 0; i < AbilityInfo.Count; i++)
            {
                AbilityId id = (AbilityId)i;
                if (id == AbilityId.Fuga) continue;

                bool want = queued[i];
                queued[i] = false;
                if (!want)
                {
                    // Dismantle can be held for a barrage; the cooldown paces it.
                    want = id == AbilityId.Dismantle ? InputMap.Held(cfg, id) : InputMap.Down(cfg, id);
                }

                if (want) TryUse(id);
            }

            HandleFugaInput(dt);
        }

        bool TryUse(AbilityId id)
        {
            int i = (int)id;
            if (!Unlocked(id))
            {
                Say(AbilityInfo.Names[i] + " unlocks at Finger Level " + AbilityInfo.UnlockLevel[i]);
                return false;
            }

            if (Cooldown[i] > 0f) return false;
            if (worldSlashBusy) return false;

            float cost = Cost(id);
            if (Energy < cost)
            {
                Say("Not enough cursed energy");
                return false;
            }

            bool ok;
            switch (id)
            {
                case AbilityId.Dismantle: ok = DoDismantle(); break;
                case AbilityId.Cleave: ok = DoCleave(); break;
                case AbilityId.Spiderweb: ok = DoSpiderweb(); break;
                case AbilityId.Shrine: ok = DoShrine(); break;
                case AbilityId.Reverse: ok = DoReverse(); break;
                case AbilityId.Surge: ok = DoSurge(); break;
                case AbilityId.WorldSlash: ok = DoWorldSlash(); break;
                default: ok = false; break;
            }

            if (ok) Spend(id, cost);
            return ok;
        }

        void Spend(AbilityId id, float cost)
        {
            int i = (int)id;
            Energy = Mathf.Max(0f, Energy - cost);
            CooldownMax[i] = cfg.Cooldown[i].Value;
            Cooldown[i] = CooldownMax[i];
        }

        // ------------------------------------------------------------------ shared helpers

        static Vector2 Dir(float angleDeg)
        {
            float r = angleDeg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), Mathf.Sin(r));
        }

        static Vector2 ClosestOnSegment(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 0.0001f) return a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
            return a + ab * t;
        }

        /// <summary>Hurts every enemy touching a line. Returns how many were hit.</summary>
        int SlashLine(Vector2 origin, Vector2 dir, float length, int damage, float halfWidth, float hitAngle)
        {
            int hits = 0;
            Vector2 end = origin + dir * length;
            List<Target> list = Targeting.List;
            for (int i = 0; i < list.Count; i++)
            {
                Target t = list[i];
                if (t.Hm == null || t.Hm.isDead) continue;
                Vector2 c = ClosestOnSegment(origin, end, t.Pos);
                float reach = t.Radius + halfWidth;
                if ((c - t.Pos).sqrMagnitude > reach * reach) continue;
                if (Damage.Deal(t.Hm, damage, hitAngle))
                {
                    hits++;
                    GainEnergyOnHit();
                    Fx.Burst(t.Pos, 1.1f, Fx.Crimson, 0.18f);
                }
            }

            return hits;
        }

        /// <summary>Hurts every enemy inside a circle (once each).</summary>
        int HitCircle(Vector2 center, float radius, int damage)
        {
            int hits = 0;
            List<Target> list = Targeting.List;
            for (int i = 0; i < list.Count; i++)
            {
                Target t = list[i];
                if (t.Hm == null || t.Hm.isDead) continue;
                float reach = radius + t.Radius;
                if ((t.Pos - center).sqrMagnitude > reach * reach) continue;
                float ang = Mathf.Atan2(t.Pos.y - center.y, t.Pos.x - center.x) * Mathf.Rad2Deg;
                if (Damage.Deal(t.Hm, damage, ang))
                {
                    hits++;
                    GainEnergyOnHit();
                }
            }

            return hits;
        }
    }
}
