using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightSwarm
{
    // ---------- Format data (Resources/Dialog/*.json, dibuat dengan bantuan LLM) ----------
    [Serializable] public class DialogueChoice { public string text; public string next; public string effect; }

    [Serializable]
    public class DialogueNode
    {
        public string id;
        public string speaker;
        public string text;
        public string next;      // node berikutnya jika tidak ada pilihan ("" = selesai)
        public string effect;    // efek gameplay saat node ditampilkan (mis. "bless_heart")
        public DialogueChoice[] choices;
    }

    [Serializable] public class DialogueLine { public string id; public string speaker; public string text; }

    [Serializable]
    public class DialogueFile
    {
        public string start;
        public DialogueNode[] nodes;
        public DialogueLine[] barks;
        public DialogueLine[] epilogues;
    }

    /// <summary>
    /// Menjalankan dialog bercabang: menampilkan node, menunggu Spasi/klik atau pilihan 1-3,
    /// menjalankan efek (berkah, mulai malam), dan memutar voice line jika ada.
    /// </summary>
    public class DialogueRunner
    {
        readonly DialogueFile data;
        readonly Dictionary<string, DialogueNode> map = new Dictionary<string, DialogueNode>();
        DialogueNode node;
        Action onEnd;
        public bool Active => node != null;
        public DialogueNode Node => node;

        public DialogueRunner(string resource)
        {
            var ta = Resources.Load<TextAsset>(resource);
            data = ta ? JsonUtility.FromJson<DialogueFile>(ta.text) : new DialogueFile();
            if (data.nodes != null) foreach (var n in data.nodes) map[n.id] = n;
        }

        public DialogueLine Bark(string id) => Find(data.barks, id);
        public DialogueLine Epilogue(string id) => Find(data.epilogues, id);

        static DialogueLine Find(DialogueLine[] arr, string id)
        {
            if (arr == null) return null;
            foreach (var l in arr) if (l.id == id) return l;
            return null;
        }

        public void Begin(string id, Action end)
        {
            onEnd = end;
            Goto(string.IsNullOrEmpty(id) ? data.start : id);
        }

        void Goto(string id)
        {
            if (string.IsNullOrEmpty(id) || !map.TryGetValue(id, out var n))
            {
                node = null;
                GameManager.I.UI.HideDialog();
                AudioManager.I.StopVoice();
                var cb = onEnd; onEnd = null;
                cb?.Invoke();
                return;
            }
            node = n;
            if (!string.IsNullOrEmpty(n.effect)) GameManager.I.ApplyEffect(n.effect);
            AudioManager.I.PlayVoice(n.id);
            GameManager.I.UI.ShowDialog(n);
        }

        /// <summary>Spasi / klik: lanjut (hanya jika node tidak punya pilihan).</summary>
        public void Advance()
        {
            if (node == null) return;
            if (GameManager.I.UI.TypingDialog) { GameManager.I.UI.FinishTyping(); return; }
            if (node.choices != null && node.choices.Length > 0) return;
            Goto(node.next);
        }

        public void Choose(int i)
        {
            if (node == null || node.choices == null || i < 0 || i >= node.choices.Length) return;
            if (GameManager.I.UI.TypingDialog) { GameManager.I.UI.FinishTyping(); return; }
            var c = node.choices[i];
            AudioManager.I.Play("NS_SFX_UIClick", 0.6f, 0f, 0.05f);
            if (!string.IsNullOrEmpty(c.effect)) GameManager.I.ApplyEffect(c.effect);
            Goto(c.next);
        }
    }
}
