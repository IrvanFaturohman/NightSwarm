// DOCX gabungan untuk ethol: hal. 1 lembar pengumpulan + AI Prompt Log Book.
// Pakai: NODE_PATH=<folder node_modules berisi docx> node Video/tools/make_docx.js
const fs = require("fs");
const path = require("path");
const {
  Document, Packer, Paragraph, TextRun, ImageRun, Table, TableRow, TableCell, WidthType,
  ShadingType, BorderStyle, AlignmentType, ExternalHyperlink, LevelFormat, PageBreak,
  VerticalAlign, TableLayoutType,
} = require("docx");

const ROOT = path.resolve(__dirname, "../..");
const L = JSON.parse(fs.readFileSync(path.join(ROOT, "Upload/links.json"), "utf8"));
const IMG = (f) => fs.readFileSync(path.join(ROOT, "Docs/img", f));
const OUT = path.join(ROOT, "Upload/ethol/NightSwarm_Pengumpulan_Kelompok.docx");

const C = { ink: "1D1626", purple: "2E1A47", red: "E94F37", green: "1F4D3A", sub: "5B5266", line: "DDD3E6", meta: "F4F0F8", code: "F7F5F2", note: "FFF6E5", gold: "F2C14E" };
const FONT = "Arial", MONO = "Courier New";
const PAGE_W = 11906, MARGIN = 850, W = PAGE_W - 2 * MARGIN; // A4, 15 mm
const BODY = 19, SMALL = 17, TINY = 15; // half-points

// ---- inline markup: **bold**, `code`, _italic_, [teks](url)
function runs(text, o = {}) {
  const size = o.size || BODY, color = o.color || C.ink;
  const out = [];
  const re = /(\*\*[^*]+\*\*|`[^`]+`|_[^_]+_|\[[^\]]+\]\([^)]+\))/g;
  let last = 0, m;
  const plain = (t, extra = {}) => new TextRun({ text: t, font: FONT, size, color, bold: o.bold, ...extra });
  while ((m = re.exec(text))) {
    if (m.index > last) out.push(plain(text.slice(last, m.index)));
    const t = m[0];
    if (t.startsWith("**")) out.push(plain(t.slice(2, -2), { bold: true }));
    else if (t.startsWith("`")) out.push(new TextRun({ text: t.slice(1, -1), font: MONO, size: size - 2, color }));
    else if (t.startsWith("_")) out.push(plain(t.slice(1, -1), { italics: true }));
    else {
      const [, label, url] = t.match(/\[([^\]]+)\]\(([^)]+)\)/);
      out.push(new ExternalHyperlink({ link: url, children: [new TextRun({ text: label, font: FONT, size, color: C.green, underline: {} })] }));
    }
    last = m.index + t.length;
  }
  if (last < text.length) out.push(plain(text.slice(last)));
  return out;
}
const link = (url) => `[${url}](${url})`;
const P = (text, o = {}) => new Paragraph({ children: runs(text, o), spacing: { after: o.after ?? 80, before: o.before ?? 0, line: 264 }, alignment: o.align, keepNext: o.keepNext });
const H1 = (parts) => new Paragraph({ spacing: { after: 60 }, children: parts.map(([t, col]) => new TextRun({ text: t, font: FONT, size: 34, bold: true, color: col || C.purple })) });
const H2 = (t) => new Paragraph({ keepNext: true, spacing: { before: 200, after: 80 }, border: { bottom: { style: BorderStyle.SINGLE, size: 10, color: C.red, space: 2 } }, children: [new TextRun({ text: t, font: FONT, size: 23, bold: true, color: C.purple })] });
const H3 = (t) => new Paragraph({ keepNext: true, spacing: { before: 120, after: 60 }, children: [new TextRun({ text: t, font: FONT, size: 20, bold: true, color: C.green })] });
const bullet = (t, size = SMALL) => new Paragraph({ numbering: { reference: "dots", level: 0 }, spacing: { after: 30, line: 252 }, children: runs(t, { size }) });
const prompt = (t, bad) => new Paragraph({
  spacing: { before: 40, after: 80, line: 240 }, shading: { type: ShadingType.CLEAR, fill: C.code, color: "auto" },
  border: { left: { style: BorderStyle.SINGLE, size: 18, color: bad ? C.red : C.green, space: 6 } },
  indent: { left: 120, right: 60 }, children: [new TextRun({ text: t, font: MONO, size: 15, color: C.ink })],
});
const tag = (t, fill) => new Paragraph({ spacing: { after: 20 }, children: [new TextRun({ text: ` ${t} `, font: FONT, size: 14, bold: true, color: "FFFFFF", shading: { type: ShadingType.CLEAR, fill, color: "auto" } })] });

