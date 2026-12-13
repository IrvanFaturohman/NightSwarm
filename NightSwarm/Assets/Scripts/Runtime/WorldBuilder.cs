using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NightSwarm
{
    /// <summary>
    /// Membangun arena: tanah tile yang mengikuti pemain (arena tanpa batas), dekorasi per-chunk
    /// (pohon, batu, nisan, jamur) yang dibuat deterministik dari koordinat chunk, api unggun kemah,
    /// dan pencahayaan malam (global light ungu + kilat petir + fajar).
    /// </summary>
    public class WorldBuilder : MonoBehaviour
    {
        const float ChunkSize = 12f;
        static readonly string[] PropNames = { "Props/pine", "Props/pine", "Props/dead_oak", "Props/boulder", "Props/mushrooms", "Props/gravestone", "Props/thorn_bush", "Props/mushrooms" };

        SpriteRenderer ground;
        Light2D global, fireLight;
        readonly Dictionary<Vector2Int, List<GameObject>> chunks = new Dictionary<Vector2Int, List<GameObject>>();
        readonly Stack<SpriteRenderer> propPool = new Stack<SpriteRenderer>();
        Transform root;
        bool infinite;
        float flash, dawn, bossTint;
        SpriteRenderer fire;
        float fireT;

        public static readonly Color NightColor = new Color(0.55f, 0.52f, 0.85f);
        public static readonly Color DawnColor = new Color(1f, 0.82f, 0.68f);
        const float NightIntensity = 0.42f;

        public void Init()
        {
            var gl = new GameObject("GlobalLight2D");
            gl.transform.SetParent(transform, false);
            global = gl.AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            global.color = NightColor;
            global.intensity = NightIntensity;
        }

        public void Clear()
        {
            if (root) Destroy(root.gameObject);
            chunks.Clear();
            propPool.Clear();
            fireLight = null; fire = null;
            flash = dawn = bossTint = 0f;
        }

        public void Build(bool night)
        {
            Clear();
            root = new GameObject("WorldRoot").transform;
            root.SetParent(transform, false);
            infinite = night;

            ground = Art.NewSprite("Ground", Art.Get("Tiles/ground"), root, 0, -32000);
            ground.drawMode = SpriteDrawMode.Tiled;
            ground.size = new Vector2(48f, 32f);

            if (!night) BuildCamp();
            else UpdateChunks(Vector2.zero);
        }

        void BuildCamp()
        {
            // api unggun di tengah + cahaya oranye berkedip
            fire = Art.NewSprite("Campfire", Art.Get("FX/campfire"), root, 1, 0);
            fire.transform.position = new Vector3(0f, 0f, 0f);
            var glow = Art.NewSprite("FireGlow", Art.Glow, root, 3, -100);
            glow.transform.position = new Vector3(0, -0.2f, 0);
            glow.transform.localScale = new Vector3(3.2f, 2f, 1f);
            glow.color = new Color(1f, 0.42f, 0.12f, 0.22f);
            var lg = new GameObject("FireLight");
            lg.transform.SetParent(root, false);
            lg.transform.position = new Vector3(0f, 0.2f, 0f);
            fireLight = lg.AddComponent<Light2D>();
            fireLight.lightType = Light2D.LightType.Point;
            fireLight.color = new Color(1f, 0.6f, 0.3f);
            fireLight.intensity = 1.4f;
            fireLight.pointLightInnerRadius = 1f;
            fireLight.pointLightOuterRadius = 6.5f;
            global.intensity = 0.24f;

            // peti tua di samping nenek (hiasan)
            var chest = Art.NewSprite("Chest", Art.Get("FX/chest"), root, 0, 0);
            chest.transform.position = new Vector3(4.7f, 1.9f, 0);
            chest.sortingOrder = -(int)(1.9f * 20f);

            // lingkaran pohon & batu mengelilingi kemah
            var rng = new System.Random(7);
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2f;
                float r = 8.6f + (float)rng.NextDouble() * 2.5f;
                var p = new Vector2(Mathf.Cos(a) * r * 1.3f, Mathf.Sin(a) * r * 0.85f);
                PlaceProp(PropNames[rng.Next(0, 3)], p, root);
            }
            for (int i = 0; i < 6; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (4f + (float)rng.NextDouble() * 2.5f);
                if (p.x > 0.5f && p.x < 6f && p.y > -1.5f && p.y < 3.5f) continue; // jangan menutupi nenek
                PlaceProp(PropNames[4 + rng.Next(0, 4)], p, root);
            }
        }

        SpriteRenderer PlaceProp(string sprite, Vector2 pos, Transform parent)
        {
            var sr = propPool.Count > 0 ? propPool.Pop() : Art.NewSprite("Prop", null, parent, 0, 0);
            sr.transform.SetParent(parent, false);
            sr.gameObject.SetActive(true);
            sr.sprite = Art.Get(sprite);
            // pivot di tengah: geser ke atas supaya "kaki" prop berada di pos (untuk urutan gambar)
            float h = sr.sprite ? sr.sprite.bounds.size.y : 1f;
            sr.transform.position = new Vector3(pos.x, pos.y + h * 0.5f, 0);
            sr.sortingOrder = -(int)(pos.y * 20f);
            sr.flipX = ((int)(pos.x * 7.3f + pos.y * 3.1f) & 1) == 0;
            return sr;
        }

        void UpdateChunks(Vector2 center)
        {
            var c = new Vector2Int(Mathf.FloorToInt(center.x / ChunkSize), Mathf.FloorToInt(center.y / ChunkSize));
            // hapus chunk jauh
            var remove = new List<Vector2Int>();
            foreach (var kv in chunks)
                if (Mathf.Abs(kv.Key.x - c.x) > 2 || Mathf.Abs(kv.Key.y - c.y) > 2) remove.Add(kv.Key);
            foreach (var k in remove)
            {
                foreach (var go in chunks[k]) { go.SetActive(false); propPool.Push(go.GetComponent<SpriteRenderer>()); }
                chunks.Remove(k);
            }
            // buat chunk baru (deterministik dari koordinat -> dunia konsisten saat kembali)
            for (int x = c.x - 2; x <= c.x + 2; x++)
                for (int y = c.y - 2; y <= c.y + 2; y++)
                {
                    var key = new Vector2Int(x, y);
                    if (chunks.ContainsKey(key)) continue;
                    var list = new List<GameObject>();
                    var rng = new System.Random(x * 73856093 ^ y * 19349663);
                    int n = 3 + rng.Next(0, 3);
                    for (int i = 0; i < n; i++)
                    {
                        var p = new Vector2((x + (float)rng.NextDouble()) * ChunkSize, (y + (float)rng.NextDouble()) * ChunkSize);
                        if (p.sqrMagnitude < 16f) continue; // area awal tetap kosong
                        list.Add(PlaceProp(PropNames[rng.Next(0, PropNames.Length)], p, root).gameObject);
                    }
                    chunks[key] = list;
                }
        }

        public void LightningFlash() { flash = 1f; }
        public void SetBossTint(bool on) { bossTint = on ? 1f : 0f; }
        public void StartDawn() { dawn = 0.0001f; }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || root == null) return;
            if (gm.Player != null)
            {
                Vector2 pp = gm.Player.Pos;
                // tanah mengikuti pemain, di-snap ke kelipatan ukuran tile (4 unit) agar tidak "bergeser"
                ground.transform.position = new Vector3(Mathf.Round(pp.x / 4f) * 4f, Mathf.Round(pp.y / 4f) * 4f, 0);
                if (infinite) UpdateChunks(pp);
            }

            float dt = Time.deltaTime;
            if (gm.Paused) return;
            fireT += dt;
            if (fireLight) fireLight.intensity = 1.25f + Mathf.Sin(fireT * 11f) * 0.12f + Mathf.Sin(fireT * 27f) * 0.08f;
            if (fire) fire.transform.localScale = new Vector3(1f, 1f + Mathf.Sin(fireT * 13f) * 0.05f, 1f);

            if (!infinite) return;
            flash = Mathf.Max(0f, flash - dt * 6f);
            if (dawn > 0f) dawn = Mathf.Min(1f, dawn + dt / 2.5f);
            Color baseCol = Color.Lerp(NightColor, new Color(0.8f, 0.45f, 0.55f), bossTint * 0.6f);
            global.color = Color.Lerp(Color.Lerp(baseCol, Color.white, flash * 0.6f), DawnColor, dawn);
            global.intensity = Mathf.Lerp(NightIntensity + flash * 0.5f, 1.15f, dawn);
        }
    }
}
