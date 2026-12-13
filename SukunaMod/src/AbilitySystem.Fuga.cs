using System.Collections.Generic;
using UnityEngine;

namespace SukunaMod
{
    internal sealed partial class AbilitySystem
    {
        // ================================================================== FUGA (flame arrow)
        // Hold the key to charge, release to fire. A bigger charge = a bigger, harder-hitting blast.
        sealed class Arrow
        {
            public Vector2 Pos, Vel;
            public float Ttl, Power, Trail;
        }

        struct Burn
        {
            public HealthManager Hm;
            public float Left, Tick;
            public int Dmg;
        }

        readonly List<Arrow> arrows = new List<Arrow>(4);
        readonly List<Burn> burns = new List<Burn>(16);
        bool fugaCharging;
        float fugaCharge, fugaFx;

        void CancelFugaCharge()
        {
            fugaCharging = false;
            fugaCharge = 0f;
        }

        void HandleFugaInput(float dt)
        {
            int i = (int)AbilityId.Fuga;
            bool tapped = queued[i];
            queued[i] = false;

            if (tapped && !fugaCharging && CanStartFuga())
            {
                // touchscreen tap: quick, weak cast
                ReleaseFuga(0.3f);
                return;
            }

            bool down = InputMap.Down(cfg, AbilityId.Fuga);
            bool held = InputMap.Held(cfg, AbilityId.Fuga);

            if (fugaCharging)
            {
                if (!held)
                {
                    float t = Mathf.Clamp01(fugaCharge / cfg.FugaChargeSeconds.Value);
                    ReleaseFuga(t);
                    return;
                }

                fugaCharge += dt;
                fugaFx -= dt;
                if (fugaFx <= 0f)
                {
                    fugaFx = 0.05f;
                    float t = Mathf.Clamp01(fugaCharge / cfg.FugaChargeSeconds.Value);
                    Vector2 hand = GameBridge.HeroPos + new Vector2(0.9f * GameBridge.Face, 0.35f);
                    float size = 0.7f + 1.6f * t;
                    Fx.Spawn(Fx.Glow, hand, 0f, new Vector2(size, size), new Vector2(size * 0.8f, size * 0.8f), Fx.Ember, 0.12f);
                }
            }
            else if (down && CanStartFuga())
            {
                fugaCharging = true;
                fugaCharge = 0f;
            }
        }

        bool CanStartFuga()
        {
            if (!Unlocked(AbilityId.Fuga))
            {
                Say("Fuga unlocks at Finger Level " + AbilityInfo.UnlockLevel[(int)AbilityId.Fuga]);
                return false;
            }

            if (Cooldown[(int)AbilityId.Fuga] > 0f || worldSlashBusy) return false;
            if (Energy < Cost(AbilityId.Fuga))
            {
                Say("Not enough cursed energy");
                return false;
            }

            return true;
        }

        void ReleaseFuga(float charge01)
        {
            // Other techniques can be cast while Fuga is charging, so the resource and cooldown
            // must be checked again when the player releases the charge.
            if (!CanStartFuga())
            {
                CancelFugaCharge();
                return;
            }

            fugaCharging = false;
            fugaCharge = 0f;
            Spend(AbilityId.Fuga, Cost(AbilityId.Fuga));

            Targeting.Refresh(true);
            float face = GameBridge.Face;
            Vector2 start = GameBridge.HeroPos + new Vector2(0.9f * face, 0.35f);
            var arrow = new Arrow
            {
                Pos = start,
                Vel = new Vector2(face * 30f, 0f),
                Ttl = 0.95f,
                Power = 1f + charge01,
            };
            arrows.Add(arrow);
            Audio?.Play(Cue.Fuga);
            Fx.Burst(start, 2.2f, Fx.Ember, 0.2f);
        }

