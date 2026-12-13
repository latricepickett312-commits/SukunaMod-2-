using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SukunaMod
{
    /// <summary>
    /// The ONLY place that talks to Silksong's own code. If a game update renames something,
    /// this is the one file that needs fixing. Risky members are accessed through reflection
    /// so a rename shows up as a clear log message instead of a crash.
    /// </summary>
    internal static class GameBridge
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static readonly Dictionary<(Type, string), MemberInfo> memberCache = new Dictionary<(Type, string), MemberInfo>();
        static readonly HashSet<string> warned = new HashSet<string>();
        static int terrainMask = -1;

        // ------------------------------------------------------------------ hero / state

        public static HeroController Hero => HeroController.SilentInstance;
        public static bool HeroExists => HeroController.SilentInstance != null;

        public static bool FacingRight
        {
            get
            {
                try { return Hero.cState.facingRight; }
                catch (Exception e) { WarnOnce("facing", e); return true; }
            }
        }

        public static float Face => FacingRight ? 1f : -1f;

        public static Vector2 HeroPos
        {
            get
            {
                HeroController hc = Hero;
                return hc != null ? (Vector2)hc.transform.position : Vector2.zero;
            }
        }

        public static bool HeroDead
        {
            get
            {
                try { return Hero != null && Hero.cState.dead; }
                catch { return false; }
            }
        }

        /// <summary>True only while the player is really in control of Hornet in a gameplay scene.</summary>
        public static bool CanAct()
        {
            try
            {
                HeroController hc = HeroController.SilentInstance;
                if (hc == null) return false;
                GameManager gm = GameManager.SilentInstance;
                if (gm == null) return false;
                if (gm.isPaused || !gm.IsGameplayScene()) return false;
                if (Time.timeScale <= 0f) return false;
                if (hc.cState.dead || hc.cState.transitioning) return false;
                if (hc.controlReqlinquished) return false;
                PlayerData pd = PlayerData.instance;
                if (pd != null && pd.isInventoryOpen) return false;
                return true;
            }
            catch (Exception e)
            {
                WarnOnce("CanAct", e);
                return false;
            }
        }

        public static bool IsFullHealth()
        {
            try
            {
                PlayerData pd = PlayerData.instance;
                return pd != null && pd.health >= pd.maxHealth;
            }
            catch (Exception e)
            {
                WarnOnce("fullhealth", e);
                return false;
            }
        }

        public static bool Heal(int masks)
        {
            try
            {
                HeroController hc = Hero;
                if (hc == null || masks <= 0) return false;
                hc.AddHealth(masks);
                return true;
            }
            catch (Exception e)
            {
                WarnOnce("heal", e);
                return false;
            }
        }

        public static int TerrainMask
        {
            get
            {
                if (terrainMask < 0) terrainMask = LayerMask.GetMask("Terrain");
                return terrainMask;
            }
        }

        // ------------------------------------------------------------------ damage

        /// <summary>Builds a HitInstance and fills in whatever fields exist. Missing fields are logged once.</summary>
        public static HitInstance MakeHit(int damage, float directionDegrees)
        {
            object boxed = default(HitInstance);
            HeroController hc = Hero;
            TrySet(boxed, "Source", hc != null ? hc.gameObject : null);
            TrySet(boxed, "AttackType", AttackTypes.Generic);
            TrySet(boxed, "DamageDealt", damage);
            TrySet(boxed, "Multiplier", 1f);
            TrySet(boxed, "MagnitudeMultiplier", 1f);
            TrySet(boxed, "Direction", directionDegrees);
            return (HitInstance)boxed;
        }

        public static bool TryGetEnemyHp(HealthManager hm, out int hp)
        {
            return TryGet(hm, "hp", out hp);
        }

        // ------------------------------------------------------------------ reflection helpers

        static MemberInfo Find(Type t, string name)
        {
            var key = (t, name);
            if (memberCache.TryGetValue(key, out MemberInfo m)) return m;
            m = (MemberInfo)t.GetField(name, Flags) ?? t.GetProperty(name, Flags);
            memberCache[key] = m;
            return m;
        }

        public static bool HasMember(Type t, string name) => Find(t, name) != null;

        public static bool TrySet(object target, string name, object value)
        {
            if (target == null) return false;
            Type t = target.GetType();
            MemberInfo m = Find(t, name);
            if (m == null)
            {
                WarnOnce("missing:" + t.Name + "." + name, "The game has no member " + t.Name + "." + name + " (a game update may have renamed it).");
                return false;
            }

            try
            {
                if (m is FieldInfo f)
                {
                    f.SetValue(target, Coerce(value, f.FieldType));
                    return true;
                }

                if (m is PropertyInfo p && p.CanWrite)
                {
                    p.SetValue(target, Coerce(value, p.PropertyType));
                    return true;
                }
            }
            catch (Exception e)
            {
                WarnOnce("set:" + t.Name + "." + name, e);
            }

            return false;
        }

        public static bool TryGet<T>(object target, string name, out T result)
        {
            result = default;
            if (target == null) return false;
            MemberInfo m = Find(target.GetType(), name);
            if (m == null) return false;

            object raw;
            try
            {
                if (m is FieldInfo f) raw = f.GetValue(target);
                else if (m is PropertyInfo p && p.CanRead) raw = p.GetValue(target);
                else return false;
            }
            catch
            {
                return false;
            }

            if (raw is T typed)
            {
                result = typed;
                return true;
            }

            try
            {
                result = (T)Convert.ChangeType(raw, typeof(T));
                return true;
            }
            catch
            {
                return false;
            }
        }

        static object Coerce(object value, Type to)
        {
            if (value == null || to.IsInstanceOfType(value)) return value;
            if (to.IsEnum) return Enum.ToObject(to, value);
            return Convert.ChangeType(value, to);
        }

        // ------------------------------------------------------------------ logging

        public static void WarnOnce(string key, Exception e)
        {
            WarnOnce(key, e.GetType().Name + ": " + e.Message);
        }

        public static void WarnOnce(string key, string message)
        {
            if (!warned.Add(key)) return;
            SukunaPlugin.Log?.LogWarning("[" + key + "] " + message);
        }
    }

    internal static class Damage
    {
        public static int Applied;

        /// <summary>Hurts one enemy. Returns true if the hit went through.</summary>
        public static bool Deal(HealthManager hm, int amount, float directionDegrees)
        {
            if (hm == null || amount <= 0) return false;
            try
            {
                if (hm.isDead) return false;
                HitInstance hit = GameBridge.MakeHit(amount, directionDegrees);
                hm.TakeDamage(hit);
                Applied++;
                return true;
            }
            catch (Exception e)
            {
                GameBridge.WarnOnce("damage", e);
                return false;
            }
        }
    }

    internal struct Target
    {
        public HealthManager Hm;
        public Vector2 Pos;
        public float Radius;
    }

    /// <summary>Cached list of living enemies near Hornet. Refreshed on demand, at most 5 times a second.</summary>
    internal static class Targeting
    {
        public const float MaxRange = 45f;
        public static readonly List<Target> List = new List<Target>(128);
        static float lastRefresh = -10f;

        public static void Invalidate()
        {
            List.Clear();
            lastRefresh = -10f;
        }

        public static void Refresh(bool force)
        {
            float now = Time.unscaledTime;
            if (!force && now - lastRefresh < 0.2f) return;
            lastRefresh = now;
            List.Clear();

            HeroController hc = GameBridge.Hero;
            if (hc == null) return;
            Vector2 hp = hc.transform.position;
            float maxSqr = MaxRange * MaxRange;

            HealthManager[] all = UnityEngine.Object.FindObjectsByType<HealthManager>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                HealthManager hm = all[i];
                if (hm == null) continue;
                try
                {
                    if (hm.isDead) continue;
                    GameObject go = hm.gameObject;
                    if (!go.activeInHierarchy) continue;

                    Vector2 pos;
                    float radius;
                    if (hm.TryGetComponent(out Collider2D col) && col.enabled)
                    {
                        Bounds b = col.bounds;
                        pos = b.center;
                        radius = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.y), 0.5f, 6f);
                    }
                    else
                    {
                        pos = go.transform.position;
                        radius = 1f;
                    }

                    if ((pos - hp).sqrMagnitude > maxSqr) continue;
                    List.Add(new Target { Hm = hm, Pos = pos, Radius = radius });
                }
                catch (Exception e)
                {
                    GameBridge.WarnOnce("targeting", e);
                }
            }
        }
    }

    /// <summary>Tiny "do this in X seconds" scheduler (driven by game time, so it freezes on pause).</summary>
    internal static class Timers
    {
        struct Entry
        {
            public float Left;
            public Action Act;
        }

        static readonly List<Entry> list = new List<Entry>(16);

        public static void After(float seconds, Action act)
        {
            list.Add(new Entry { Left = seconds, Act = act });
        }

        public static void Clear() => list.Clear();

        public static void Tick(float dt)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (i >= list.Count) continue;
                Entry e = list[i];
                e.Left -= dt;
                if (e.Left <= 0f)
                {
                    list.RemoveAt(i);
                    try { e.Act(); }
                    catch (Exception ex) { GameBridge.WarnOnce("timer", ex); }
                }
                else
                {
                    list[i] = e;
                }
            }
        }
    }
}
