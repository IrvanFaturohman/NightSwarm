using System.Collections.Generic;
using UnityEngine;

namespace NightSwarm
{
    /// <summary>
    /// Spawner gelombang + object pool + loop update semua musuh.
    /// Musuh muncul di cincin tepat di luar layar dan berjalan ke pemain (GDD 7.5).
    /// </summary>
    public class EnemyManager : MonoBehaviour
    {
        public static EnemyManager I;

        public readonly List<Enemy> Active = new List<Enemy>(256);
        readonly Dictionary<EnemyKind, Stack<Enemy>> pool = new Dictionary<EnemyKind, Stack<Enemy>>();
        float spawnAcc;
        bool burst90, burst240, bossSpawned;
        public Enemy Boss { get; private set; }
        public bool Spawning = true;

        const float SpawnRadius = 12.5f;
        const float DespawnRadius = 19f;

        void Awake() { I = this; }

        public Enemy Get(EnemyKind kind)
        {
            if (!pool.TryGetValue(kind, out var st)) pool[kind] = st = new Stack<Enemy>();
            var e = st.Count > 0 ? st.Pop() : Enemy.Create(kind, transform);
            return e;
        }

        public void Release(Enemy e)
        {
            e.gameObject.SetActive(false);
            Active.Remove(e);
            pool[e.kind].Push(e);
        }

        public Enemy SpawnAt(EnemyKind kind, Vector2 pos)
        {
            var e = Get(kind);
            e.Spawn(pos, kind == EnemyKind.SlimeKing ? 1f : GameData.EnemyHpScale(RunState.Current.time));
            Active.Add(e);
            return e;
        }

        Vector2 RingPos(Vector2 center, float r)
        {
            float a = Random.value * Mathf.PI * 2f;
            return center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Night || gm.Paused) return;
            var player = gm.Player;
            if (player == null) return;
            float dt = Time.deltaTime;
            float t = RunState.Current.time;
            Vector2 pp = player.Pos;

            SpatialGrid.Rebuild(Active);

            // --- spawn biasa ---
            if (Spawning)
            {
                float rate = GameData.SpawnRate(t) * (Boss != null && Boss.Alive ? 0.45f : 1f);
                spawnAcc += rate * dt;
                while (spawnAcc >= 1f)
                {
                    spawnAcc -= 1f;
                    if (Active.Count >= GameData.MaxEnemies) { spawnAcc = 0f; break; }
                    SpawnAt(GameData.RollEnemy(t), RingPos(pp, SpawnRadius));
                }

                // momen kejutan: kawanan kelelawar mengepung dari segala arah
                if (!burst90 && t >= 90f) { burst90 = true; Encircle(EnemyKind.Bat, 18, 11f); }
                if (!burst240 && t >= 240f) { burst240 = true; Encircle(EnemyKind.Skeleton, 16, 11f); }

                if (!bossSpawned && t >= GameData.BossTime)
                {
                    bossSpawned = true;
                    Boss = SpawnAt(EnemyKind.SlimeKing, pp + new Vector2(0f, 8.5f));
                    gm.OnBossSpawned(Boss);
                }
            }

            // --- update semua musuh ---
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                if (i >= Active.Count) continue;
                var e = Active[i];
                if (!e.Alive) continue;
                // musuh yang tertinggal jauh dipindah ke depan pemain (arena tak terbatas)
                if (!e.boss && (e.Pos - pp).sqrMagnitude > DespawnRadius * DespawnRadius)
                {
                    Vector2 fwd = player.MoveDir.sqrMagnitude > 0.01f ? player.MoveDir : Random.insideUnitCircle.normalized;
                    float a = Mathf.Atan2(fwd.y, fwd.x) + Random.Range(-0.9f, 0.9f);
                    e.Pos = pp + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * SpawnRadius;
                }
                e.Tick(dt, pp, player);
            }
        }

        void Encircle(EnemyKind kind, int count, float r)
        {
            Vector2 pp = GameManager.I.Player.Pos;
            for (int i = 0; i < count; i++)
            {
                if (Active.Count >= GameData.MaxEnemies + 20) break;
                float a = i / (float)count * Mathf.PI * 2f;
                SpawnAt(kind, pp + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            GameManager.I.UI.Banner(kind == EnemyKind.Bat ? "Kawanan kelelawar mengepung!" : "Pasukan kerangka bangkit!", 2f);
        }

        /// <summary>Saat fajar: semua musuh lenyap jadi partikel.</summary>
        public void ClearAll(bool burst)
        {
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var e = Active[i];
                if (burst && i % 2 == 0) Particles.Burst(e.Pos, new Color(1f, 0.8f, 0.5f), 3);
                e.Alive = false;
                Release(e);
            }
        }

        public void ResetRun()
        {
            ClearAll(false);
            spawnAcc = 0f;
            burst90 = burst240 = bossSpawned = false;
            Boss = null;
            Spawning = true;
        }
    }
}
