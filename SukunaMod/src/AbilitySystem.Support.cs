using UnityEngine;

namespace SukunaMod
{
    internal sealed partial class AbilitySystem
    {
        // ================================================================== MALEVOLENT SHRINE (domain)
        // A huge zone around Hornet where everything inside is carved up continuously.
        // While it is open Dismantle / Cleave / Spiderweb are free.
        public bool ShrineActive { get; private set; }
        public float ShrineLeft { get; private set; }
        float shrineTick, shrineRing;

        bool DoShrine()
        {
            if (ShrineActive) return false;
            ShrineActive = true;
            ShrineLeft = cfg.ShrineDuration.Value;
            shrineTick = 0f;
            shrineRing = 0f;
            Vector2 c = GameBridge.HeroPos;
            Fx.RingPulse(c, cfg.ShrineRadius.Value, Fx.DeepRed, 0.7f);
            Fx.Burst(c, cfg.ShrineRadius.Value * 0.8f, Fx.DeepRed, 0.5f);
            Hud?.SetFlash(Fx.DeepRed, 0.45f);
            Say("Domain Expansion: Malevolent Shrine");
            Audio?.Play(Cue.DomainOpen);
            Timers.After(1.2f, () => { if (ShrineActive) Audio?.StartLoop(Cue.DomainLoop); });
            return true;
        }

        void TickShrine(float dt)
        {
            if (!ShrineActive) return;
            ShrineLeft -= dt;
            shrineTick -= dt;
            shrineRing -= dt;
            Vector2 c = GameBridge.HeroPos + new Vector2(0f, 0.2f);
            float radius = cfg.ShrineRadius.Value;

            if (shrineRing <= 0f)
            {
                shrineRing = 0.7f;
                Fx.RingPulse(c, radius, Fx.Crimson, 0.7f);
            }

            if (shrineTick <= 0f)
            {
                shrineTick = 0.12f;
                Targeting.Refresh(false);
                int dmg = ScaledDamage(AbilityId.Shrine);
                HitCircle(c, radius, dmg);

                int cuts = Fx.N(3);
                for (int i = 0; i < cuts; i++)
                {
                    float r = radius * Mathf.Sqrt(Random.value) * 0.9f;
                    float a = Random.value * Mathf.PI * 2f;
                    Vector2 p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    float ang = Random.Range(0f, 180f);
                    Fx.SlashLine(p, ang, Random.Range(3f, 6f), 0.07f, Fx.Crimson, 0.2f);
                }
            }

            if (ShrineLeft <= 0f) EndShrine(true);
        }

        void EndShrine(bool withFx)
        {
            if (!ShrineActive) return;
            ShrineActive = false;
            ShrineLeft = 0f;
            Audio?.StopLoop();
            if (withFx)
            {
                Audio?.Play(Cue.DomainClose);
                if (GameBridge.HeroExists) Fx.RingPulse(GameBridge.HeroPos, cfg.ShrineRadius.Value, Fx.Bone, 0.4f);
            }
        }

        // ================================================================== CURSED ENERGY SURGE
        public bool SurgeActive { get; private set; }
        public float SurgeLeft { get; private set; }
        float surgeFx;

        bool DoSurge()
        {
            if (SurgeActive) return false;
            SurgeActive = true;
            SurgeLeft = cfg.SurgeDuration.Value;
            Vector2 p = GameBridge.HeroPos;
            Fx.RingPulse(p, 3f, Fx.Crimson, 0.35f);
            Fx.Burst(p, 3.5f, Fx.Crimson, 0.3f);
            Say("Cursed Energy Surge");
            Audio?.Play(Cue.Surge);
            return true;
        }

        void TickSurge(float dt)
        {
            if (!SurgeActive) return;
            SurgeLeft -= dt;
            surgeFx -= dt;
            if (surgeFx <= 0f)
            {
                surgeFx = 0.18f;
                Vector2 p = GameBridge.HeroPos + new Vector2(0f, 0.1f);
                Fx.Spawn(Fx.Glow, p, 0f, new Vector2(1.6f, 1.9f), new Vector2(2.4f, 2.8f), new Color(Fx.Crimson.r, Fx.Crimson.g, Fx.Crimson.b, 0.55f), 0.4f);
            }

            if (SurgeLeft <= 0f)
            {
                SurgeActive = false;
                SurgeLeft = 0f;
            }
        }

        // ================================================================== REVERSE CURSED TECHNIQUE
        bool DoReverse()
        {
            if (GameBridge.IsFullHealth())
            {
                Say("Already at full health");
                return false;
            }

            int masks = Mathf.Max(1, Mathf.RoundToInt(cfg.Damage[(int)AbilityId.Reverse].Value));
            if (!GameBridge.Heal(masks)) return false;

            Audio?.Play(Cue.Reverse);
            Vector2 p = GameBridge.HeroPos;
            Fx.Burst(p, 3.2f, Fx.Gold, 0.4f);
            Fx.RingPulse(p, 2.4f, Fx.Gold, 0.4f);
            int n = Fx.N(5);
            for (int i = 0; i < n; i++)
            {
                Vector2 o = p + new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(-0.6f, 0.2f));
                Fx.Spawn(Fx.Glow, o, 0f, new Vector2(0.5f, 0.5f), new Vector2(0.15f, 0.15f), Fx.Gold, 0.6f, new Vector2(0f, Random.Range(2f, 3.5f)));
            }

            return true;
        }
    }
}