const NONE = { style: BorderStyle.NONE, size: 0, color: "FFFFFF" };
const noBorders = { top: NONE, bottom: NONE, left: NONE, right: NONE, insideHorizontal: NONE, insideVertical: NONE };
const cellPad = { top: 60, bottom: 60, left: 100, right: 100 };

// tabel data: header ungu, garis bawah tipis
function dataTable(widthsPct, header, rows, size = SMALL) {
  const widths = widthsPct.map((p) => Math.round((W * p) / 100));
  widths[widths.length - 1] = W - widths.slice(0, -1).reduce((a, b) => a + b, 0);
  const hdr = header ? [new TableRow({ tableHeader: true, children: header.map((h, i) => new TableCell({
    width: { size: widths[i], type: WidthType.DXA }, margins: cellPad, shading: { type: ShadingType.CLEAR, fill: C.purple, color: "auto" },
    borders: { top: NONE, left: NONE, right: NONE, bottom: NONE },
    children: [new Paragraph({ children: [new TextRun({ text: h, font: FONT, size, bold: true, color: "FFFFFF" })] })] })) })] : [];
  const body = rows.map((r) => new TableRow({ cantSplit: true, children: r.map((c, i) => {
    const spec = typeof c === "object" && !Array.isArray(c) ? c : { t: c };
    const lines = Array.isArray(spec.t) ? spec.t : [spec.t];
    return new TableCell({
      width: { size: widths[i], type: WidthType.DXA }, margins: cellPad, rowSpan: spec.rowSpan, verticalAlign: VerticalAlign.TOP,
      shading: spec.fill ? { type: ShadingType.CLEAR, fill: spec.fill, color: "auto" } : undefined,
      borders: { top: NONE, left: NONE, right: NONE, bottom: { style: BorderStyle.SINGLE, size: 4, color: C.line } },
      children: lines.map((l) => new Paragraph({ spacing: { after: 0, line: 240 }, children: runs(l, { size, color: spec.color, bold: spec.bold }) })),
    });
  }) }));
  return new Table({ width: { size: W, type: WidthType.DXA }, columnWidths: widths, layout: TableLayoutType.FIXED, rows: [...hdr, ...body] });
}
// grid tanpa garis (kolom-kolom berisi paragraf apa saja)
function grid(cols, widthsPct, opt = {}) {
  const widths = widthsPct.map((p) => Math.round((W * p) / 100));
  widths[widths.length - 1] = W - widths.slice(0, -1).reduce((a, b) => a + b, 0);
  return new Table({ width: { size: W, type: WidthType.DXA }, columnWidths: widths, layout: TableLayoutType.FIXED, borders: noBorders,
    rows: [new TableRow({ children: cols.map((children, i) => new TableCell({
      width: { size: widths[i], type: WidthType.DXA }, borders: { top: NONE, bottom: NONE, left: NONE, right: NONE },
      margins: opt.pad || { top: 0, bottom: 0, left: i ? 120 : 0, right: i < cols.length - 1 ? 120 : 0 },
      shading: opt.fill ? { type: ShadingType.CLEAR, fill: opt.fill, color: "auto" } : undefined, children })) })] });
}
const px = (dxa) => Math.round((dxa / 1440) * 96);
function image(file, wPct, srcW, srcH, caption) {
  const w = px((W * wPct) / 100), h = Math.round((w * srcH) / srcW);
  return [
    new Paragraph({ alignment: AlignmentType.CENTER, keepNext: true, spacing: { before: 60, after: 20 }, children: [new ImageRun({ type: "png", data: IMG(file), transformation: { width: w, height: h }, altText: { title: caption, description: caption, name: file } })] }),
    new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 100 }, children: runs(caption, { size: TINY, color: C.sub }) }),
  ];
}
function imageCell(file, caption, colPct) {
  const w = px((W * colPct) / 100) - 12, h = Math.round((w * 720) / 1280);
  return [
    new Paragraph({ spacing: { after: 20 }, children: [new ImageRun({ type: "png", data: IMG(file), transformation: { width: w, height: h }, altText: { title: caption, description: caption, name: file } })] }),
    new Paragraph({ spacing: { after: 0 }, children: runs(caption, { size: TINY, color: C.sub }) }),
  ];
}

