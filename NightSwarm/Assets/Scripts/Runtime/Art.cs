using System.Collections.Generic;
using UnityEngine;

namespace NightSwarm
{
    /// <summary>
    /// Cache untuk sprite/material/font dari Resources + beberapa sprite prosedural
    /// (efek tebasan, lingkaran peringatan, cincin duri) yang lebih mudah dibuat lewat kode.
    /// </summary>
    public static class Art
    {
        public const float PPU = 32f;

        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static Material lit, unlit, flash, additive;
        static Font body, title;
        static Sprite pixel, circle, ring, slash, thornRing, glow;

        public static Sprite Get(string path)
        {
            if (sprites.TryGetValue(path, out var s)) return s;
            s = Resources.Load<Sprite>("Art/" + path);
            if (s == null) Debug.LogWarning("[Art] sprite tidak ditemukan: " + path);
            sprites[path] = s;
            return s;
        }

        public static Material Lit => lit ? lit : (lit = Resources.Load<Material>("Materials/SpriteLit"));
        public static Material Unlit => unlit ? unlit : (unlit = Resources.Load<Material>("Materials/SpriteUnlit"));
        public static Material Flash => flash ? flash : (flash = Resources.Load<Material>("Materials/SpriteFlash"));
        public static Material Additive => additive ? additive : (additive = Resources.Load<Material>("Materials/SpriteAdditive"));
        public static Font Body => body ? body : (body = Resources.Load<Font>("Fonts/VT323-Regular"));
        public static Font Title => title ? title : (title = Resources.Load<Font>("Fonts/PressStart2P-Regular"));

        public static Sprite Pixel => pixel ? pixel : (pixel = Make(4, 4, (x, y, n) => Color.white, 4));

        public static Sprite Circle => circle ? circle : (circle = Make(64, 64, (x, y, n) =>
        {
            float d = Dist(x, y, n);
            return new Color(1, 1, 1, d < 1f ? 1f : 0f);
        }, 64));

        /// <summary>Lingkaran peringatan serangan bos (tepi tebal + isi transparan).</summary>
        public static Sprite Ring => ring ? ring : (ring = Make(64, 64, (x, y, n) =>
        {
            float d = Dist(x, y, n);
            if (d > 1f) return Color.clear;
            return new Color(1, 1, 1, d > 0.86f ? 1f : 0.28f);
        }, 64));

        /// <summary>Sprite bulan sabit untuk efek tebasan pedang (menghadap ke kanan).</summary>
        public static Sprite Slash => slash ? slash : (slash = Make(64, 64, (x, y, n) =>
        {
            float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
            float d = Mathf.Sqrt(u * u + v * v);
            float ang = Mathf.Abs(Mathf.Atan2(v, u)) * Mathf.Rad2Deg;
            if (d > 1f || d < 0.62f || ang > 72f) return Color.clear;
            float edge = 1f - ang / 72f;                       // memudar di ujung busur
            float band = 1f - Mathf.Abs(d - 0.83f) / 0.21f;    // paling terang di tengah pita
            return new Color(1, 1, 1, Mathf.Clamp01(band * 1.6f) * edge);
        }, 32));

        /// <summary>Cincin duri berputar untuk senjata Aura Duri.</summary>
        public static Sprite ThornRing => thornRing ? thornRing : (thornRing = Make(96, 96, (x, y, n) =>
        {
            float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
            float d = Mathf.Sqrt(u * u + v * v);
            float a = Mathf.Atan2(v, u);
            float spikes = 0.9f + 0.09f * Mathf.Abs(Mathf.Sin(a * 9f));
            if (d > spikes || d < 0.86f) return d < 0.86f ? new Color(0.45f, 0.9f, 0.4f, 0.05f) : Color.clear;
            return new Color(0.5f, 0.85f, 0.4f, 0.55f);
        }, 48));

        /// <summary>Bulatan lembut (partikel, cahaya palsu di bawah gem).</summary>
        public static Sprite Glow => glow ? glow : (glow = Make(32, 32, (x, y, n) =>
        {
            float d = Dist(x, y, n);
            return new Color(1, 1, 1, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d));
        }, 32));

        static float Dist(int x, int y, int n)
        {
            float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
            return Mathf.Sqrt(u * u + v * v);
        }

        static Sprite Make(int w, int h, System.Func<int, int, int, Color> f, float ppu)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = f(x, y, w);
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        }

        /// <summary>Membuat GameObject bersprite. lighting: 0 = lit (kena cahaya malam), 1 = unlit, 2 = flash, 3 = additive.</summary>
        public static SpriteRenderer NewSprite(string name, Sprite sprite, Transform parent, int lighting = 0, int order = 0)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = lighting == 0 ? Lit : lighting == 1 ? Unlit : lighting == 2 ? Flash : Additive;
            sr.sortingOrder = order;
            return sr;
        }
    }
}
