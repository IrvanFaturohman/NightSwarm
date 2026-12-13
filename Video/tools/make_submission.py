"""Lembar pengumpulan ethol (PDF) + teks siap tempel, dari Upload/links.json.
Isi link YouTube/itch.io di Upload/links.json, lalu:  python3 Video/tools/make_submission.py"""
import html
import json
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
UP = ROOT / "Upload"
L = json.loads((UP / "links.json").read_text())
CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
DUR = {"ep1": "5:10", "ep2": "7:39", "ep3": "7:05", "ep4": "5:46"}
TITLES = {"ep1": "Dari Ide ke Pipeline AI", "ep2": "Aset Visual & Audio dengan AI",
          "ep3": "Kode, Shader, Narasi & Integrasi Unity", "ep4": "Gameplay Final & Refleksi"}


def link(k):
    v = L.get(k, "")
    return f'<a href="{html.escape(v)}">{html.escape(v)}</a>' if v else '<span class="todo">(belum diisi)</span>'


rows_vid = "".join(f"<tr><td>Episode {k[2]}</td><td>{TITLES[k]}</td><td>{DUR[k]}</td><td>{link(k)}</td></tr>" for k in ["ep1", "ep2", "ep3", "ep4"])
doc = f"""<!DOCTYPE html><html lang="id"><head><meta charset="utf-8"><style>
@page {{ size: A4; margin: 16mm 16mm 14mm; }}
body {{ font-family:"Helvetica Neue",Arial,sans-serif; font-size:10pt; line-height:1.4; color:#1d1626; }}
h1 {{ font-size:17pt; color:#2E1A47; margin:0 0 1mm; }} h1 span {{ color:#E94F37; }}
h2 {{ font-size:11.5pt; color:#2E1A47; border-bottom:1.5px solid #E94F37; padding-bottom:1mm; margin:5mm 0 2mm; }}
table {{ width:100%; border-collapse:collapse; font-size:9.3pt; }}
th {{ background:#2E1A47; color:#fff; text-align:left; padding:1.5mm 2mm; }}
td {{ border-bottom:1px solid #ddd3e6; padding:1.4mm 2mm; vertical-align:top; }}
a {{ color:#1F4D3A; word-break:break-all; }} .todo {{ color:#E94F37; font-weight:700; }}
.meta {{ background:#f4f0f8; padding:3mm 4mm; border-radius:2mm; display:grid; grid-template-columns:1fr 1fr; gap:1mm 6mm; }}
.ok {{ color:#1F4D3A; font-weight:700; }} .sub {{ color:#5b5266; font-size:9pt; }}
</style></head><body>
<h1>Pengumpulan Project — <span>Night Swarm</span>: Malam Pertama</h1>
<div class="sub">Kecerdasan Buatan Generatif untuk Game · Project Video Tutorial Series (Game + GenAI)</div>
<h2>Identitas kelompok</h2>
<div class="meta"><div><b>Irvan Faturohman</b> — 5224600093</div><div><b>Yoas Nevil Sandy Samudra</b> — 5224600094</div>
<div><b>Daffa Al Qomaro</b> — 5224600107</div><div><b>Engine:</b> Unity 6000.3.9f1 (URP 2D)</div></div>

<h2>1. Link YouTube Playlist</h2>
<table><tr><th style="width:16%">Playlist</th><td colspan="3">{link("playlist")}</td></tr></table>
<table style="margin-top:2mm"><tr><th>Episode</th><th>Judul</th><th>Durasi</th><th>Link</th></tr>{rows_vid}
<tr><td colspan="2"><b>Total</b></td><td><b>25:40</b></td><td class="sub">syarat 25–30 menit, 3–4 episode</td></tr></table>

<h2>2. Link GitHub &amp; build playable</h2>
<table><tr><th style="width:26%">Repositori (full source)</th><td>{link("github")}</td></tr>
<tr><th>Main di browser (WebGL)</th><td>{link("web")}</td></tr>
<tr><th>itch.io</th><td>{link("itch")}</td></tr>
<tr><th>Build .zip (WebGL + macOS)</th><td>{link("release")}</td></tr></table>

<h2>3. AI Prompt Log Book</h2>
<table><tr><th style="width:26%">File</th><td><b>PromptLogBook_NightSwarm.pdf</b> (4 halaman, dilampirkan) · juga di repo: <span class="sub">Docs/PromptLogBook_NightSwarm.pdf</span></td></tr></table>

<h2>4. Pemenuhan ketentuan</h2>
<table><tr><th>Ketentuan</th><th>Pemenuhan</th></tr>
<tr><td>Prototype / vertical slice, durasi main 3–5 menit</td><td class="ok">✓ 1 kemah + 1 malam 5 menit; bos di 3:00, fajar di 5:00 (menang/kalah)</td></tr>
<tr><td>GenAI minimal 3 dari 4 bagian</td><td class="ok">✓ 4/4: Visual (Figma AI), Narasi (Claude), Audio (ElevenLabs + AudioGen), Code &amp; Shader (Claude)</td></tr>
<tr><td>Seri video 3–4 episode, 25–30 menit, satu playlist</td><td class="ok">✓ 4 episode, total 25:40, subtitle Indonesia</td></tr>
<tr><td>Repo GitHub + build playable</td><td class="ok">✓ repo publik, WebGL (GitHub Pages / itch.io), zip WebGL + macOS</td></tr>
<tr><td>Prompt Log Book 3–5 halaman</td><td class="ok">✓ 4 halaman: daftar tools, initial vs final prompt, troubleshooting, refleksi</td></tr></table>

<h2>5. Peta rubrik penilaian</h2>
<table><tr><th style="width:32%">Kriteria</th><th>Di mana ditunjukkan</th></tr>
<tr><td>Nilai edukasi tutorial (30%)</td><td>Ep1 prinsip prompt &amp; pipeline; Ep2–3 langkah demi langkah dengan prompt asli, kode, dan alasan teknis; setiap kegagalan AI disertai solusinya</td></tr>
<tr><td>Integrasi &amp; iterasi GenAI (25%)</td><td>Perbandingan prompt awal vs final (visual, narasi, kode), QC AI-ke-AI (Speech-to-Text), 4 iterasi balancing dengan autopilot; detail di Log Book</td></tr>
<tr><td>Playability (25%)</td><td>Game utuh 3–5 menit dengan tujuan, bos, menang/kalah, 4 epilog; diuji otomatis (menang 3:58, 667 kill) dan manual</td></tr>
<tr><td>Teknis video &amp; dokumentasi (20%)</td><td>1080p, narasi + subtitle, loudness −16 LUFS; README, Log Book, log prompt per bagian di repo</td></tr></table>
<p class="sub" style="margin-top:4mm">Pengungkapan: narasi video memakai suara AI (ElevenLabs "Janu", eleven_v4) dari naskah kelompok; suara tokoh game dibuat dengan ElevenLabs Voice Design (bukan kloning suara orang nyata).</p>
</body></html>"""
out_html = UP / "ethol" / "Pengumpulan_NightSwarm.html"
out_html.write_text(doc, encoding="utf-8")
subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--no-pdf-header-footer",
                f"--print-to-pdf={UP / 'ethol' / 'Pengumpulan_NightSwarm.pdf'}", out_html.as_uri()], capture_output=True)