// ================= HALAMAN 1: LEMBAR PENGUMPULAN =================
const ok = (t) => ({ t: "✓ " + t, color: C.green, bold: true });
const page1 = [
  H1([["Pengumpulan Project — "], ["Night Swarm", C.red], [": Malam Pertama"]]),
  P("Kecerdasan Buatan Generatif untuk Game · Project Video Tutorial Series (Game + GenAI)", { size: SMALL, color: C.sub, after: 60 }),
  H2("Identitas kelompok"),
  grid([
    [P("**Irvan Faturohman** — 5224600093", { size: SMALL, after: 30 }), P("**Daffa Al Qomaro** — 5224600107", { size: SMALL, after: 0 })],
    [P("**Yoas Nevil Sandy Samudra** — 5224600094", { size: SMALL, after: 30 }), P("**Engine:** Unity 6000.3.9f1 (URP 2D)", { size: SMALL, after: 0 })],
  ], [50, 50], { fill: C.meta, pad: { top: 80, bottom: 80, left: 160, right: 160 } }),
  H2("1. Link YouTube Playlist"),
  dataTable([16, 84], null, [[{ t: "**Playlist**", fill: C.purple, color: "FFFFFF" }, link(L.playlist)]]),
  P("", { after: 40 }),
  dataTable([13, 45, 10, 32], ["Episode", "Judul", "Durasi", "Link"], [
    ["Episode 1", "Dari Ide ke Pipeline AI", "5:10", link(L.ep1)],
    ["Episode 2", "Aset Visual & Audio dengan AI", "7:39", link(L.ep2)],
    ["Episode 3", "Kode, Shader, Narasi & Integrasi Unity", "7:05", link(L.ep3)],
    ["Episode 4", "Gameplay Final & Refleksi", "5:46", link(L.ep4)],
    [{ t: "**Total**" }, "", { t: "**25:40**" }, { t: "syarat 25–30 menit, 3–4 episode", color: C.sub }],
  ]),
  H2("2. Link GitHub & build playable"),
  dataTable([28, 72], null, [
    [{ t: "**Repositori (full source)**", fill: C.purple, color: "FFFFFF" }, link(L.github)],
    [{ t: "**Main di browser (WebGL)**", fill: C.purple, color: "FFFFFF" }, link(L.web)],
    [{ t: "**itch.io**", fill: C.purple, color: "FFFFFF" }, link(L.itch)],
    [{ t: "**Build .zip (WebGL + macOS)**", fill: C.purple, color: "FFFFFF" }, link(L.release)],
  ]),
  H2("3. AI Prompt Log Book"),
  P("Terlampir di halaman berikutnya (4 halaman). Juga tersedia di repo: `Docs/PromptLogBook_NightSwarm.pdf`.", { size: SMALL }),
  H2("4. Pemenuhan ketentuan"),
  dataTable([40, 60], ["Ketentuan", "Pemenuhan"], [
    ["Prototype / vertical slice, durasi main 3–5 menit", ok("1 kemah + 1 malam 5 menit; bos di 3:00, fajar di 5:00 (menang/kalah)")],
    ["GenAI minimal 3 dari 4 bagian", ok("4/4: Visual (Figma AI), Narasi (Claude), Audio (ElevenLabs + AudioGen), Code & Shader (Claude)")],
    ["Seri video 3–4 episode, 25–30 menit, satu playlist", ok("4 episode, total 25:40, subtitle Indonesia")],
    ["Repo GitHub + build playable", ok("repo publik, WebGL (GitHub Pages / itch.io), zip WebGL + macOS")],
    ["Prompt Log Book 3–5 halaman", ok("4 halaman: daftar tools, initial vs final prompt, troubleshooting, refleksi")],
  ]),
  H2("5. Peta rubrik penilaian"),
  dataTable([30, 70], ["Kriteria", "Di mana ditunjukkan"], [
    ["Nilai edukasi tutorial (30%)", "Ep1 prinsip prompt & pipeline; Ep2–3 langkah demi langkah dengan prompt asli, kode, dan alasan teknis; setiap kegagalan AI disertai solusinya"],
    ["Integrasi & iterasi GenAI (25%)", "Perbandingan prompt awal vs final (visual, narasi, kode), QC AI-ke-AI (Speech-to-Text), 4 iterasi balancing dengan autopilot; detail di Log Book"],
    ["Playability (25%)", "Game utuh 3–5 menit dengan tujuan, bos, menang/kalah, 4 epilog; diuji otomatis (menang 3:58, 667 kill) dan manual"],
    ["Teknis video & dokumentasi (20%)", "1080p, narasi + subtitle, loudness −16 LUFS; README, Log Book, log prompt per bagian di repo"],
  ]),
  P("Pengungkapan: narasi video memakai suara AI (ElevenLabs \"Janu\", eleven_v4) dari naskah kelompok; suara tokoh game dibuat dengan ElevenLabs Voice Design (bukan kloning suara orang nyata).", { size: TINY, color: C.sub, before: 100 }),
  new Paragraph({ children: [new PageBreak()] }),
];

