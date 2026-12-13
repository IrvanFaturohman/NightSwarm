using System.Collections.Generic;
using UnityEngine;

namespace NightSwarm
{
    /// <summary>
    /// Satu musuh. Tidak punya Update sendiri: EnemyManager memanggil Tick() untuk semua musuh
    /// dalam satu loop (lebih cepat daripada 170 Update terpisah). Objek di-pool, tidak di-Destroy.
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly int BrightId = Shader.PropertyToID("_Brightness");
        static readonly int RimId = Shader.PropertyToID("_RimColor");
        static readonly List<Enemy> neighbors = new List<Enemy>(16);

        public EnemyKind kind;
        public float hp, maxHp, speed, damage, radius;
        public int xp;
        public bool Alive;
        public Vector2 Pos;
        public SlimeKingBoss boss;

        SpriteRenderer sr, shadow;
        Transform visual;
        MaterialPropertyBlock mpb;
        float flash, contactTimer, animT, wobbleSeed;
        Vector2 knock;
        float lastFlashSet = -1f;

        public SpriteRenderer Renderer => sr;

        public static Enemy Create(EnemyKind kind, Transform parent)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(parent, false);
            var e = go.AddComponent<Enemy>();
            e.kind = kind;
            var st = GameData.Enemy(kind);
            e.shadow = Art.NewSprite("Shadow", Art.Glow, go.transform, 1, -31000);
            e.shadow.color = new Color(0, 0, 0, 0.45f);
            e.shadow.transform.localScale = new Vector3(st.radius * 2.6f, st.radius * 1.1f, 1f);
            e.shadow.transform.localPosition = new Vector3(0, -st.radius * 0.55f, 0);
            e.sr = Art.NewSprite("Visual", Art.Get(st.sprite), go.transform, 2);
            e.visual = e.sr.transform;
            e.mpb = new MaterialPropertyBlock();
            if (kind == EnemyKind.SlimeKing) e.boss = go.AddComponent<SlimeKingBoss>();
            return e;
        }

        public void Spawn(Vector2 pos, float hpScale)
        {
            var st = GameData.Enemy(kind);
            maxHp = hp = st.hp * hpScale;
            speed = st.speed * Random.Range(0.9f, 1.1f);
            damage = st.damage;
            radius = st.radius;
            xp = st.xp;
            Pos = pos;
            transform.position = pos;
            knock = Vector2.zero;
            flash = 0f;
            contactTimer = 0.3f;
            animT = Random.value * 10f;
            wobbleSeed = Random.value * 100f;
            Alive = true;
            gameObject.SetActive(true);
            sr.GetPropertyBlock(mpb);
            mpb.SetFloat(FlashId, 0f);
            // musuh biasa sedikit lebih redup + rim ungu tua; bos lebih terang + rim merah
            mpb.SetFloat(BrightId, kind == EnemyKind.SlimeKing ? 1.05f : 0.9f);
            mpb.SetColor(RimId, kind == EnemyKind.SlimeKing ? new Color(0.91f, 0.31f, 0.22f, 1f) : new Color(0.08f, 0.03f, 0.12f, 1f));
            sr.SetPropertyBlock(mpb);
            if (boss) boss.OnSpawn(this);
        }

        public void Tick(float dt, Vector2 playerPos, PlayerController player)
        {
            animT += dt;
            Vector2 toPlayer = playerPos - Pos;
            float dist = toPlayer.magnitude;
            Vector2 dir = dist > 0.001f ? toPlayer / dist : Vector2.zero;

            Vector2 move;
            if (boss) move = boss.Move(dt, dir, dist);
            else
            {
                move = dir * speed;
                if (kind == EnemyKind.Bat)            // kelelawar terbang zig-zag
                    move += new Vector2(-dir.y, dir.x) * Mathf.Sin(animT * 4f + wobbleSeed) * 1.6f;

                // dorongan pemisah: hindari menumpuk jadi satu titik
                SpatialGrid.Query(Pos, radius * 1.6f, neighbors);
                Vector2 push = Vector2.zero;
                for (int i = 0; i < neighbors.Count; i++)
                {
                    var o = neighbors[i];
                    if (o == this) continue;
                    Vector2 d = Pos - o.Pos;
                    float m = d.magnitude;
                    float min = radius + o.radius;
                    if (m < min && m > 0.0001f) push += d / m * (min - m);
                    else if (m <= 0.0001f) push += Random.insideUnitCircle * 0.1f;
                }
                move += push * 6f;
            }

            Pos += (move + knock) * dt;
            knock = Vector2.MoveTowards(knock, Vector2.zero, 30f * dt);
            transform.position = new Vector3(Pos.x, Pos.y, 0f);

            // animasi prosedural (AI gagal membuat sprite sheet yang konsisten -> dianimasikan lewat kode)
            sr.flipX = toPlayer.x < 0f;
            if (boss) { /* skala diatur boss */ }
            else if (kind == EnemyKind.Slime)
            {
                float s = Mathf.Sin(animT * 8f);
                visual.localScale = new Vector3(1f + s * 0.08f, 1f - s * 0.08f, 1f);
            }
            else if (kind == EnemyKind.Bat)
            {
                float s = Mathf.Sin(animT * 18f);
                visual.localScale = new Vector3(1f, 1f + s * 0.12f, 1f);
                visual.localPosition = new Vector3(0, 0.25f + Mathf.Sin(animT * 3f) * 0.08f, 0);
            }
            else
            {
                visual.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(animT * 7f)) * 0.06f, 0);
                visual.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(animT * 7f) * 5f);
            }
            sr.sortingOrder = -(int)(Pos.y * 20f);

            if (flash > 0f) flash = Mathf.Max(0f, flash - dt * 8f);
            if (flash != lastFlashSet)
            {
                sr.GetPropertyBlock(mpb);
                mpb.SetFloat(FlashId, flash);
                sr.SetPropertyBlock(mpb);
                lastFlashSet = flash;
            }

            // damage sentuh: tiap 0,5 dtk selama menempel pemain (bertumpuk antar musuh, GDD 7.1)
            contactTimer -= dt;
            if (dist < radius + player.radius && contactTimer <= 0f)
            {
                contactTimer = 0.5f;
                player.TakeDamage(damage);
            }
        }

        public void TakeDamage(float dmg, Vector2 knockDir, float knockForce, bool crit = false)
        {
            if (!Alive) return;
            hp -= dmg;
            flash = 1f;
            if (!boss) knock += knockDir * knockForce;
            FloatingText.Show(Pos + Vector2.up * (radius + 0.4f), Mathf.CeilToInt(dmg).ToString(),
                crit ? new Color(1f, 0.85f, 0.3f) : Color.white, crit ? 1.3f : 1f);
            AudioManager.I.Play("NS_SFX_Hit", 0.35f, 0.12f, 0.06f);
            if (hp <= 0f) Die();
        }

        void Die()
        {
            Alive = false;
            if (boss) { boss.OnDeath(); }
            else
            {
                XPGem.Spawn(Pos, xp);
                Particles.Burst(Pos, kind == EnemyKind.Skeleton ? new Color(0.9f, 0.85f, 0.7f) :
                                     kind == EnemyKind.Bat ? new Color(0.55f, 0.35f, 0.75f) : new Color(0.35f, 0.8f, 0.35f), 6);
            }
            RunState.Current.kills++;
            EnemyManager.I.Release(this);
        }
    }
}
