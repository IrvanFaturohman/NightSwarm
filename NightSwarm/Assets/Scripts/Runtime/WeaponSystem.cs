using System.Collections.Generic;
using UnityEngine;

namespace NightSwarm
{
    /// <summary>
    /// Semua senjata otomatis. Level tiap senjata dibaca dari RunState.
    ///   Pedang   : tebasan busur 140 derajat ke arah hadap (lv5: depan + belakang)
    ///   Panah    : proyektil ke musuh terdekat, menembus (lv3/lv5: +1 anak panah)
    ///   Petir    : menyambar (2 + lv) musuh acak di layar
    ///   Aura Duri: damage terus-menerus di sekitar pemain
    /// </summary>
    public class WeaponSystem : MonoBehaviour
    {
        class Arrow { public Transform tr; public Vector2 pos, vel; public float life, dmg; public int pierce; public HashSet<Enemy> hit = new HashSet<Enemy>(); }
        class Fx { public SpriteRenderer sr; public LineRenderer lr; public float life, max; }

        readonly List<Enemy> hits = new List<Enemy>(64);
        readonly List<Arrow> arrows = new List<Arrow>();
        readonly Stack<Arrow> arrowPool = new Stack<Arrow>();
        readonly List<Fx> fx = new List<Fx>();
        readonly Dictionary<WeaponId, float> timers = new Dictionary<WeaponId, float>();
        SpriteRenderer thorns;
        float thornAngle;

        public void ResetAll()
        {
            foreach (var a in arrows) { a.tr.gameObject.SetActive(false); arrowPool.Push(a); }
            arrows.Clear();
            foreach (var f in fx) Destroy(f.sr ? f.sr.gameObject : f.lr.gameObject);
            fx.Clear();
            timers.Clear();
            if (thorns) thorns.gameObject.SetActive(false);
        }

        float Cd(WeaponId w) => GameData.WeaponCooldown(w) * RunState.Current.CooldownMult;
        float Dmg(WeaponId w, int lv) => GameData.LevelDamage(w, lv) * RunState.Current.DamageMult;

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Night || gm.Paused || gm.Player == null || gm.Player.Dead || gm.Ending) return;
            float dt = Time.deltaTime;
            var rs = RunState.Current;
            var player = gm.Player;

            foreach (WeaponId w in System.Enum.GetValues(typeof(WeaponId)))
            {
                int lv = rs.Weapon(w);
                if (lv <= 0 || w == WeaponId.Thorns) continue;
                timers.TryGetValue(w, out float t);
                t -= dt;
                if (t <= 0f)
                {
                    bool fired = Fire(w, lv, player);
                    t = fired ? Cd(w) : 0.1f;
                }
                timers[w] = t;
            }

