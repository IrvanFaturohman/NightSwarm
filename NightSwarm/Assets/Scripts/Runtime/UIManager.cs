using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NightSwarm
{
    /// <summary>
    /// Seluruh UI dibuat lewat kode (uGUI): HUD, kartu level up, kotak dialog, menu utama,
    /// pause, layar hasil, banner, dan layar transisi (fade).
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static readonly Color Purple = new Color32(0x2E, 0x1A, 0x47, 0xFF);
        public static readonly Color DarkPurple = new Color32(0x16, 0x0C, 0x24, 0xFF);
        public static readonly Color Gold = new Color32(0xF2, 0xC1, 0x4E, 0xFF);
        public static readonly Color Cyan = new Color32(0x4C, 0xC9, 0xF0, 0xFF);
        public static readonly Color Red = new Color32(0xE9, 0x4F, 0x37, 0xFF);
        public static readonly Color Cream = new Color32(0xF4, 0xEB, 0xD9, 0xFF);

        Canvas canvas;
        RectTransform root;

        // HUD
        GameObject hud;
        Image xpFill, dashFill, bossFill;
        Text levelText, timerText, killText, blessingText, bossName;
        GameObject bossBar;
        RectTransform iconRow;
        readonly List<GameObject> iconItems = new List<GameObject>();
        string lastIconKey = "";

        // panel lain
        GameObject levelPanel, dialogPanel, menuPanel, pausePanel, resultPanel, promptGo, barkGo, bannerGo;
        Text levelTitle, dialogSpeaker, dialogText, dialogHint, promptText, barkText, bannerText, resultTitle, resultBody, resultQuote;
        Image dialogPortrait, fade;
        RectTransform cardRow, choiceRow;
        readonly List<Button> choiceButtons = new List<Button>();
        float typeT, bannerT, barkT, fadeTarget, fadeSpeed = 2f;
        string fullText = "";
        int shown;

        public bool DialogOpen => dialogPanel && dialogPanel.activeSelf;
        public bool TypingDialog => DialogOpen && shown < fullText.Length;
        public bool FadeDone => Mathf.Abs(fade.color.a - fadeTarget) < 0.01f;

        public void Init()
        {
            var cgo = new GameObject("Canvas");
            cgo.transform.SetParent(transform, false);
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1f;
            cgo.AddComponent<GraphicRaycaster>();
            root = cgo.GetComponent<RectTransform>();

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            BuildHud();
            BuildLevelUp();
            BuildDialog();
            BuildMenu();
            BuildPause();
            BuildResult();

            promptGo = Label(root, "", 28, Cream, TextAnchor.MiddleCenter, out promptText, Art.Body).gameObject;
            Place(promptGo, new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(800, 40));
            Outline(promptText);
            promptGo.SetActive(false);

            barkGo = Panel(root, "Bark", new Color(0.09f, 0.04f, 0.12f, 0.85f));
            Place(barkGo, new Vector2(0.5f, 1f), new Vector2(0, -130), new Vector2(760, 58));
            Label(barkGo.transform, "", 28, Cream, TextAnchor.MiddleCenter, out barkText, Art.Body);
            Stretch(barkText.rectTransform, 12);
            barkGo.SetActive(false);

            bannerGo = Label(root, "", 26, Gold, TextAnchor.MiddleCenter, out bannerText, Art.Title).gameObject;
            Place(bannerGo, new Vector2(0.5f, 0.5f), new Vector2(0, 140), new Vector2(1200, 60));
            Outline(bannerText, 3);
            bannerGo.SetActive(false);

            var fg = Panel(root, "Fade", Color.black);
            Stretch(fg.GetComponent<RectTransform>(), 0);
            fade = fg.GetComponent<Image>();
            fade.raycastTarget = false;
            fade.color = new Color(0, 0, 0, 1);
            fadeTarget = 0f;
        }

        // ------------------------------------------------------------------ helpers
        static GameObject Panel(Transform parent, string name, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = c;
            return go;
        }

        static RectTransform Label(Transform parent, string text, int size, Color color, TextAnchor anchor, out Text t, Font font)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            return go.GetComponent<RectTransform>();
        }

        static void Outline(Text t, float d = 2f)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.05f, 0.02f, 0.08f, 1f);
            o.effectDistance = new Vector2(d, -d);
        }

        static void Place(GameObject go, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad);
        }

        static Image Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color back, Color fill)
        {
            var b = Panel(parent, "Bar", back);
            Place(b, anchor, pos, size);
            var f = Panel(b.transform, "Fill", fill);
            var rt = f.GetComponent<RectTransform>();
            Stretch(rt, 3);
            var img = f.GetComponent<Image>();
            img.sprite = Art.Pixel;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 0f;
            return img;
        }

        Button MakeButton(Transform parent, string text, int size, System.Action onClick, Vector2 dims)
        {
            var go = Panel(parent, "Button", Purple);
            go.GetComponent<RectTransform>().sizeDelta = dims;
            var border = go.AddComponent<Outline>();
            border.effectColor = Gold; border.effectDistance = new Vector2(2, -2);
            var b = go.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1.4f, 1.3f, 1.6f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            b.colors = colors;
            b.onClick.AddListener(() => onClick());
            Label(go.transform, text, size, Cream, TextAnchor.MiddleCenter, out var t, Art.Body);
            Stretch(t.rectTransform, 6);
            return b;
        }

        // ------------------------------------------------------------------ HUD
        void BuildHud()
        {
            hud = new GameObject("HUD", typeof(RectTransform));
            hud.transform.SetParent(root, false);
            Stretch(hud.GetComponent<RectTransform>(), 0);

            xpFill = Bar(hud.transform, new Vector2(0.5f, 1f), new Vector2(0, -14), new Vector2(1260, 20), new Color(0.06f, 0.03f, 0.1f, 0.9f), Cyan);
            var lv = Label(hud.transform, "Lv 1", 18, Cream, TextAnchor.MiddleRight, out levelText, Art.Title);
            Place(lv.gameObject, new Vector2(1f, 1f), new Vector2(-90, -44), new Vector2(160, 30));
            Outline(levelText);
            var tm = Label(hud.transform, "00:00", 26, Cream, TextAnchor.MiddleCenter, out timerText, Art.Title);
            Place(tm.gameObject, new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(300, 40));
            Outline(timerText, 3);
            var kl = Label(hud.transform, "Kill 0", 28, Cream, TextAnchor.MiddleRight, out killText, Art.Body);
            Place(kl.gameObject, new Vector2(1f, 1f), new Vector2(-90, -74), new Vector2(160, 30));
            Outline(killText);
            var bl = Label(hud.transform, "", 22, Gold, TextAnchor.MiddleLeft, out blessingText, Art.Body);
            Place(bl.gameObject, new Vector2(0f, 0f), new Vector2(260, 24), new Vector2(480, 28));
            Outline(blessingText);

            var row = new GameObject("Icons", typeof(RectTransform));
            row.transform.SetParent(hud.transform, false);
            iconRow = row.GetComponent<RectTransform>();
            iconRow.anchorMin = iconRow.anchorMax = new Vector2(0, 1);
            iconRow.pivot = new Vector2(0, 1);
            iconRow.anchoredPosition = new Vector2(14, -32);
            iconRow.sizeDelta = new Vector2(500, 90);

            var dl = Label(hud.transform, "DASH", 22, Cream, TextAnchor.MiddleLeft, out var dashLabel, Art.Body);
            Place(dl.gameObject, new Vector2(0f, 0f), new Vector2(60, 58), new Vector2(100, 24));
            Outline(dashLabel);
            dashFill = Bar(hud.transform, new Vector2(0f, 0f), new Vector2(92, 50), new Vector2(150, 12), new Color(0.06f, 0.03f, 0.1f, 0.9f), Cream);
            dashFill.transform.parent.GetComponent<RectTransform>().anchoredPosition = new Vector2(150, 58);
            dl.anchoredPosition = new Vector2(70, 58);

            bossBar = new GameObject("BossBar", typeof(RectTransform));
            bossBar.transform.SetParent(hud.transform, false);
            Stretch(bossBar.GetComponent<RectTransform>(), 0);
            bossFill = Bar(bossBar.transform, new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(620, 22), new Color(0.06f, 0.03f, 0.1f, 0.9f), Red);
            var bn = Label(bossBar.transform, "RAJA SLIME", 14, Cream, TextAnchor.MiddleCenter, out bossName, Art.Title);
            Place(bn.gameObject, new Vector2(0.5f, 0f), new Vector2(0, 68), new Vector2(620, 24));
            Outline(bossName);
            bossBar.SetActive(false);
            hud.SetActive(false);
        }

        public void ShowHud(bool on) { hud.SetActive(on); if (!on) bossBar.SetActive(false); }
        public void ShowBossBar(bool on) { bossBar.SetActive(on); }

        public void UpdateHud(RunState rs, PlayerController p, LevelSystem lvl, Enemy boss)
        {
            if (!hud.activeSelf) return;
            xpFill.fillAmount = rs.xp / (float)lvl.XpNeeded;
            levelText.text = "Lv " + rs.level;
            float left = Mathf.Max(0f, GameData.RunLength - rs.time);
            timerText.text = LevelSystem.FormatTime(rs.time);
            timerText.color = left < 30f ? Gold : Cream;
            killText.text = "Kill " + rs.kills;
            dashFill.fillAmount = p ? p.DashReady01 : 0f;
            dashFill.color = p && p.DashReady01 >= 1f ? Cream : new Color(0.5f, 0.45f, 0.55f);
            blessingText.text = rs.blessing != Blessing.None ? GameData.BlessingName(rs.blessing) : "";
            if (boss != null && boss.Alive) bossFill.fillAmount = boss.hp / boss.maxHp;

            // ikon senjata & pasif (dibangun ulang hanya jika berubah)
            var key = new System.Text.StringBuilder();
            foreach (var kv in rs.weapons) key.Append(kv.Key).Append(kv.Value);
            key.Append('|');
            foreach (var kv in rs.passives) key.Append(kv.Key).Append(kv.Value);
            if (key.ToString() == lastIconKey) return;
            lastIconKey = key.ToString();
            foreach (var g in iconItems) Destroy(g);
            iconItems.Clear();
            int i = 0;
            foreach (var kv in rs.weapons) AddIcon(GameData.WeaponIcon(kv.Key), kv.Value, i++, 0);
            i = 0;
            foreach (var kv in rs.passives) AddIcon(GameData.PassiveIcon(kv.Key), kv.Value, i++, 1);
        }

        void AddIcon(string icon, int lv, int index, int row)
        {
            var go = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(iconRow, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(36, 36);
            rt.anchoredPosition = new Vector2(index * 42, -row * 42);
            go.GetComponent<Image>().sprite = Art.Get(icon);
            Label(go.transform, lv.ToString(), 20, Cream, TextAnchor.LowerRight, out var t, Art.Body);
            Stretch(t.rectTransform, -2);
            Outline(t);
            iconItems.Add(go);
        }

        // ------------------------------------------------------------------ Level up
        void BuildLevelUp()
        {
            levelPanel = Panel(root, "LevelUp", new Color(0.04f, 0.02f, 0.07f, 0.78f));
            Stretch(levelPanel.GetComponent<RectTransform>(), 0);
            var t = Label(levelPanel.transform, "NAIK LEVEL!", 34, Gold, TextAnchor.MiddleCenter, out levelTitle, Art.Title);
            Place(t.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(1000, 60));
            Outline(levelTitle, 3);
            var hint = Label(levelPanel.transform, "Klik kartu atau tekan 1 / 2 / 3", 28, Cream, TextAnchor.MiddleCenter, out _, Art.Body);
            Place(hint.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, -250), new Vector2(800, 40));
            var row = new GameObject("Cards", typeof(RectTransform));
            row.transform.SetParent(levelPanel.transform, false);
            cardRow = row.GetComponent<RectTransform>();
            Place(row, new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(1000, 380));
            levelPanel.SetActive(false);
        }

        public void ShowLevelUp(UpgradeOption[] options, int level)
        {
            foreach (Transform c in cardRow) Destroy(c.gameObject);
            levelTitle.text = "NAIK LEVEL! (Lv " + level + ")";
            float w = 290, gap = 30;
            float x0 = -(options.Length - 1) * (w + gap) / 2f;
            for (int i = 0; i < options.Length; i++)
            {
                int idx = i;
                var o = options[i];
                var card = MakeButton(cardRow, "", 20, () => GameManager.I.Levels.Choose(idx), new Vector2(w, 360)).gameObject;
                card.GetComponent<RectTransform>().anchoredPosition = new Vector2(x0 + i * (w + gap), 0);
                card.GetComponent<Image>().color = new Color(0.14f, 0.08f, 0.22f, 1f);
                var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                icon.transform.SetParent(card.transform, false);
                Place(icon, new Vector2(0.5f, 1f), new Vector2(0, -80), new Vector2(96, 96));
                icon.GetComponent<Image>().sprite = Art.Get(o.Icon);
                var key = Label(card.transform, (i + 1).ToString(), 18, Gold, TextAnchor.UpperLeft, out _, Art.Title);
                Place(key.gameObject, new Vector2(0f, 1f), new Vector2(30, -26), new Vector2(40, 30));
                var title = Label(card.transform, o.Title, 18, Cream, TextAnchor.MiddleCenter, out var tt, Art.Title);
                Place(title.gameObject, new Vector2(0.5f, 1f), new Vector2(0, -160), new Vector2(w - 20, 34));
                var lvl = Label(card.transform, o.LevelText, 26, o.nextLevel == 1 ? Gold : Cyan, TextAnchor.MiddleCenter, out _, Art.Body);
                Place(lvl.gameObject, new Vector2(0.5f, 1f), new Vector2(0, -196), new Vector2(w - 20, 30));
                var desc = Label(card.transform, o.Desc, 26, Cream, TextAnchor.UpperCenter, out _, Art.Body);
                Place(desc.gameObject, new Vector2(0.5f, 1f), new Vector2(0, -280), new Vector2(w - 34, 120));
            }
            levelPanel.SetActive(true);
        }

        public void HideLevelUp() { levelPanel.SetActive(false); }

        // ------------------------------------------------------------------ Dialog
        void BuildDialog()
        {
            dialogPanel = Panel(root, "Dialog", DarkPurple);
            Place(dialogPanel, new Vector2(0.5f, 0f), new Vector2(0, 130), new Vector2(1180, 230));
            var border = dialogPanel.AddComponent<Outline>();
            border.effectColor = Gold; border.effectDistance = new Vector2(3, -3);

            var frame = Panel(dialogPanel.transform, "PortraitFrame", new Color(0.2f, 0.12f, 0.3f, 1f));
            var frt = frame.GetComponent<RectTransform>();
            frt.anchorMin = frt.anchorMax = new Vector2(0, 0.5f);
            frt.pivot = new Vector2(0, 0.5f);
            frt.anchoredPosition = new Vector2(16, 0);
            frt.sizeDelta = new Vector2(196, 196);
            var por = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            por.transform.SetParent(frame.transform, false);
            Stretch(por.GetComponent<RectTransform>(), 10);
            dialogPortrait = por.GetComponent<Image>();
            dialogPortrait.preserveAspect = true;

            var sp = Label(dialogPanel.transform, "", 18, Gold, TextAnchor.UpperLeft, out dialogSpeaker, Art.Title);
            sp.anchorMin = sp.anchorMax = new Vector2(0, 1); sp.pivot = new Vector2(0, 1);
            sp.anchoredPosition = new Vector2(232, -18); sp.sizeDelta = new Vector2(900, 30);

            var tx = Label(dialogPanel.transform, "", 32, Cream, TextAnchor.UpperLeft, out dialogText, Art.Body);
            tx.anchorMin = tx.anchorMax = new Vector2(0, 1); tx.pivot = new Vector2(0, 1);
            tx.anchoredPosition = new Vector2(232, -54); tx.sizeDelta = new Vector2(920, 120);

            var hn = Label(dialogPanel.transform, "", 24, new Color(0.75f, 0.7f, 0.85f), TextAnchor.LowerRight, out dialogHint, Art.Body);
            hn.anchorMin = hn.anchorMax = new Vector2(1, 0); hn.pivot = new Vector2(1, 0);
            hn.anchoredPosition = new Vector2(-18, 10); hn.sizeDelta = new Vector2(500, 30);

            var cr = new GameObject("Choices", typeof(RectTransform));
            cr.transform.SetParent(dialogPanel.transform, false);
            choiceRow = cr.GetComponent<RectTransform>();
            choiceRow.anchorMin = choiceRow.anchorMax = new Vector2(0.5f, 1f);
            choiceRow.pivot = new Vector2(0.5f, 0f);
            choiceRow.anchoredPosition = new Vector2(0, 14);
            choiceRow.sizeDelta = new Vector2(1000, 200);
            dialogPanel.SetActive(false);
        }

        public void ShowDialog(DialogueNode n)
        {
            dialogPanel.SetActive(true);
            dialogSpeaker.text = n.speaker.ToUpperInvariant();
            string portrait = n.speaker == "Brann" ? "Characters/brann" : n.speaker == "Raja Slime" ? "Enemies/slime_king" : "Characters/nenek_wira";
            dialogPortrait.sprite = Art.Get(portrait);
            fullText = n.text;
            shown = 0;
            typeT = 0f;
            dialogText.text = "";
            foreach (var b in choiceButtons) Destroy(b.gameObject);
            choiceButtons.Clear();
            bool hasChoices = n.choices != null && n.choices.Length > 0;
            dialogHint.text = hasChoices ? "" : "[Spasi / klik] lanjut";
            if (hasChoices)
            {
                for (int i = 0; i < n.choices.Length; i++)
                {
                    int idx = i;
                    var b = MakeButton(choiceRow, $"{i + 1}. {n.choices[i].text}", 28, () => GameManager.I.Dialogue.Choose(idx), new Vector2(980, 46));
                    var rt = b.GetComponent<RectTransform>();
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0.5f, 0f);
                    rt.anchoredPosition = new Vector2(0, (n.choices.Length - 1 - i) * 54);
                    b.transform.GetChild(0).GetComponent<Text>().alignment = TextAnchor.MiddleLeft;
                    b.gameObject.SetActive(false); // muncul setelah teks selesai diketik
                    choiceButtons.Add(b);
                }
            }
        }

        public void FinishTyping() { shown = fullText.Length; dialogText.text = fullText; ShowChoices(); }

        void ShowChoices() { foreach (var b in choiceButtons) b.gameObject.SetActive(true); }

        public void HideDialog() { dialogPanel.SetActive(false); }

        // ------------------------------------------------------------------ Menu / pause / hasil
        void BuildMenu()
        {
            menuPanel = new GameObject("Menu", typeof(RectTransform));
            menuPanel.transform.SetParent(root, false);
            Stretch(menuPanel.GetComponent<RectTransform>(), 0);
            var bg = new GameObject("KeyArt", typeof(RectTransform), typeof(RawImage));
            bg.transform.SetParent(menuPanel.transform, false);
            Stretch(bg.GetComponent<RectTransform>(), 0);
            var ka = Resources.Load<Texture2D>("Art/UI/keyart");
            bg.GetComponent<RawImage>().texture = ka;
            var arf = bg.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            arf.aspectRatio = 16f / 9f;
            var shade = Panel(menuPanel.transform, "Shade", new Color(0.05f, 0.02f, 0.09f, 0.35f));
            Stretch(shade.GetComponent<RectTransform>(), 0);

            var title = Label(menuPanel.transform, "NIGHT SWARM", 64, Cream, TextAnchor.MiddleCenter, out var tt, Art.Title);
            Place(title.gameObject, new Vector2(0.5f, 1f), new Vector2(-180, -120), new Vector2(900, 90));
            Outline(tt, 5);
            var sub = Label(menuPanel.transform, "Malam Pertama di Hutan Kelam", 36, Gold, TextAnchor.MiddleCenter, out var st, Art.Body);
            Place(sub.gameObject, new Vector2(0.5f, 1f), new Vector2(-180, -185), new Vector2(900, 40));
            Outline(st, 2);

            var start = MakeButton(menuPanel.transform, "Mulai  [Enter]", 34, () => GameManager.I.GoToCamp(), new Vector2(320, 60));
            Place(start.gameObject, new Vector2(0.5f, 1f), new Vector2(-180, -265), new Vector2(320, 60));
            var ctrl = Label(menuPanel.transform, "WASD/Panah: gerak   Spasi: dash   E: bicara   Esc: pause\nSenjata menyerang otomatis. Bertahan sampai fajar!", 26, Cream, TextAnchor.MiddleCenter, out var ct, Art.Body);
            Place(ctrl.gameObject, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(1100, 70));
            Outline(ct);
            var credit = Label(menuPanel.transform, "Prototipe Workshop GenAI for Game | Aset visual: Figma AI, SFX: AudioGen, dialog & kode: Claude", 20, new Color(0.85f, 0.8f, 0.9f), TextAnchor.MiddleCenter, out var cr, Art.Body);
            Place(credit.gameObject, new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(1200, 30));
            Outline(cr);
            menuPanel.SetActive(false);
        }

        public void ShowMenu(bool on) { menuPanel.SetActive(on); }

        void BuildPause()
        {
            pausePanel = Panel(root, "Pause", new Color(0.04f, 0.02f, 0.07f, 0.8f));
            Stretch(pausePanel.GetComponent<RectTransform>(), 0);
            var t = Label(pausePanel.transform, "PAUSE", 40, Cream, TextAnchor.MiddleCenter, out var tt, Art.Title);
            Place(t.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(600, 60));
            Outline(tt, 3);
            var r = MakeButton(pausePanel.transform, "Lanjut  [Esc]", 30, () => GameManager.I.TogglePause(), new Vector2(300, 56));
            Place(r.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(300, 56));
            var m = MakeButton(pausePanel.transform, "Kembali ke Menu", 30, () => GameManager.I.GoToMenu(), new Vector2(300, 56));
            Place(m.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(300, 56));
            pausePanel.SetActive(false);
        }

        public void ShowPause(bool on) { pausePanel.SetActive(on); }

        void BuildResult()
        {
            resultPanel = Panel(root, "Result", new Color(0.04f, 0.02f, 0.07f, 0.86f));
            Stretch(resultPanel.GetComponent<RectTransform>(), 0);
            var t = Label(resultPanel.transform, "", 40, Gold, TextAnchor.MiddleCenter, out resultTitle, Art.Title);
            Place(t.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1100, 60));
            Outline(resultTitle, 3);
            var b = Label(resultPanel.transform, "", 30, Cream, TextAnchor.UpperCenter, out resultBody, Art.Body);
            Place(b.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(900, 230));
            var q = Label(resultPanel.transform, "", 30, new Color(0.75f, 0.9f, 0.8f), TextAnchor.UpperCenter, out resultQuote, Art.Body);
            Place(q.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(1000, 120));
            var again = MakeButton(resultPanel.transform, "Main Lagi  [Enter]", 30, () => GameManager.I.GoToCamp(), new Vector2(300, 56));
            Place(again.gameObject, new Vector2(0.5f, 0.5f), new Vector2(-170, -230), new Vector2(300, 56));
            var menu = MakeButton(resultPanel.transform, "Menu Utama", 30, () => GameManager.I.GoToMenu(), new Vector2(300, 56));
            Place(menu.gameObject, new Vector2(0.5f, 0.5f), new Vector2(170, -230), new Vector2(300, 56));
            resultPanel.SetActive(false);
        }

        public void ShowResult(bool won, RunState rs, string quoteSpeaker, string quote)
        {
            resultTitle.text = won ? "FAJAR MENYINGSING!" : "BRANN TUMBANG...";
            resultTitle.color = won ? Gold : Red;
            resultBody.text =
                $"Waktu bertahan   {LevelSystem.FormatTime(rs.time)}\n" +
                $"Monster dikalahkan   {rs.kills}\n" +
                $"Level akhir   {rs.level}\n" +
                $"Raja Slime   {(rs.bossKilled ? "DIKALAHKAN" : "masih hidup")}\n" +
                $"{GameData.BlessingName(rs.blessing)}";
            resultQuote.text = string.IsNullOrEmpty(quote) ? "" : $"<color=#F2C14E>{quoteSpeaker}:</color> \"{quote}\"";
            resultPanel.SetActive(true);
        }

        public void HideResult() { resultPanel.SetActive(false); }

        // ------------------------------------------------------------------ banner, bark, prompt, fade
        public void Banner(string text, float time) { bannerText.text = text; bannerT = time; bannerGo.SetActive(true); }

        public void Bark(string speaker, string text, float time)
        {
            barkText.text = $"<color=#F2C14E>{speaker}:</color> {text}";
            barkT = time;
            barkGo.SetActive(true);
        }

        public void Prompt(string text) { promptGo.SetActive(!string.IsNullOrEmpty(text)); promptText.text = text ?? ""; }

        public void FadeTo(float alpha, float speed = 2f) { fadeTarget = alpha; fadeSpeed = speed; }

        public void HideAll()
        {
            ShowHud(false); HideLevelUp(); HideDialog(); ShowMenu(false); ShowPause(false); HideResult();
            Prompt(null); barkGo.SetActive(false); bannerGo.SetActive(false);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (DialogOpen && shown < fullText.Length)
            {
                typeT += dt * 55f;
                int n = Mathf.Min(fullText.Length, (int)typeT);
                if (n != shown) { shown = n; dialogText.text = fullText.Substring(0, shown); }
                if (shown >= fullText.Length) ShowChoices();
            }
            if (bannerT > 0f)
            {
                bannerT -= dt;
                var c = bannerText.color; c.a = Mathf.Clamp01(bannerT * 2f); bannerText.color = c;
                if (bannerT <= 0f) bannerGo.SetActive(false);
            }
            if (barkT > 0f) { barkT -= dt; if (barkT <= 0f) barkGo.SetActive(false); }
            var fc = fade.color;
            fc.a = Mathf.MoveTowards(fc.a, fadeTarget, dt * fadeSpeed);
            fade.color = fc;
            fade.raycastTarget = fc.a > 0.5f;
        }
    }
}
