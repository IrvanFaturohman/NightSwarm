using UnityEngine;

namespace NightSwarm
{
    /// <summary>
    /// Raja Slime (bos menit 3). Pola:
    ///   1. Merayap ke pemain.
    ///   2. Tiap 5 dtk: lingkaran merah muncul di posisi pemain (telegraph 0,9 dtk),
    ///      bos melompat dan mendarat di sana -> damage area 30 + memanggil 3 slime.
    ///   Pemain bisa menghindar dengan keluar lingkaran atau dash (kebal 0,3 dtk).
    /// </summary>
    public class SlimeKingBoss : MonoBehaviour
    {
        enum Phase { Crawl, Telegraph, Jump }

        Enemy e;
        Phase phase;
        public bool Telegraphing => phase == Phase.Telegraph || phase == Phase.Jump;
        public Vector2 LandingPoint => jumpTo;
        public const float Radius = JumpRadius;
        float timer, animT;
        Vector2 jumpFrom, jumpTo;
        SpriteRenderer warn;
        Transform visual;
        const float JumpRadius = 2.3f;

        public void OnSpawn(Enemy enemy)
        {
            e = enemy;
            visual = e.Renderer.transform;
            phase = Phase.Crawl;
            timer = 3.5f;
            if (!warn)
            {
                warn = Art.NewSprite("JumpWarning", Art.Ring, transform.parent, 1, -30500);
                warn.color = new Color(0.91f, 0.2f, 0.15f, 0.8f);
            }
            warn.gameObject.SetActive(false);
        }

        public Vector2 Move(float dt, Vector2 dir, float dist)
        {
            animT += dt;
            timer -= dt;
            var player = GameManager.I.Player;
            switch (phase)
            {
                case Phase.Crawl:
                {
                    float s = Mathf.Sin(animT * 5f);
                    visual.localScale = new Vector3(1f + s * 0.05f, 1f - s * 0.05f, 1f);
                    visual.localPosition = Vector3.zero;
                    if (timer <= 0f)
                    {
                        phase = Phase.Telegraph;
                        timer = 0.9f;
                        jumpTo = player.Pos;
                        warn.gameObject.SetActive(true);
                        warn.transform.position = jumpTo;
                        warn.transform.localScale = Vector3.one * JumpRadius * 2f * 0.2f;
                    }
                    return dir * e.speed;
                }
                case Phase.Telegraph:
                {
                    // bos "mengumpulkan tenaga" (gepeng), lingkaran membesar
                    float k = 1f - timer / 0.9f;
                    visual.localScale = new Vector3(1f + k * 0.2f, 1f - k * 0.25f, 1f);
                    warn.transform.localScale = Vector3.one * JumpRadius * 2f * Mathf.Lerp(0.2f, 1f, Mathf.Min(1f, k * 1.6f));
                    var c = warn.color; c.a = 0.5f + 0.4f * Mathf.Abs(Mathf.Sin(animT * 14f)); warn.color = c;
                    if (timer <= 0f)
                    {
                        phase = Phase.Jump;
                        timer = 0.55f;
                        jumpFrom = e.Pos;
                        AudioManager.I.Play("NS_SFX_Dash", 0.9f, 0.05f, 0.1f, 0.55f);
                    }
                    return Vector2.zero;
                }
                default:
                {
                    float k = 1f - timer / 0.55f;
                    Vector2 p = Vector2.Lerp(jumpFrom, jumpTo, k);
                    e.Pos = p;
                    visual.localPosition = new Vector3(0, Mathf.Sin(k * Mathf.PI) * 2.5f, 0);
                    visual.localScale = new Vector3(0.9f, 1.15f, 1f);
                    if (timer <= 0f) Land();
                    return Vector2.zero;
                }
            }
        }

        void Land()
        {
            phase = Phase.Crawl;
            timer = 5f;
            visual.localPosition = Vector3.zero;
            warn.gameObject.SetActive(false);
            var gm = GameManager.I;
            gm.Cam.Shake(0.35f, 0.35f);
            AudioManager.I.Play("NS_SFX_CriticalStrike", 0.9f, 0.05f, 0.1f, 0.7f);
            Particles.Burst(e.Pos, new Color(0.45f, 0.85f, 0.3f), 18, 6f, 0.18f);
            if (Vector2.Distance(gm.Player.Pos, e.Pos) < JumpRadius + gm.Player.radius) gm.Player.TakeDamage(30f);
            for (int i = 0; i < 3; i++)
            {
                if (EnemyManager.I.Active.Count >= GameData.MaxEnemies + 10) break;
                float a = i / 3f * Mathf.PI * 2f + Random.value;
                EnemyManager.I.SpawnAt(EnemyKind.Slime, e.Pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.6f);
            }
        }

        public void OnDeath()
        {
            if (warn) warn.gameObject.SetActive(false);
            Particles.Burst(e.Pos, new Color(0.45f, 0.9f, 0.3f), 40, 7f, 0.22f);
            Particles.Burst(e.Pos, new Color(1f, 0.85f, 0.3f), 20, 5f, 0.15f);
            GameManager.I.OnBossKilled(e.Pos);
        }
    }
}
