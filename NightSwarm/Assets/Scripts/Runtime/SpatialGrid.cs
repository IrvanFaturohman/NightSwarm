using System.Collections.Generic;
using UnityEngine;

namespace NightSwarm
{
    /// <summary>
    /// Spatial hash grid: membagi arena jadi sel 2x2 unit supaya pencarian "musuh di dekat titik X"
    /// tidak perlu mengecek semua musuh (O(n) -> hampir O(1)). Dibangun ulang tiap frame oleh EnemyManager.
    /// Dipakai untuk: dorongan pemisah antar musuh, hit senjata, dan target terdekat.
    /// </summary>
    public static class SpatialGrid
    {
        const float Cell = 2f;
        static readonly Dictionary<long, List<Enemy>> cells = new Dictionary<long, List<Enemy>>();
        static readonly Stack<List<Enemy>> spare = new Stack<List<Enemy>>();

        static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;

        public static void Rebuild(List<Enemy> enemies)
        {
            foreach (var kv in cells) { kv.Value.Clear(); spare.Push(kv.Value); }
            cells.Clear();
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                Vector2 p = e.Pos;
                long k = Key(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell));
                if (!cells.TryGetValue(k, out var list))
                {
                    list = spare.Count > 0 ? spare.Pop() : new List<Enemy>(8);
                    cells[k] = list;
                }
                list.Add(e);
            }
        }

        /// <summary>Isi results dengan musuh yang jaraknya &lt;= radius (+ radius tubuh musuh).</summary>
        public static void Query(Vector2 center, float radius, List<Enemy> results)
        {
            results.Clear();
            int x0 = Mathf.FloorToInt((center.x - radius - 1.2f) / Cell), x1 = Mathf.FloorToInt((center.x + radius + 1.2f) / Cell);
            int y0 = Mathf.FloorToInt((center.y - radius - 1.2f) / Cell), y1 = Mathf.FloorToInt((center.y + radius + 1.2f) / Cell);
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                {
                    if (!cells.TryGetValue(Key(x, y), out var list)) continue;
                    for (int i = 0; i < list.Count; i++)
                    {
                        var e = list[i];
                        if (!e.Alive) continue;
                        float r = radius + e.radius;
                        if ((e.Pos - center).sqrMagnitude <= r * r) results.Add(e);
                    }
                }
        }

        public static Enemy Nearest(Vector2 center, float maxRange)
        {
            Enemy best = null;
            float bestD = maxRange * maxRange;
            var all = EnemyManager.I ? EnemyManager.I.Active : null;
            if (all == null) return null;
            for (int i = 0; i < all.Count; i++)
            {
                var e = all[i];
                if (!e.Alive) continue;
                float d = (e.Pos - center).sqrMagnitude;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }
    }
}