# versi 1 halaman + Log Book -> satu PDF untuk ethol (hanya menerima 1 file)
one = UP / "ethol" / "_pengumpulan_1hal.html"
one.write_text(doc.replace("<style>", "<style>\nhtml{zoom:0.8}", 1), encoding="utf-8")
one_pdf = UP / "ethol" / "_pengumpulan_1hal.pdf"
subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--no-pdf-header-footer", f"--print-to-pdf={one_pdf}", one.as_uri()], capture_output=True)
subprocess.run(["pdfunite", str(one_pdf), str(ROOT / "Docs" / "PromptLogBook_NightSwarm.pdf"), str(UP / "ethol" / "NightSwarm_Pengumpulan_Kelompok.pdf")], check=True)
one.unlink(); one_pdf.unlink()

txt = f"""Pengumpulan Project Video Tutorial Series — Kelompok Night Swarm
Irvan Faturohman (5224600093), Yoas Nevil Sandy Samudra (5224600094), Daffa Al Qomaro (5224600107)

Game: Night Swarm: Malam Pertama (survivors-like 2D, Unity 6). GenAI 4/4 bagian: Visual (Figma AI), Narasi & Kode/Shader (Claude Code), Audio (ElevenLabs + AudioGen).

1. YouTube playlist (4 episode, 25:40): {L.get('playlist') or '[ISI LINK PLAYLIST]'}
2. GitHub (full source): {L['github']}
   Main di browser: {L['web']}
   itch.io: {L.get('itch') or '[ISI LINK ITCH.IO]'}
   Build .zip: {L['release']}
3. AI Prompt Log Book: terlampir (PromptLogBook_NightSwarm.pdf)
"""
(UP / "ethol" / "teks_pengumpulan.txt").write_text(txt, encoding="utf-8")
print(txt)
