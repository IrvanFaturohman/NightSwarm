using System.Collections.Generic;
using UnityEngine;

namespace NightSwarm
{
    /// <summary>
    /// Autopilot untuk merekam footage video & smoke test (aktif dengan F8 atau argumen -autopilot).
    /// Kemah: berjalan ke Nenek Wira, memilih opsi dialog. Malam: kiting sederhana
    /// (menjauhi musuh terdekat, mendekati gem XP, berputar), dash saat terkepung, memilih kartu otomatis.
    /// </summary>
    public class DemoAutopilot : MonoBehaviour
    {
        public bool Enabled;
        /// <summary>Urutan pilihan dialog yang diambil autopilot (indeks per node pilihan).</summary>
        public int[] dialogChoices = { 0, 1, 0 };

        readonly List<Enemy> near = new List<Enemy>(64);
        int choiceStep;
        float think, orbitSign = 1f, choiceDelay, menuTimer;

        public bool WantsTalk() => Random.value < 0.03f;

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null) return;
            var p = gm.Player;
            if (p) p.autopilot = Enabled;
            if (!Enabled) return;
            float dt = Time.unscaledDeltaTime;
            menuTimer += dt;
            if (gm.State == GameState.Menu) { if (menuTimer > 4f) { menuTimer = 0f; gm.GoToCamp(); } return; }
            menuTimer = 0f;
            if (p == null) return;

            switch (gm.State)
            {
                case GameState.Camp:
                    if (gm.Dialogue.Active)
                    {
                        choiceDelay -= dt;
                        if (choiceDelay > 0f || AudioManager.I.VoicePlaying) break; // tunggu voice line selesai
                        choiceDelay = 1.1f;
                        var n = gm.Dialogue.Node;
                        if (n.choices != null && n.choices.Length > 0)
                        {
                            if (gm.UI.TypingDialog) { gm.UI.FinishTyping(); break; }
                            int c = dialogChoices[Mathf.Min(choiceStep, dialogChoices.Length - 1)];
                            choiceStep++;
                            gm.Dialogue.Choose(Mathf.Min(c, n.choices.Length - 1));
                        }
                        else gm.Dialogue.Advance();
                        p.autoMove = Vector2.zero;
                    }
                    else
                    {
                        Vector2 to = gm.NpcPos + new Vector2(-1.2f, -0.6f) - p.Pos;
                        p.autoMove = to.magnitude > 0.3f ? to.normalized * 0.8f : Vector2.zero;
                    }
                    break;

                case GameState.Night:
                    if (gm.Levels.Choosing)
                    {
                        choiceDelay -= dt;
                        if (choiceDelay <= 0f) { choiceDelay = 1.2f; gm.Levels.Choose(Random.Range(0, 3)); }
                        break;
                    }
                    choiceDelay = 1.2f;
                    think -= Time.deltaTime;
                    if (think <= 0f) { think = 0.1f; p.autoMove = Steer(p); }
                    break;

                case GameState.Result:
                    choiceStep = 0;
                    break;
            }
        }

        Vector2 Steer(PlayerController p)
        {
            // Strategi: jaga jarak ~1,6 unit dari musuh terdekat (masuk jangkauan pedang),
            // berputar mengelilingi gerombolan, menjauh jika terlalu rapat, ambil gem saat aman.
            SpatialGrid.Query(p.Pos, 2.6f, near);
            Vector2 away = Vector2.zero;
            int close = 0;
            foreach (var e in near)
            {
                Vector2 d = p.Pos - e.Pos;
                float m = Mathf.Max(0.15f, d.magnitude - e.radius);
                if (m < 1.3f) { away += d.normalized / (m * m); close++; }
            }
            var nearest = SpatialGrid.Nearest(p.Pos, 30f);
            Vector2 dir;
            if (close > 0) dir = away.normalized * 1.2f + (nearest ? Perp(nearest.Pos - p.Pos) : Vector2.zero);
            else
            {
                var gem = XPGem.Nearest(p.Pos, 5f);
                if (gem.HasValue && (nearest == null || Vector2.Distance(nearest.Pos, p.Pos) > 1.8f)) dir = (gem.Value - p.Pos).normalized;
                else if (nearest != null)
                {
                    Vector2 to = nearest.Pos - p.Pos;
                    dir = to.magnitude > 1.7f ? to.normalized + Perp(to) * 0.6f : Perp(to);
                }
                else dir = Perp(-p.Pos);
            }
            var boss = EnemyManager.I.Boss;
            if (boss != null && boss.Alive && Vector2.Distance(p.Pos, boss.Pos) < 3.2f) dir += (p.Pos - boss.Pos).normalized * 1.5f;
            if (boss != null && boss.Alive && boss.boss.Telegraphing)
            {
                Vector2 off = p.Pos - boss.boss.LandingPoint;
                if (off.magnitude < SlimeKingBoss.Radius + 0.8f) dir = (off.sqrMagnitude > 0.01f ? off.normalized : Vector2.right) * 3f;
            }
            if (Random.value < 0.004f) orbitSign = -orbitSign;
            if (close >= 4 && p.DashReady01 >= 1f) p.autoDash = true;
            return dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.right;
        }

        Vector2 Perp(Vector2 v) => new Vector2(-v.y, v.x).normalized * orbitSign;
    }
}
