using System.Collections.Generic;
using UnityEngine;

namespace NightSwarm
{
    /// <summary>
    /// Kristal XP. Unlit + glow supaya selalu terlihat di arena gelap (GDD: XP biru terang #4CC9F0).
    /// Saat pemain masuk radius ambil, gem terbang ke pemain dengan percepatan.
    /// </summary>
    public class XPGem : MonoBehaviour
    {
        static readonly List<XPGem> active = new List<XPGem>(256);
        static readonly Stack<XPGem> pool = new Stack<XPGem>();
        static Transform root;

        int value;
        bool flying;
        float speed, t;
        Transform visual;

        public static void SetRoot(Transform r) { root = r; }

        public static void Spawn(Vector2 pos, int value)
        {
            if (value <= 0 || root == null) return;
            XPGem g;
            if (pool.Count > 0) g = pool.Pop();
            else
            {
                var go = new GameObject("XPGem");
                go.transform.SetParent(root, false);
                g = go.AddComponent<XPGem>();
                var glow = Art.NewSprite("Glow", Art.Glow, go.transform, 3, -30001);
                glow.color = new Color(0.3f, 0.79f, 0.94f, 0.55f);
                glow.transform.localScale = Vector3.one * 0.9f;
                var sr = Art.NewSprite("Gem", Art.Get("FX/xp_gem"), go.transform, 1, -30000);
                g.visual = sr.transform;
            }
            g.value = value;
            g.flying = false;
            g.speed = 0f;
            g.t = Random.value * 6f;
            g.transform.position = pos + Random.insideUnitCircle * 0.25f;
            g.visual.localScale = value >= 3 ? Vector3.one * 1.35f : Vector3.one;
            g.gameObject.SetActive(true);
            active.Add(g);
        }

        public static Vector2? Nearest(Vector2 p, float max)
        {
            XPGem best = null; float bd = max * max;
            foreach (var g in active)
            {
                float d = ((Vector2)g.transform.position - p).sqrMagnitude;
                if (d < bd) { bd = d; best = g; }
            }
            return best ? (Vector2?)best.transform.position : null;
        }

        public static void ClearAll()
        {
            foreach (var g in active) { g.gameObject.SetActive(false); pool.Push(g); }
            active.Clear();
        }

        /// <summary>Tarik semua gem ke pemain (dipakai saat fajar / bos kalah).</summary>
        public static void VacuumAll() { foreach (var g in active) g.flying = true; }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.Paused || gm.Player == null) return;
            float dt = Time.deltaTime;
            t += dt;
            Vector2 p = transform.position;
            Vector2 pp = gm.Player.Pos;
            float d = Vector2.Distance(p, pp);
            if (!flying && d < GameData.PickupRadius * RunState.Current.MagnetMult) flying = true;
            if (flying)
            {
                speed += 28f * dt;
                p = Vector2.MoveTowards(p, pp, speed * dt);
                transform.position = p;
                if (Vector2.Distance(p, pp) < 0.25f)
                {
                    active.Remove(this);
                    gameObject.SetActive(false);
                    pool.Push(this);
                    AudioManager.I.PlayPickup();
                    gm.Levels.AddXp(value);
                }
            }
            else visual.localPosition = new Vector3(0, Mathf.Sin(t * 3f) * 0.06f, 0);
        }
    }
}