// ================= LOG BOOK =================
const cmp = (init, initNote, finalLabel, fin) => grid([
  [tag("INITIAL", C.red), prompt(init, true), P(initNote, { size: SMALL })],
  [tag(finalLabel, C.green), prompt(fin, false)],
], [50, 50]);

const logbook = [
  H1([["AI Prompt Log Book — "], ["Night Swarm", C.red], [": Malam Pertama"]]),
  grid([
    [P("**Mata kuliah:** Kecerdasan Buatan Generatif untuk Game — Project Video Tutorial Series", { size: SMALL, after: 30 }),
     P("**Anggota:** Irvan Faturohman (5224600093) · Yoas Nevil Sandy Samudra (5224600094) · Daffa Al Qomaro (5224600107)", { size: SMALL, after: 30 }),
     P("**Game:** vertical slice survivors-like 2D — 1 kemah (dialog bercabang) + 1 malam 5 menit + bos Raja Slime", { size: SMALL, after: 0 })],
    [P("**Tanggal log:** 13 Desember 2026 (Minggu 14)", { size: SMALL, after: 30 }),
     P("**Engine:** Unity 6000.3.9f1, URP 2D · build WebGL & macOS", { size: SMALL, after: 30 }),
     P("**Cakupan GenAI: 4 dari 4** bagian (Visual, Narasi, Audio, Code & Shader)", { size: SMALL, after: 0 })],
  ], [50, 50], { fill: C.meta, pad: { top: 80, bottom: 80, left: 160, right: 160 } }),

  H2("1. Daftar Tools AI yang Dipakai"),
  dataTable([14, 24, 39, 23], ["Bagian", "Tool / Model", "Dipakai untuk", "Output di game"], [
    ["**a) Visual**", "Figma AI `generate_image` — gpt-image-2.5-flare", "13 generasi: 1 prompt awal (ditolak) + 12 prompt final: karakter, NPC, 3 musuh, bos, tile tanah, 6 prop, 9 ikon, 4 efek, key art menu", "17 sprite + 9 ikon + tile + key art (`Resources/Art`)"],
    ["**b) Narasi**", "Claude Code — Claude Opus 5.5", "Lore Hutan Kelam, dialog bercabang Nenek Wira (3 pilihan → berkah yang mengubah stat), bark bos, 4 epilog sesuai hasil run", "`Dialog/nenek_wira.json` (14 node, 4 bark, 4 epilog)"],
    [{ t: "**c) Audio**", rowSpan: 3 }, "ElevenLabs Voice Design + TTS `eleven_multilingual_v2`", "2 suara custom (Nenek Wira, Raja Slime) + suara \"Fajar\" untuk Brann; 22 voice line Bahasa Indonesia; QC dengan Speech-to-Text `scribe_v1`", "`Audio/Voice/*.wav`"],
    ["ElevenLabs Sound Effects & Music", "SFX panah, petir, raungan bos; musik kemah, malam, bos, jingle fajar", "`Audio/SFX`, `Audio/Music`"],
    ["AudioGen Medium & AudioLDM 2 (praktikum audio, Colab T4)", "15 SFX combat (swing, hit, parry, dash, critical) + ambience hutan — dipakai ulang", "`NS_SFX_*_0x.wav`, `NS_AMB_*`"],
    ["**d) Code & Shader**", "Claude Code — Claude Opus 5.5 (+ Unity CLI / Pipeline untuk menjalankan Editor)", "23 skrip C# (±3.400 baris), 2 shader HLSL URP 2D, editor tool import & build, pipeline Python (kurasi gambar, audio, loop musik), smoke test otomatis", "`Assets/Scripts`, `Assets/Shaders`, `Tools/`"],
  ].map((r) => (r.length === 3 ? r : r))),
  P("Tanpa AI (sengaja): SFX UI chiptune (pickup/level-up/klik) disintesis dengan Python karena nada murni pendek lebih presisi dibuat manual; font Press Start 2P & VT323 (SIL OFL).", { size: SMALL, before: 60 }),
  grid([
    imageCell("shot_menu.png", "Menu — key art Figma AI", 33.3),
    imageCell("shot_dialog.png", "Kemah — dialog Claude + suara ElevenLabs", 33.3),
    imageCell("shot_night.png", "Malam — sprite, shader & SFX AI", 33.4),
  ], [33.3, 33.3, 33.4]),

  H2("2. Initial Prompt vs Final Refined Prompt"),
  H3("2.1 Visual — sprite karakter"),
  ...image("fig_knight.png", 80, 1166, 420, "Kiri: hasil prompt awal (sheet ±25 pose, label teks, background putih). Tengah: hasil prompt final (1 pose, palet GDD, background magenta). Kanan: setelah pipeline kurasi → sprite 26×40 px di game."),
  cmp("pixel art knight character for a game",
    "Masalah: pose antar-frame tidak konsisten, ada teks/label, warna di luar palet, background putih sulit dipisah.",
    "FINAL (template)",
    "[subjek + ciri] + \"16-bit pixel art, chunky visible pixels, clean 1-pixel dark outline\" + \"limited palette: #2E1A47, #1F4D3A, #E94F37\" + [pose, facing right, 3/4 top-down] + \"Exactly one character, ~60% of canvas. No text, no labels, no extra poses, no shadow, no ground\" + \"flat solid magenta background (#FF00FF)\""),
  P("Template yang sama dipakai ulang untuk 11 aset lain sehingga gaya konsisten; daftar prompt lengkap di `Docs/prompts/visual_prompts.md`.", { before: 60 }),

  H3("2.2 Narasi — dialog NPC"),
  cmp("Buatkan dialog NPC nenek penyihir untuk game survival malam hari.",
    "Hasil: paragraf 300+ karakter, quest \"3 kristal + altar di gunung\" yang tidak ada di game (overscoping), tanpa pilihan, tanpa tutorial.",
    "FINAL",
    "Peran + konteks GDD + tone \"imut-seram\". Syarat: maks 140 karakter/baris; node awal 3 pilihan yang bertemu lagi; tutorial terselip (XP, Spasi=dash, lingkaran merah bos); node berkah bless_heart / bless_might / bless_magnet; bark ≤70 karakter; 4 epilog; JANGAN menambah quest/lokasi; output JSON persis skema {start, nodes[], barks[], epilogues[]}."),
  P("Hasil final langsung di-_parse_ `JsonUtility` tanpa diketik ulang, dan setiap `id` node sekaligus jadi nama file voice line.", { before: 60 }),

  H3("2.3 Audio — voice, SFX, musik (ElevenLabs)"),
  dataTable([17, 55, 28], ["Aset", "Initial → Final", "Kurasi manual"], [
    ["Suara Nenek Wira", "`\"old woman voice\"` (asumsi awal, suara stok berlogat Amerika) → Voice Design: `\"elderly Indonesian grandmother in her seventies, wise forest witch… warm, slightly raspy and breathy, slow gentle pacing… natural Indonesian accent\"`", "3 preview dianalisis pitch (F0 216–262 Hz); dipilih F0 terendah & jitter tertinggi (paling \"serak\")"],
    ["Suara Raja Slime", "Voice Design: `\"huge comedic slime monster king, very deep, wet, gurgling and bubbly… cartoon villain talking through thick jelly\"`", "ffmpeg: pitch −2 semiton, gema gua, kompresor"],
    ["SFX petir", "`\"A sharp magical lightning bolt striking the ground: bright electric crackle and zap followed by a short punchy thunder crack. No music, no voice.\"` (durasi 1,3 s, prompt_influence 0,6)", "buang hening di awal agar onset instan, loudnorm −14 LUFS"],
    ["Musik malam", "`\"Fast-paced dark fantasy chiptune battle loop… 140 BPM, 16-bit synth bass, square-wave lead… seamless loop, instrumental\"`", "AI tidak benar-benar loop → crossfade ekor-ke-awal 2,5 s (`make_loop.py`)"],
  ]),

  H3("2.4 Code & Shader"),
  cmp("Buatkan game survivors-like di Unity.",
    "Terlalu luas: AI menebak fitur (meta-shop, 3 karakter, save) di luar target 3–5 menit.",
    "FINAL",
    "Vertical slice dari GDD v0.1: 1 karakter (Brann), 4 senjata (Pedang/Panah/Petir/Aura Duri), 5 pasif, 3 musuh + Raja Slime di 3:00, fajar 5:00; tanpa Physics2D (spatial hash grid), object pooling, angka balancing terpusat di GameData.cs, UI dibangun lewat kode, satu MonoBehaviour per file (aman untuk build player)."),
  P("**Shader:** prompt `\"URP 2D unlit sprite shader dengan _Flash (kilat putih saat kena hit lewat MaterialPropertyBlock), _Brightness, dan rim/outline 1 texel dari alpha tetangga\"` → `SpriteFlash.shader`; dipakai agar musuh tetap terbaca di arena gelap.", { before: 60 }),

  H2("3. Log Troubleshooting — saat AI gagal & cara memperbaikinya"),
  ...image("fig_chroma.png", 72, 1060, 460, "Chroma key: mentah dari AI → v1 (hapus semua piksel \"magenta-ish\") ikut melubangi jamur ungu → v2 (flood-fill dari tepi gambar) bersih."),
  dataTable([26, 30, 44], ["Masalah", "Penyebab", "Solusi"], [
    ["AI tidak bisa membuat frame animasi konsisten", "Model gambar tidak menjaga identitas antar-pose", "Minta 1 pose saja; animasi prosedural di kode (bob, squash-stretch, tilt, kilat hit)"],
    ["Tile \"seamless\" tetap punya garis sambungan", "Model tidak menjamin tepi kiri=kanan", "Offset 50% + blend silang manual, digelapkan 18% agar karakter lebih terbaca"],
    ["Smoke test: 5 menit hanya 14 kill", "Pedang menebas ke _arah gerak_; saat mundur, tebasan mengenai udara", "Pedang mengarah ke musuh terdekat dalam jangkauan; hasil tes ulang: 741 kill, menang di 4:19"],
    ["Run terlalu sulit (mati di 0:40)", "Laju spawn 1,3+0,032t ≈ 3× angka GDD menit 1", "0,8+0,022t; HP bos 1.300→950, damage sentuh bos 20→12"],
    ["Cahaya 2D \"mencuci\" suasana malam", "Radius obor 7,5 + api 8 saling tumpuk", "Global 0,42 / kemah 0,24, obor 5,5, api 6,5"],
    ["Kotak dialog jadi cokelat", "Efek `Outline` emas tembus panel alpha 0,95", "Panel alpha 1"],
    ["API ElevenLabs 404 \"voice not found\" padahal ada", "Env var `ELEVENLABS_API_KEY` milik akun lain terbaca lebih dulu", "Skrip mengutamakan file key lokal; key tidak pernah di-commit"],
    ["File musik 46–69 MB", "Filter `loudnorm` ffmpeg mengubah sample rate ke 192 kHz", "Paksa `-ar 44100`; ukuran turun ±4×"],
    ["Kode AI memakai `??` pada komponen Unity", "Objek Unity \"fake null\" tidak aman untuk `??`", "Diganti cek `== null` eksplisit saat review"],
  ]),

  H2("4. Refleksi Penggunaan AI"),
  grid([
    [H3("Yang berhasil"),
      bullet("**Template prompt** (subjek + gaya + palet hex + komposisi + larangan + background chroma) membuat 12 aset bergaya konsisten dalam ±15 menit."),
      bullet("**Output terstruktur** (JSON dialog) memangkas kerja input data; satu `id` menghubungkan teks, logika, dan voice line."),
      bullet("**Tes otomatis** (autopilot + Unity CLI) menemukan bug desain yang tidak terlihat dari membaca kode."),
      bullet("**QC AI-ke-AI**: hasil TTS diperiksa ulang dengan Speech-to-Text (bahasa terdeteksi \"ind\", teks cocok)."),
      H3("Limitasi teknis model"),
      bullet("Gambar 1024 px \"bergaya\" pixel art, bukan pixel art asli: grid tidak rata, perlu downscale + threshold."),
      bullet("Tidak ada konsistensi karakter lintas gambar/pose; sprite sheet tidak bisa dipakai."),
      bullet("Musik AI tidak loop; voice sering melewatkan interjeksi pendek (\"Hm?\")."),
      bullet("LLM bisa \"overscope\" (menambah quest) jika batasan tidak ditulis eksplisit.")],
    [H3("Hak cipta & etika"),
      bullet("Tidak ada prompt yang menyebut judul game, studio, atau seniman tertentu; nama, karakter, dan dunia orisinal dari GDD kelompok."),
      bullet("Suara dibuat dengan **Voice Design** (sintetis dari deskripsi), **bukan kloning** suara orang nyata."),
      bullet("Bobot AudioGen berlisensi CC-BY-NC → aset hanya untuk keperluan non-komersial/kuliah. Hak pakai output Figma AI & ElevenLabs mengikuti ketentuan layanan masing-masing; dicantumkan di kredit game & README."),
      bullet("Penggunaan AI diungkapkan di layar menu, README, dan video."),
      H3("Pembagian kerja manusia vs AI"),
      bullet("AI: generasi aset, draf kode/dialog, eksekusi pipeline."),
      bullet("Manusia (kelompok): konsep & GDD, keputusan desain, kurasi/pemilihan varian, playtest manual, narasi video, verifikasi lisensi.")],
  ], [50, 50]),
  new Paragraph({
    spacing: { before: 120, after: 0, line: 252 }, shading: { type: ShadingType.CLEAR, fill: C.note, color: "auto" },
    border: { top: { style: BorderStyle.SINGLE, size: 6, color: C.gold, space: 4 }, bottom: { style: BorderStyle.SINGLE, size: 6, color: C.gold, space: 4 }, left: { style: BorderStyle.SINGLE, size: 6, color: C.gold, space: 4 }, right: { style: BorderStyle.SINGLE, size: 6, color: C.gold, space: 4 } },
    children: runs("**Catatan metode.** Pipeline dijalankan dengan Claude Code (Claude Opus 5.5) atas instruksi dan kurasi kelompok. Prompt gambar, audio, dan TTS di atas adalah teks yang dikirim apa adanya; prompt final narasi dan kode adalah ringkasan tertulis dari batasan yang dipakai saat penulisan. Pemakaian kredit: 13 generasi Figma AI; ElevenLabs ±3.300 karakter voice line game, 3 SFX, 4 musik, 2 desain suara, dan ±17.300 karakter narasi video (suara \"Janu\", model eleven_v4).", { size: SMALL }),
  }),
];

const doc = new Document({
  title: "Pengumpulan Project — Night Swarm (Lembar Link + AI Prompt Log Book)",
  creator: "Kelompok Night Swarm",
  styles: { default: { document: { run: { font: FONT, size: BODY, color: C.ink } } } },
  numbering: { config: [{ reference: "dots", levels: [{ level: 0, format: LevelFormat.BULLET, text: "•", alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 260, hanging: 180 } } } }] }] },
  sections: [{
    properties: { page: { size: { width: PAGE_W, height: 16838 }, margin: { top: MARGIN, bottom: 794, left: MARGIN, right: MARGIN } } },
    children: [...page1, ...logbook],
  }],
});
Packer.toBuffer(doc).then((b) => { fs.writeFileSync(OUT, b); console.log("wrote", OUT, b.length); });
