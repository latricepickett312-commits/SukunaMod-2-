using System.Collections.Generic;
using UnityEngine;

namespace SukunaMod
{
    /// <summary>
    /// Visual effects with zero art files: every sprite is drawn by code at start-up, and every effect object is pooled
    /// so nothing is allocated while you play (kind to the Steam Deck's battery and frame pacing).
    /// </summary>
    internal static class Fx
    {
        public static Sprite Streak;   // thin tapered line, 4 world units long, pivot at its left end
        public static Sprite Crescent; // slash arc, 4 units across, bulge on the left
        public static Sprite Glow;     // soft round glow, 2 units across
        public static Sprite Ring;     // thin ring, 4 units across

        public static readonly Color Crimson = new Color(0.90f, 0.10f, 0.16f, 1f);
        public static readonly Color DeepRed = new Color(0.55f, 0.02f, 0.08f, 1f);
        public static readonly Color Bone = new Color(1.00f, 0.96f, 0.92f, 1f);
        public static readonly Color Ember = new Color(1.00f, 0.52f, 0.12f, 1f);
        public static readonly Color Gold = new Color(1.00f, 0.86f, 0.38f, 1f);

        /// <summary>0.25 - 1. Scales how many effect objects abilities spawn. Lowered automatically when the framerate dips.</summary>
        public static float Budget = 1f;

        const int MaxActive = 220;

        sealed class Item
        {
            public GameObject Go;
            public Transform Tf;
            public SpriteRenderer Sr;
            public float Age, Life, Spin;
            public Vector3 S0, S1, Vel;
            public Color C0;
        }

        static readonly List<Item> active = new List<Item>(256);
        static readonly Stack<Item> pool = new Stack<Item>(256);
        static GameObject root;
        static int sortingLayerId;
        static int sortingOrder = 300;
        static int layer;
        static float z;

        public static int ActiveCount => active.Count;

        /// <summary>How many effect objects to spawn when an ability "wants" n of them.</summary>
        public static int N(int wanted) => Mathf.Max(1, Mathf.RoundToInt(wanted * Budget));

        public static void Init()
        {
            Streak = MakeSprite(256, 16, new Vector2(0f, 0.5f), (u, v) =>
            {
                float taper = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
                return Mathf.Pow(1f - Mathf.Abs(v), 2.2f) * Mathf.Pow(taper, 0.55f);
            });

            Crescent = MakeSprite(256, 256, new Vector2(0.5f, 0.5f), (u, v) =>
            {
                // u,v in 0..1 / -1..1 -> convert to pixel space
                float px = u * 256f, py = (v * 0.5f + 0.5f) * 256f;
                float d1 = Mathf.Sqrt((px - 128f) * (px - 128f) + (py - 128f) * (py - 128f));
                float d2 = Mathf.Sqrt((px - 150f) * (px - 150f) + (py - 128f) * (py - 128f));
                float outer = Mathf.Clamp01((124f - d1) / 2.5f);
                float inner = Mathf.Clamp01((d2 - 118f) / 2.5f);
                return outer * inner;
            });

            Glow = MakeSprite(128, 128, new Vector2(0.5f, 0.5f), (u, v) =>
            {
                float x = u * 2f - 1f;
                float r = Mathf.Sqrt(x * x + v * v);
                float a = Mathf.Pow(1f - Mathf.Clamp01(r), 2f);
                return Mathf.Clamp01(a * 1.35f);
            });

            Ring = MakeSprite(256, 256, new Vector2(0.5f, 0.5f), (u, v) =>
            {
                float x = u * 2f - 1f;
                float r = Mathf.Sqrt(x * x + v * v);
                return Mathf.Clamp01(1f - Mathf.Abs(r - 0.92f) / 0.07f);
            });
        }

        /// <summary>Evaluates alpha(u in 0..1, v in -1..1) for every pixel and wraps the result in a Sprite.</summary>
        static Sprite MakeSprite(int w, int h, Vector2 pivot, System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = ((y + 0.5f) / h) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    byte a = (byte)(Mathf.Clamp01(alpha(u, v)) * 255f);
                    px[y * w + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            Sprite s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, 64f);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        // ------------------------------------------------------------------ pooling

        static void EnsureRoot()
        {
            if (root != null) return;
            root = new GameObject("SukunaFx");
            UnityEngine.Object.DontDestroyOnLoad(root);
        }

        static Item Rent()
        {
            EnsureRoot();
            while (pool.Count > 0)
            {
                Item pooled = pool.Pop();
                if (pooled.Go != null) return pooled;
            }

            var go = new GameObject("fx");
            go.transform.SetParent(root.transform, false);
            var it = new Item
            {
                Go = go,
                Tf = go.transform,
                Sr = go.AddComponent<SpriteRenderer>(),
            };
            go.SetActive(false);
            return it;
        }

        /// <summary>Copies layer / sorting / depth from Hornet so effects draw on top of her.</summary>
        public static void SyncWithHero()
        {
            HeroController hc = GameBridge.Hero;
            if (hc == null) return;
            layer = hc.gameObject.layer;
            z = hc.transform.position.z;
            MeshRenderer mr = hc.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                sortingLayerId = mr.sortingLayerID;
                sortingOrder = mr.sortingOrder + 25;
            }
        }