            UpdateThorns(dt, rs.Weapon(WeaponId.Thorns), player);
            UpdateArrows(dt);
            UpdateFx(dt);
        }

        bool Fire(WeaponId w, int lv, PlayerController p)
        {
            switch (w)
            {
                case WeaponId.Sword:
                {
                    // arah tebas: ke musuh terdekat dalam jangkauan, kalau tidak ada -> arah gerak
                    var t = SpatialGrid.Nearest(p.Pos, 2.6f);
                    Vector2 dir = t != null ? (t.Pos - p.Pos).normalized : p.Facing;
                    Slash(p, dir, lv);
                    if (lv >= 5) Slash(p, -dir, lv);
                    AudioManager.I.Play("NS_SFX_Swing", 0.55f);
                    return true;
                }

                case WeaponId.Arrow:
                {
                    var target = SpatialGrid.Nearest(p.Pos, 10f);
                    if (target == null) return false;
                    Vector2 dir = (target.Pos - p.Pos).normalized;
                    int count = 1 + (lv >= 3 ? 1 : 0) + (lv >= 5 ? 1 : 0);
                    int pierce = 1 + (lv >= 2 ? 1 : 0) + (lv >= 4 ? 1 : 0);
                    for (int i = 0; i < count; i++)
                    {
                        float spread = (i - (count - 1) / 2f) * 10f;
                        ShootArrow(p.Pos, Quaternion.Euler(0, 0, spread) * dir, Dmg(w, lv), pierce);
                    }
                    AudioManager.I.Play("NS_SFX_Arrow", 0.5f, 0.1f, 0.05f);
                    return true;
                }

                case WeaponId.Lightning:
                {
                    var list = EnemyManager.I.Active;
                    if (list.Count == 0) return false;
                    int strikes = 2 + lv;
                    float dmg = Dmg(w, lv);
                    for (int i = 0; i < strikes; i++)
                    {
                        Enemy e = null;
                        for (int tries = 0; tries < 6 && e == null; tries++)
                        {
                            var c = list[Random.Range(0, list.Count)];
                            if (c.Alive && (c.Pos - p.Pos).sqrMagnitude < 9.5f * 9.5f) e = c;
                        }
                        if (e == null) continue;
                        Bolt(e.Pos);
                        e.TakeDamage(dmg, Vector2.zero, 0f, true);
                    }
                    AudioManager.I.Play("NS_SFX_Lightning", 0.55f, 0.1f, 0.1f);
                    GameManager.I.Cam.Shake(0.08f, 0.1f);
                    GameManager.I.World.LightningFlash();
                    return true;
                }
            }
            return false;
        }

        void Slash(PlayerController p, Vector2 dir, int lv)
        {
            float range = 1.9f * (1f + 0.1f * (lv - 1));
            float dmg = Dmg(WeaponId.Sword, lv);
            Vector2 center = p.Pos;
            SpatialGrid.Query(center, range, hits);
            for (int i = 0; i < hits.Count; i++)
            {
                var e = hits[i];
                Vector2 d = e.Pos - center;
                if (d.sqrMagnitude > 0.04f && Vector2.Angle(dir, d) > 75f) continue;
                e.TakeDamage(dmg, d.normalized, 7f);
            }
            // visual bulan sabit
            var sr = Art.NewSprite("Slash", Art.Slash, transform, 3, 25500);
            sr.color = new Color(0.6f, 0.85f, 1f, 0.75f);
            sr.transform.position = center + dir * 0.2f;
            sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            sr.transform.localScale = Vector3.one * range * 0.85f;
            fx.Add(new Fx { sr = sr, life = 0.16f, max = 0.16f });
        }

        void ShootArrow(Vector2 from, Vector2 dir, float dmg, int pierce)
        {
            Arrow a;
            if (arrowPool.Count > 0) a = arrowPool.Pop();
            else
            {
                a = new Arrow();
                var sr = Art.NewSprite("Arrow", Art.Get("FX/arrow"), transform, 1, 25000);
                a.tr = sr.transform;
            }
            a.tr.gameObject.SetActive(true);
            a.pos = from;
            a.vel = dir.normalized * 13f;
            a.life = 1.2f;
            a.dmg = dmg;
            a.pierce = pierce;
            a.hit.Clear();
            a.tr.position = from;
            a.tr.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            arrows.Add(a);
        }

        void UpdateArrows(float dt)
        {
            for (int i = arrows.Count - 1; i >= 0; i--)
            {
                var a = arrows[i];
                a.life -= dt;
                a.pos += a.vel * dt;
                a.tr.position = a.pos;
                if (a.life > 0f)
                {
                    SpatialGrid.Query(a.pos, 0.15f, hits);
                    for (int h = 0; h < hits.Count && a.pierce > 0; h++)
                    {
                        var e = hits[h];
                        if (a.hit.Contains(e)) continue;
                        a.hit.Add(e);
                        e.TakeDamage(a.dmg, a.vel.normalized, 4f);
                        a.pierce--;
                    }
                }
                if (a.life <= 0f || a.pierce <= 0)
                {
                    a.tr.gameObject.SetActive(false);
                    arrowPool.Push(a);
                    arrows.RemoveAt(i);
                }
            }
        }

        void Bolt(Vector2 target)
        {
            var go = new GameObject("Bolt");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Art.Additive;
            lr.useWorldSpace = true;
            lr.widthMultiplier = 0.14f;
            lr.sortingOrder = 25600;
            lr.startColor = new Color(1f, 1f, 0.75f);
            lr.endColor = new Color(0.55f, 0.8f, 1f);
            const int n = 9;
            lr.positionCount = n;
            Vector2 top = target + new Vector2(Random.Range(-1.2f, 1.2f), 7.5f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                Vector2 p = Vector2.Lerp(top, target, t);
                if (i > 0 && i < n - 1) p += new Vector2(Random.Range(-0.35f, 0.35f), 0f);
                lr.SetPosition(i, p);
            }
            fx.Add(new Fx { lr = lr, life = 0.18f, max = 0.18f });
            var boom = Art.NewSprite("BoltGlow", Art.Glow, transform, 3, 25550);
            boom.transform.position = target;
            boom.transform.localScale = Vector3.one * 1.6f;
            boom.color = new Color(1f, 1f, 0.7f, 0.9f);
            fx.Add(new Fx { sr = boom, life = 0.22f, max = 0.22f });
        }

        void UpdateThorns(float dt, int lv, PlayerController p)
        {
            if (lv <= 0) { if (thorns) thorns.gameObject.SetActive(false); return; }
            float radius = 1.4f + 0.25f * (lv - 1);
            if (!thorns) thorns = Art.NewSprite("ThornAura", Art.ThornRing, transform, 1, -29000);
            thorns.gameObject.SetActive(true);
            thornAngle += dt * 60f;
            thorns.transform.position = p.Pos;
            thorns.transform.rotation = Quaternion.Euler(0, 0, thornAngle);
            thorns.transform.localScale = Vector3.one * radius;   // sprite 96px/48ppu = 2 unit -> diameter 2*radius
            timers.TryGetValue(WeaponId.Thorns, out float t);
            t -= dt;
            if (t <= 0f)
            {
                t = Cd(WeaponId.Thorns);
                SpatialGrid.Query(p.Pos, radius, hits);
                float dmg = Dmg(WeaponId.Thorns, lv);
                for (int i = 0; i < hits.Count; i++) hits[i].TakeDamage(dmg, (hits[i].Pos - p.Pos).normalized, 1.5f);
            }
            timers[WeaponId.Thorns] = t;
        }

        void UpdateFx(float dt)
        {
            for (int i = fx.Count - 1; i >= 0; i--)
            {
                var f = fx[i];
                f.life -= dt;
                float a = Mathf.Clamp01(f.life / f.max);
                if (f.sr)
                {
                    var c = f.sr.color; c.a = a; f.sr.color = c;
                    if (f.sr.name == "Slash") f.sr.transform.localScale *= 1f + dt * 1.2f;
                }
                if (f.lr) f.lr.widthMultiplier = 0.14f * a;
                if (f.life <= 0f)
                {
                    Destroy(f.sr ? f.sr.gameObject : f.lr.gameObject);
                    fx.RemoveAt(i);
                }
            }
        }
    }
}
