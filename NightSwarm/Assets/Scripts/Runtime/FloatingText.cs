using System.Collections.Generic;
using UnityEngine;

namespace NightSwarm
{
    /// <summary>Angka damage melayang (world-space TextMesh, di-pool).</summary>
    public class FloatingText : MonoBehaviour
    {
        struct Item { public TextMesh tm; public MeshRenderer mr; public float life; public Vector3 vel; }

        static FloatingText inst;
        readonly List<Item> live = new List<Item>(64);
        readonly Stack<Item> pool = new Stack<Item>();
        public static bool Enabled = true;

        void Awake() { inst = this; }

        public static void Show(Vector2 pos, string text, Color color, float scale = 1f)
        {
            if (inst == null || !Enabled || inst.live.Count > 60) return;
            Item it;
            if (inst.pool.Count > 0) it = inst.pool.Pop();
            else
            {
                var go = new GameObject("dmg");
                go.transform.SetParent(inst.transform, false);
                it.tm = go.AddComponent<TextMesh>();
                it.tm.font = Art.Body;
                it.tm.fontSize = 48;
                it.tm.characterSize = 0.085f;
                it.tm.anchor = TextAnchor.MiddleCenter;
                it.mr = go.GetComponent<MeshRenderer>();
                it.mr.sharedMaterial = Art.Body.material;
                it.mr.sortingOrder = 26000;
                it.life = 0f; it.vel = Vector3.zero;
            }
            it.tm.gameObject.SetActive(true);
            it.tm.text = text;
            it.tm.color = color;
            it.tm.transform.position = new Vector3(pos.x + Random.Range(-0.15f, 0.15f), pos.y, 0f);
            it.tm.transform.localScale = Vector3.one * scale;
            it.life = 0.6f;
            it.vel = new Vector3(Random.Range(-0.4f, 0.4f), 2.2f, 0f);
            inst.live.Add(it);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var it = live[i];
                it.life -= dt;
                if (it.life <= 0f)
                {
                    it.tm.gameObject.SetActive(false);
                    pool.Push(it);
                    live.RemoveAt(i);
                    continue;
                }
                it.vel.y -= 5f * dt;
                it.tm.transform.position += it.vel * dt;
                var c = it.tm.color; c.a = Mathf.Clamp01(it.life / 0.25f); it.tm.color = c;
                live[i] = it;
            }
        }

        public static void ClearAll()
        {
            if (inst == null) return;
            foreach (var it in inst.live) { it.tm.gameObject.SetActive(false); inst.pool.Push(it); }
            inst.live.Clear();
        }
    }
}