        void TickArrows(float dt)
        {
            if (arrows.Count > 0) Targeting.Refresh(true);

            for (int i = arrows.Count - 1; i >= 0; i--)
            {
                Arrow a = arrows[i];
                Vector2 prev = a.Pos;
                a.Pos += a.Vel * dt;
                a.Ttl -= dt;

                // trail
                a.Trail -= dt;
                float size = 0.9f + 0.5f * a.Power;
                Fx.Spawn(Fx.Glow, a.Pos, 0f, new Vector2(size, size), new Vector2(size * 0.4f, size * 0.4f), Fx.Ember, 0.16f);
                if (a.Trail <= 0f)
                {
                    a.Trail = 0.04f;
                    float ang = Mathf.Atan2(a.Vel.y, a.Vel.x) * Mathf.Rad2Deg;
                    Fx.SlashLine(a.Pos, ang + 180f, 2.2f, 0.12f, Fx.Crimson, 0.18f);
                }

                // wall?
                int mask = GameBridge.TerrainMask;
                if (mask != 0)
                {
                    RaycastHit2D hit = Physics2D.Linecast(prev, a.Pos, mask);
                    if (hit.collider != null)
                    {
                        ExplodeArrow(hit.point, a.Power, null);
                        arrows.RemoveAt(i);
                        continue;
                    }
                }

                // enemy?
                HealthManager direct = null;
                Vector2 impact = a.Pos;
                List<Target> list = Targeting.List;
                for (int k = 0; k < list.Count; k++)
                {
                    Target t = list[k];
                    if (t.Hm == null || t.Hm.isDead) continue;
                    Vector2 c = ClosestOnSegment(prev, a.Pos, t.Pos);
                    float reach = t.Radius + 0.45f;
                    if ((c - t.Pos).sqrMagnitude <= reach * reach)
                    {
                        direct = t.Hm;
                        impact = c;
                        break;
                    }
                }

                if (direct != null || a.Ttl <= 0f)
                {
                    ExplodeArrow(impact, a.Power, direct);
                    arrows.RemoveAt(i);
                }
            }
        }

        void ExplodeArrow(Vector2 p, float power, HealthManager direct)
        {
            Targeting.Refresh(true);
            float radius = cfg.FugaRadius.Value * (0.8f + 0.35f * power);
            int baseDmg = ScaledDamage(AbilityId.Fuga);
            int burnDmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * 0.12f));

            List<Target> list = Targeting.List;
            for (int i = 0; i < list.Count; i++)
            {
                Target t = list[i];
                if (t.Hm == null || t.Hm.isDead) continue;
                bool isDirect = t.Hm == direct;
                float reach = radius + t.Radius;
                if (!isDirect && (t.Pos - p).sqrMagnitude > reach * reach) continue;

                int dmg = isDirect
                    ? Mathf.RoundToInt(baseDmg * power)
                    : Mathf.Max(1, Mathf.RoundToInt(baseDmg * 0.45f * power));
                float ang = Mathf.Atan2(t.Pos.y - p.y, t.Pos.x - p.x) * Mathf.Rad2Deg;
                if (Damage.Deal(t.Hm, dmg, ang))
                {
                    GainEnergyOnHit();
                    AddBurn(t.Hm, burnDmg);
                }
            }

            Audio?.Play(Cue.FugaBlast);
            Fx.Burst(p, radius * 1.6f, Fx.Ember, 0.35f);
            Fx.Burst(p, radius * 0.9f, Fx.Bone, 0.2f);
            Fx.RingPulse(p, radius, Fx.Crimson, 0.45f);
            Fx.Embers(p, 16, 9f, Fx.Ember);
        }

        void AddBurn(HealthManager hm, int dmg)
        {
            for (int i = 0; i < burns.Count; i++)
            {
                if (burns[i].Hm != hm) continue;
                Burn b = burns[i];
                b.Left = 3f;
                b.Dmg = Mathf.Max(b.Dmg, dmg);
                burns[i] = b;
                return;
            }

            if (burns.Count < 40) burns.Add(new Burn { Hm = hm, Left = 3f, Tick = 0.5f, Dmg = dmg });
        }

        void TickBurns(float dt)
        {
            for (int i = burns.Count - 1; i >= 0; i--)
            {
                Burn b = burns[i];
                if (b.Hm == null || b.Hm.isDead)
                {
                    burns.RemoveAt(i);
                    continue;
                }

                b.Left -= dt;
                b.Tick -= dt;
                if (b.Tick <= 0f)
                {
                    b.Tick += 0.5f;
                    if (Damage.Deal(b.Hm, b.Dmg, 0f)) Fx.Burst(b.Hm.transform.position, 1.0f, Fx.Ember, 0.25f);
                }

                if (b.Left <= 0f) burns.RemoveAt(i);
                else burns[i] = b;
            }
        }
    }
}
