using System.Collections.Generic;
using UnityEngine;

namespace SukunaMod
{
    internal sealed partial class AbilitySystem
    {
        bool worldSlashBusy;

        // ================================================================== DISMANTLE
        // Three razor-thin invisible-ish slashes fired forward. Hold the key for a barrage.
        static readonly float[] DismantleFan = { -6f, 0f, 6f };

        bool DoDismantle()
        {
            Targeting.Refresh(true);
            float face = GameBridge.Face;
            Vector2 origin = GameBridge.HeroPos + new Vector2(0.6f * face, 0.25f);
            float baseAngle = face > 0f ? 0f : 180f;
            float range = cfg.DismantleRange.Value;
            int dmg = ScaledDamage(AbilityId.Dismantle);
            Audio?.Play(Cue.Dismantle, 0.6f);

            for (int i = 0; i < DismantleFan.Length; i++)
            {
                float angle = baseAngle + DismantleFan[i] * face + Random.Range(-2f, 2f);
                Vector2 o = origin + new Vector2(0f, (i - 1) * 0.18f);
                SlashLine(o, Dir(angle), range, dmg, 0.35f, angle);
                if (i == 1 || Fx.Budget > 0.6f) Fx.SlashLine(o, angle, range, 0.07f, Fx.Crimson, 0.14f);
            }

            return true;
        }

        // ================================================================== CLEAVE
        // Adapts to toughness: deals a percentage of the target's current HP (never less than the base damage).
        bool DoCleave()
        {
            Targeting.Refresh(true);
            Vector2 hero = GameBridge.HeroPos;
            float face = GameBridge.Face;
            float range = cfg.CleaveRange.Value;

            int best = -1;
            float bestScore = float.MaxValue;
            List<Target> list = Targeting.List;
            for (int i = 0; i < list.Count; i++)
            {
                Target t = list[i];
                if (t.Hm == null || t.Hm.isDead) continue;
                float d = Vector2.Distance(hero, t.Pos) - t.Radius;
                if (d > range) continue;
                bool inFront = (t.Pos.x - hero.x) * face >= -0.5f;
                float score = d - (inFront ? 3f : 0f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }

            if (best < 0)
            {
                Say("Cleave: no target in range");
                return false;
            }

            HealthManager hm = list[best].Hm;
            Vector2 pos = list[best].Pos;
            float angleToTarget = Mathf.Atan2(pos.y - hero.y, pos.x - hero.x) * Mathf.Rad2Deg;
            int baseDmg = ScaledDamage(AbilityId.Cleave);
            float cleaveSurgeScale = SurgeActive ? cfg.Damage[(int)AbilityId.Surge].Value : 1f;

            // wind-up flash on Hornet, strike a split second later
            Fx.Burst(hero + new Vector2(0.5f * face, 0.3f), 1.6f, Fx.Bone, 0.12f);
            Timers.After(0.06f, () =>
            {
                if (!GameBridge.CanAct() || hm == null || hm.isDead) return;
                int dmg = baseDmg;
                if (GameBridge.TryGetEnemyHp(hm, out int hp) && hp > 0)
                {
                    int adaptive = Mathf.RoundToInt(hp * cfg.CleaveHpPercent.Value * cfg.DamageMultiplier.Value * cfg.FingerScale * cleaveSurgeScale);
                    dmg = Mathf.Clamp(Mathf.Max(baseDmg, adaptive), 1, 400);
                }

                Vector2 p = hm.transform.position;
                Audio?.Play(Cue.Cleave);
                if (Damage.Deal(hm, dmg, angleToTarget)) GainEnergyOnHit();
                Fx.Crescent2(p, angleToTarget, 4.2f, Fx.Crimson, 0.22f);
                Fx.Crescent2(p, angleToTarget + 180f, 3.0f, Fx.Bone, 0.18f);
                Fx.SlashLine(p - Dir(angleToTarget + 35f) * 2f, angleToTarget + 35f, 4f, 0.09f, Fx.Crimson, 0.16f);
                Fx.Burst(p, 2.4f, Fx.Crimson, 0.22f);
            });

            return true;
        }

        // ================================================================== SPIDERWEB
        // A crisscross web of cuts around Hornet: three quick pulses, each hurting everything in range once.
        bool DoSpiderweb()
        {
            Targeting.Refresh(true);
            float radius = cfg.WebRadius.Value;
            int dmg = ScaledDamage(AbilityId.Spiderweb);
            Audio?.Play(Cue.Spiderweb);
            for (int pulse = 0; pulse < 3; pulse++)
            {
                int p = pulse;
                Timers.After(p * 0.12f, () =>
                {
                    if (!GameBridge.CanAct()) return;
                    Targeting.Refresh(true);
                    Vector2 c = GameBridge.HeroPos + new Vector2(0f, 0.2f);
                    HitCircle(c, radius, dmg);
                    int lines = Fx.N(6);
                    for (int k = 0; k < lines; k++)
                    {
                        float ang = k * (180f / lines) + p * 11f;
                        Vector2 d = Dir(ang);
                        Fx.SlashLine(c - d * radius, ang, radius * 2f, 0.06f, Fx.Crimson, 0.2f);
                    }

                    Fx.RingPulse(c, radius, Fx.Crimson, 0.25f);
                });
            }

            return true;
        }

        // ================================================================== WORLD CUTTING SLASH
        // The ultimate: a brief wind-up, then one enormous slash across the whole screen.
        bool DoWorldSlash()
        {
            worldSlashBusy = true;
            float windup = cfg.WorldSlashWindup.Value;
            Vector2 hero = GameBridge.HeroPos;
            Fx.RingPulse(hero, 3.5f, Fx.Bone, windup);
            Fx.Burst(hero, 5f, Fx.Crimson, windup);
            Hud?.SetFlash(Fx.DeepRed, 0.35f);
            Audio?.Play(Cue.WorldWindup);

            Timers.After(windup, () =>
            {
                worldSlashBusy = false;
                if (!GameBridge.CanAct()) return;
                Targeting.Refresh(true);
                float face = GameBridge.Face;
                float angle = face > 0f ? 0f : 180f;
                Vector2 origin = GameBridge.HeroPos + new Vector2(0.8f * face, 0.3f);
                int dmg = ScaledDamage(AbilityId.WorldSlash);
                Audio?.Play(Cue.WorldSlash);
                SlashLine(origin, Dir(angle), 60f, dmg, 1.8f, angle);

                Fx.SlashLine(origin, angle, 60f, 0.55f, Fx.Crimson, 0.55f);
                Fx.Crescent2(origin + new Vector2(2.5f * face, 0f), angle, 9f, Fx.Bone, 0.4f);
                Fx.Embers(origin, 14, 7f, Fx.Crimson);
                Hud?.SetFlash(Color.white, 0.7f);
            });

            return true;
        }
    }
}
