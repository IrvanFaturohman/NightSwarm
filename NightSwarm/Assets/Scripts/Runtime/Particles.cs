using System.Collections.Generic;
using UnityEngine;

namespace NightSwarm
{
    /// <summary>Partikel pixel sederhana (tanpa ParticleSystem) untuk efek musuh mati, hit, dll.</summary>
    public class Particles : MonoBehaviour
    {
        struct P { public Transform tr; public SpriteRenderer sr; public Vector2 vel; public float life, max; }

        static Particles inst;
        readonly List<P> live = new List<P>(256);
        readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();

        void Awake() { inst = this; }

        public static void Burst(Vector2 pos, Color c, int count, float speed = 3.5f, float size = 0.12f)
        {
            if (inst == null) return;
            for (int i = 0; i < count; i++)
            {
                var sr = inst.pool.Count > 0 ? inst.pool.Pop() : Art.NewSprite("p", Art.Pixel, inst.transform, 1, 25000);
                sr.gameObject.SetActive(true);
                sr.color = c;
                sr.transform.position = pos;
                sr.transform.localScale = Vector3.one * size * Random.Range(0.7f, 1.3f);
                float life = Random.Range(0.25f, 0.5f);
                inst.live.Add(new P { tr = sr.transform, sr = sr, vel = Random.insideUnitCircle.normalized * speed * Random.Range(0.5f, 1.2f), life = life, max = life });
            }
        }

        void Update()
        {
            if (GameManager.I != null && GameManager.I.Paused) return;
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.life -= dt;
                if (p.life <= 0f)
                {
                    p.sr.gameObject.SetActive(false);
                    pool.Push(p.sr);
                    live.RemoveAt(i);
                    continue;
                }
                p.vel *= 1f - 4f * dt;
                p.tr.position += (Vector3)(p.vel * dt);
                var c = p.sr.color; c.a = p.life / p.max; p.sr.color = c;
                live[i] = p;
            }
        }

        public static void ClearAll()
        {
            if (inst == null) return;
            foreach (var p in inst.live) { p.sr.gameObject.SetActive(false); inst.pool.Push(p.sr); }
            inst.live.Clear();
        }
    }
}