        public static void Spawn(Sprite sprite, Vector2 pos, float rotZ, Vector2 scale0, Vector2 scale1, Color color, float life, Vector2 vel = default, float spin = 0f)
        {
            if (sprite == null || active.Count >= MaxActive) return;
            Item it = Rent();
            it.Go.layer = layer;
            it.Sr.sprite = sprite;
            it.Sr.color = color;
            it.Sr.sortingLayerID = sortingLayerId;
            it.Sr.sortingOrder = sortingOrder;
            it.Tf.position = new Vector3(pos.x, pos.y, z);
            it.Tf.rotation = Quaternion.Euler(0f, 0f, rotZ);
            it.Tf.localScale = new Vector3(scale0.x, scale0.y, 1f);
            it.S0 = new Vector3(scale0.x, scale0.y, 1f);
            it.S1 = new Vector3(scale1.x, scale1.y, 1f);
            it.C0 = color;
            it.Age = 0f;
            it.Life = Mathf.Max(0.03f, life);
            it.Vel = new Vector3(vel.x, vel.y, 0f);
            it.Spin = spin;
            it.Go.SetActive(true);
            active.Add(it);
        }

        // Convenience wrappers used by the abilities -------------------------------------------------

        /// <summary>A slash line from origin toward angleDeg: white core + coloured edge.</summary>
        public static void SlashLine(Vector2 origin, float angleDeg, float length, float thickness, Color edge, float life)
        {
            float lx = length / 4f; // Streak sprite is 4 units long at scale 1
            Spawn(Streak, origin, angleDeg, new Vector2(lx * 0.5f, thickness * 9f), new Vector2(lx, thickness * 4f), edge, life);
            Spawn(Streak, origin, angleDeg, new Vector2(lx * 0.5f, thickness * 4f), new Vector2(lx, thickness * 1.6f), Bone, life * 0.85f);
        }

        public static void Burst(Vector2 pos, float diameter, Color color, float life)
        {
            float s = diameter / 2f; // Glow sprite is 2 units across
            Spawn(Glow, pos, 0f, new Vector2(s * 0.35f, s * 0.35f), new Vector2(s, s), color, life);
        }

        public static void RingPulse(Vector2 pos, float radius, Color color, float life)
        {
            float s = radius / 2f; // Ring sprite is 4 units across => radius 2 at scale 1
            Spawn(Ring, pos, 0f, new Vector2(s * 0.25f, s * 0.25f), new Vector2(s, s), color, life);
        }

        public static void Crescent2(Vector2 pos, float travelAngleDeg, float size, Color color, float life)
        {
            float s = size / 4f; // Crescent sprite is 4 units across
            Spawn(Crescent, pos, travelAngleDeg - 180f, new Vector2(s * 0.6f, s * 0.6f), new Vector2(s, s), color, life);
        }

        public static void Embers(Vector2 pos, int count, float speed, Color color)
        {
            int n = N(count);
            for (int i = 0; i < n; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2f;
                float sp = speed * (0.4f + UnityEngine.Random.value * 0.8f);
                Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sp;
                float size = 0.25f + UnityEngine.Random.value * 0.35f;
                Spawn(Glow, pos, 0f, new Vector2(size, size), new Vector2(size * 0.2f, size * 0.2f), color, 0.35f + UnityEngine.Random.value * 0.3f, v);
            }
        }

        // ------------------------------------------------------------------ per-frame

        static void Release(int index)
        {
            Item it = active[index];
            int last = active.Count - 1;
            active[index] = active[last];
            active.RemoveAt(last);
            if (it.Go != null)
            {
                it.Go.SetActive(false);
                pool.Push(it);
            }
        }

        public static void Tick(float dt)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Item it = active[i];
                if (it.Go == null)
                {
                    int last = active.Count - 1;
                    active[i] = active[last];
                    active.RemoveAt(last);
                    continue;
                }

                it.Age += dt;
                float t = it.Age / it.Life;
                if (t >= 1f)
                {
                    Release(i);
                    continue;
                }

                float ease = 1f - (1f - t) * (1f - t);
                it.Tf.localScale = Vector3.Lerp(it.S0, it.S1, ease);
                Color c = it.C0;
                c.a *= 1f - t * t;
                it.Sr.color = c;
                if (it.Vel.x != 0f || it.Vel.y != 0f) it.Tf.position += it.Vel * dt;
                if (it.Spin != 0f) it.Tf.Rotate(0f, 0f, it.Spin * dt);
            }
        }

        public static void ClearAll()
        {
            for (int i = active.Count - 1; i >= 0; i--) Release(i);
        }

        public static void Shutdown()
        {
            ClearAll();
            if (root != null) UnityEngine.Object.Destroy(root);
            root = null;
            pool.Clear();
        }
    }
}
