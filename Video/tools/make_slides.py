"""Render slide visual video (1920x1080 PNG) dari HTML lewat Chrome headless.
Jalankan dari folder Project_WGAI_NightSwarm:  python3 Video/tools/make_slides.py [id ...]"""
import html
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Video" / "slides"
TMP = ROOT / "Video" / "tmp" / "slides_html"
OUT.mkdir(parents=True, exist_ok=True)
TMP.mkdir(parents=True, exist_ok=True)
CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
A = (ROOT / "Video" / "assets").as_uri()
RAW = (ROOT / "ai_raw").as_uri()
ART = (ROOT / "NightSwarm/Assets/Resources/Art").as_uri()
DOC = (ROOT / "Docs/img").as_uri()
FONTS = (ROOT / "NightSwarm/Assets/Resources/Fonts").as_uri()

CSS = f"""
@font-face {{ font-family: P2P; src: url('{FONTS}/PressStart2P-Regular.ttf'); }}
@font-face {{ font-family: VT; src: url('{FONTS}/VT323-Regular.ttf'); }}
* {{ box-sizing: border-box; margin: 0; padding: 0; }}
html, body {{ width: 1920px; height: 1080px; overflow: hidden; }}
html {{ background: #120a1d; }} html:has(body.clear) {{ background: transparent; }}
body {{ background: radial-gradient(ellipse at 70% 10%, #3a1f5c 0%, #1a1029 55%, #120a1d 100%);
  color: #f3ead7; font-family: "Helvetica Neue", Arial, sans-serif; font-size: 38px; line-height: 1.35;
  padding: 80px 110px 200px; display: flex; flex-direction: column; }}
body.clear {{ background: transparent; }}
h1 {{ font-family: P2P; font-size: 44px; color: #f2c14e; margin-bottom: 46px; line-height: 1.3; text-shadow: 4px 4px 0 #000; }}
h1 small {{ display:block; font-family: "Helvetica Neue", Arial; font-size: 30px; color: #c9b8dc; margin-top: 14px; text-shadow:none; font-weight: 400; }}
.ep {{ position: absolute; right: 60px; bottom: 36px; font-family: P2P; font-size: 18px; color: #7d6a96; }}
.row {{ display: flex; gap: 48px; align-items: center; flex: 1; min-height: 0; }}
.col {{ display: flex; flex-direction: column; gap: 22px; flex: 1; min-width: 0; }}
.box {{ background: rgba(20,10,35,.85); border: 3px solid #f2c14e; border-radius: 10px; padding: 28px 34px; }}
.box.green {{ border-color: #5fbf7f; }} .box.red {{ border-color: #E94F37; }} .box.cyan {{ border-color: #4CC9F0; }}
.tag {{ display: inline-block; font-family: P2P; font-size: 20px; padding: 8px 14px; border-radius: 6px; margin-bottom: 14px; color: #120a1d; }}
.t-red {{ background: #E94F37; color:#fff }} .t-green {{ background: #5fbf7f; }} .t-gold {{ background:#f2c14e }} .t-cyan {{ background:#4CC9F0 }}
.mono {{ font-family: Menlo, monospace; font-size: 27px; line-height: 1.45; white-space: pre-wrap; }}
pre.code {{ font-family: Menlo, monospace; font-size: 24px; line-height: 1.42; background: #0e0818; border: 2px solid #3d2a57;
  border-radius: 10px; padding: 26px 30px; white-space: pre; overflow: hidden; color: #e6dcf2; }}
.k {{ color: #ff7ab8; }} .s {{ color: #9ee59e; }} .c {{ color: #7d6a96; font-style: italic; }} .n {{ color: #f2c14e; }}
img.px {{ image-rendering: pixelated; }}
.fig {{ display:flex; flex-direction:column; align-items:center; gap: 14px; }}
.fig img {{ max-width: 100%; border-radius: 8px; box-shadow: 0 10px 30px rgba(0,0,0,.5); }}
.cap {{ font-size: 28px; color: #c9b8dc; text-align: center; }}
ul.b {{ list-style: none; display:flex; flex-direction:column; gap: 26px; }}
ul.b li {{ padding-left: 54px; position: relative; }}
ul.b li::before {{ content: "▸"; position: absolute; left: 0; color: #E94F37; }}
.hl1 {{ background: #4CC9F033; border-bottom: 3px solid #4CC9F0; }} .hl2 {{ background: #f2c14e33; border-bottom: 3px solid #f2c14e; }}
.hl3 {{ background: #E94F3733; border-bottom: 3px solid #E94F37; }} .hl4 {{ background: #5fbf7f33; border-bottom: 3px solid #5fbf7f; }}
.hl5 {{ background: #b07cff33; border-bottom: 3px solid #b07cff; }} .hl6 {{ background: #ff7ab833; border-bottom: 3px solid #ff7ab8; }}
.flow {{ display:flex; align-items:center; gap: 18px; justify-content: center; }}
.node {{ background: #2E1A47; border: 3px solid #f2c14e; border-radius: 12px; padding: 22px 26px; text-align:center; font-size: 30px; min-width: 220px; }}
.node b {{ display:block; font-family: P2P; font-size: 18px; color: #f2c14e; margin-bottom: 10px; }}
.arrow {{ font-size: 54px; color: #E94F37; }}
table {{ border-collapse: collapse; width: 100%; font-size: 31px; }}
td, th {{ border-bottom: 2px solid #3d2a57; padding: 16px 18px; text-align: left; vertical-align: top; }}
th {{ font-family: P2P; font-size: 18px; color: #f2c14e; }}
"""

C = """<span class="c">{}</span>"""


def page(body, ep="", cls=""):
    return f"<!DOCTYPE html><html><head><meta charset='utf-8'><style>{CSS}</style></head><body class='{cls}'>{body}<div class='ep'>{ep}</div></body></html>"


def code(src):
    """Highlight sederhana (komentar, string, kata kunci) — cukup untuk slide.
    Pakai penanda \x01..\x02 agar regex berikutnya tidak menyentuh markup span."""
    import re
    kw = r"\b(def|return|if|for|foreach|in|not|import|from|public|static|void|var|float|int|bool|half|half4|float2|continue|new|true|false|class|out|while)\b"
    out = []
    for line in src.split("\n"):
        m = re.search(r"(//|#(?!pragma|include)).*$", line)
        body, tail = (line[:m.start()], line[m.start():]) if m else (line, "")
        parts = re.split(r'("[^"]*")', body)
        res = []
        for i, part in enumerate(parts):
            if i % 2:
                res.append("\x01s\x02" + html.escape(part) + "\x03")
            else:
                e = html.escape(part, quote=False)
                e = re.sub(kw, "\x01k\x02\\1\x03", e)
                e = re.sub(r"\b(\d+\.?\d*f?)\b", "\x01n\x02\\1\x03", e)
                res.append(e)
        e = "".join(res)
        if tail:
            e += "\x01c\x02" + html.escape(tail, quote=False) + "\x03"
        e = re.sub("\x01(\\w)\x02", r'<span class="\1">', e).replace("\x03", "</span>")
        out.append(e)
    return "<pre class='code'>" + "\n".join(out) + "</pre>"


S = {}  # id -> (html_body, ep, transparent)


def slide(sid, body, ep="", clear=False):
    S[sid] = (body, ep, clear)


# ---------------------------------------------------------------- EPISODE 1
E1 = "EPISODE 1 · IDE & PIPELINE AI"
slide("e1_title", f"""<div style="flex:1;display:flex;flex-direction:column;justify-content:flex-end;padding-bottom:40px">
<div style="background:rgba(10,5,20,.78);padding:40px 50px;border-left:10px solid #E94F37;width:fit-content">
<div style="font-family:P2P;font-size:64px;color:#f3ead7;text-shadow:5px 5px 0 #000">NIGHT SWARM</div>
<div style="font-size:44px;margin-top:22px;color:#f2c14e">Membuat Game dengan Generative AI</div>
<div style="font-size:32px;margin-top:10px;color:#c9b8dc">Episode 1 — Dari Ide ke Pipeline AI</div></div></div>""", clear=True)
slide("e1_team", f"""<h1>Kelompok Night Swarm<small>Kecerdasan Buatan Generatif untuk Game — Project Video Tutorial Series</small></h1>
<div class="row" style="align-items:flex-start;gap:36px">
{''.join(f'<div class="box" style="flex:1;text-align:center"><div style="font-size:40px;font-weight:700;margin-bottom:12px">{n}</div><div class="mono" style="color:#f2c14e">{r}</div></div>' for n, r in [("Irvan Faturohman","5224600093"),("Yoas Nevil Sandy Samudra","5224600094"),("Daffa Al Qomaro","5224600107")])}
</div>
<div class="flow" style="margin-top:50px">
{''.join(f'<div class="node"><b>EP {i}</b>{t}</div>' + ('<div class="arrow">›</div>' if i < 4 else '') for i, t in [(1,"Ide, GDD &amp;<br>pipeline AI"),(2,"Aset visual<br>&amp; audio"),(3,"Kode, shader,<br>narasi, Unity"),(4,"Gameplay<br>&amp; refleksi")])}
</div>""", E1)
slide("e1_concept", f"""<h1>Night Swarm: Malam Pertama<small>Survivors-like 2D · vertical slice 3–5 menit · Unity 6 URP 2D</small></h1>
<div class="row"><div class="fig" style="flex:1.1"><img src="{ART}/UI/keyart.png" style="width:100%"></div>
<div class="col" style="flex:1">
<div class="node" style="text-align:left"><b>KEMAH</b>Bicara dengan Nenek Wira, pilih 1 berkah</div>
<div class="arrow" style="text-align:center">⌄</div>
<div class="node" style="text-align:left"><b>MALAM · 5 MENIT</b>Senjata otomatis, kumpulkan XP, pilih upgrade</div>
<div class="arrow" style="text-align:center">⌄</div>
<div class="node" style="text-align:left;border-color:#E94F37"><b style="color:#E94F37">3:00 · RAJA SLIME</b>Kalahkan bos atau bertahan sampai fajar</div>
</div></div>""", E1)
slide("e1_gdd", f"""<h1>GDD v0.1 = konteks untuk setiap AI<small>Dokumen desain dari Workshop 3: pilar desain, senjata, musuh, bos, palet warna</small></h1>
<div class="row" style="gap:28px">{''.join(f'<div class="fig" style="flex:1"><img src="{A}/gdd-{i}.png" style="height:760px;width:auto"></div>' for i in (1, 2, 3))}</div>""", E1)
slide("e1_four", f"""<h1>4 dari 4 bagian memakai GenAI<small>Syarat tugas: minimal 3 dari 4</small></h1>
<div class="row" style="align-items:stretch;gap:30px">
{''.join(f'<div class="box {c}" style="flex:1"><span class="tag {t}">{h}</span><div style="font-size:40px;font-weight:700;margin:10px 0 18px">{tool}</div><div style="font-size:30px;color:#d8cce6">{d}</div></div>' for h, tool, d, c, t in [
("VISUAL","Figma AI","Sprite karakter, musuh, bos, NPC, tile, prop, ikon, efek, key art","cyan","t-cyan"),
("NARASI","Claude Code","Lore, dialog bercabang (JSON), bark bos, 4 epilog","","t-gold"),
("AUDIO","ElevenLabs<br>+ AudioGen","Suara tokoh (Voice Design + TTS), SFX, musik, ambience","green","t-green"),
("CODE &amp; SHADER","Claude Code","23 skrip C#, 2 shader HLSL URP 2D, pipeline Python, uji otomatis","red","t-red")])}
</div>""", E1)
slide("e1_pipeline", f"""<h1>Pipeline aset yang bisa diulang</h1>
<div class="flow" style="flex:1;flex-wrap:nowrap">
{''.join(f'<div class="node" style="min-width:0;flex:1;padding:30px 18px"><b>{i}</b>{t}</div>' + ('<div class="arrow">›</div>' if i != '5' else '') for i, t in [
("1","Prompt<br><span style='font-size:24px;color:#c9b8dc'>dicatat di Docs/prompts</span>"),
("2","Output mentah<br><span style='font-size:24px;color:#c9b8dc'>disimpan di ai_raw/</span>"),
("3","Skrip kurasi<br><span style='font-size:24px;color:#c9b8dc'>Python: key, potong, downscale, loudnorm</span>"),
("4","Assets/<br>Resources<br><span style='font-size:24px;color:#c9b8dc'>+ importer otomatis</span>"),
("5","Game<br><span style='font-size:24px;color:#c9b8dc'>dimuat saat runtime</span>")])}
</div>
<div class="cap" style="font-size:32px">Aset dibuat ulang → cukup jalankan pipeline lagi, tanpa setting manual</div>""", E1)
slide("e1_principles", f"""<h1>3 prinsip prompt</h1>
<div class="row" style="align-items:center;gap:36px">
{''.join(f'<div class="box {c}" style="flex:1;display:flex;flex-direction:column;gap:30px;font-size:40px;min-height:520px"><div style="font-family:P2P;font-size:30px;color:#f2c14e">{n}. {h}</div><div>{d}</div><div class="mono" style="font-size:28px;color:#c9b8dc">{ex}</div></div>' for n, h, d, ex, c in [
(1,"Konteks","Peran AI + dunia game (dari GDD)","\"Kamu penulis narasi game. Tone: fantasi gelap, imut-seram.\"",""),
(2,"Batasan","Ukuran, palet, panjang, larangan","\"Maks 140 karakter per baris. JANGAN menambah quest.\"","red"),
(3,"Format output","Langsung bisa dipakai","\"Background magenta #FF00FF\" / \"Output JSON persis skema ini\"","green")])}
</div>""", E1)
slide("e1_next", """<div style="flex:1;display:flex;flex-direction:column;justify-content:center;align-items:center;gap:30px">
<div style="font-family:P2P;font-size:30px;color:#c9b8dc">BERIKUTNYA</div>
<div style="font-family:P2P;font-size:52px;color:#f2c14e;text-align:center;line-height:1.4">Episode 2<br>Aset Visual &amp; Audio</div></div>""", E1)

# ---------------------------------------------------------------- EPISODE 2
E2 = "EPISODE 2 · ASET VISUAL & AUDIO"
sprites = ["Characters/brann", "Characters/nenek_wira", "Enemies/slime", "Enemies/bat", "Enemies/skeleton", "Enemies/slime_king",
           "FX/campfire", "FX/chest", "FX/xp_gem", "FX/arrow"]
slide("e2_title", f"""<div style="flex:1;display:flex;flex-direction:column;justify-content:flex-end;padding-bottom:40px">
<div style="background:rgba(10,5,20,.78);padding:40px 50px;border-left:10px solid #4CC9F0;width:fit-content">
<div style="font-family:P2P;font-size:58px;color:#f3ead7;text-shadow:5px 5px 0 #000">NIGHT SWARM</div>
<div style="font-size:40px;margin-top:20px;color:#f2c14e">Episode 2 — Membuat Aset Visual &amp; Audio dengan AI</div></div></div>""", clear=True)
slide("e2_sprites", f"""<h1>Semua sprite final<small>Figma AI → pipeline kurasi → pixel art 32 PPU</small></h1>
<div style="flex:1;display:flex;flex-wrap:wrap;gap:40px 60px;align-items:flex-end;justify-content:center;align-content:center">
{''.join(f'<img class="px" src="{ART}/{p}.png" style="height:{h}px">' for p, h in zip(sprites, [240,260,130,130,230,420,180,150,90,60]))}
</div>""", E2)
slide("e2_initial", f"""<h1>Prompt awal<small>Sprite karakter Brann — iterasi 1</small></h1>
<div class="row"><div class="col" style="flex:.9"><span class="tag t-red">INITIAL PROMPT</span>
<div class="box red mono" style="font-size:40px">pixel art knight character for a game</div>
<ul class="b" style="font-size:32px;margin-top:20px"><li>Puluhan pose dalam satu lembar</li><li>Label teks &amp; palet ikut tergambar</li><li>Background putih, warna di luar palet GDD</li><li>Tiap pose seperti karakter berbeda</li></ul></div>
<div class="fig" style="flex:1.1"><img src="{RAW}/01_knight_initial.png" style="height:820px"></div></div>""", E2)
slide("e2_refined", f"""<h1>Prompt final (template)</h1>
<div class="row"><div class="col" style="flex:1.35"><span class="tag t-green">FINAL PROMPT</span>
<div class="box green mono" style="font-size:25px;line-height:1.55"><span class="hl1">A single game sprite of Brann, a short stocky young knight with a round steel helmet with a small red plume, dark purple cape, holding a short sword, cute chibi proportions.</span> <span class="hl2">16-bit pixel art, chunky visible pixels, clean 1-pixel dark outline,</span> <span class="hl3">limited palette: dark purple #2E1A47, deep forest green #1F4D3A, steel grey, blood-moon red #E94F37 accents.</span> <span class="hl4">Full body, facing right, idle standing pose, 3/4 top-down view.</span> <span class="hl5">Exactly one character, centered, about 60% of the canvas.</span> <span class="hl6">No text, no labels, no extra poses, no shadow, no ground.</span> <span class="hl3" style="background:#ff00ff44;border-color:#ff00ff">Isolated on a perfectly flat solid magenta background (#FF00FF).</span></div>
<div style="display:flex;flex-wrap:wrap;gap:12px 26px;font-size:24px"><span class="hl1">subjek</span><span class="hl2">gaya</span><span class="hl3">palet</span><span class="hl4">pose/kamera</span><span class="hl5">komposisi</span><span class="hl6">larangan</span><span style="border-bottom:3px solid #ff00ff">latar chroma key</span></div></div>
<div class="fig" style="flex:.8"><img src="{RAW}/02_knight_refined.png" style="height:760px"></div></div>""", E2)
raws = ["03_slime", "04_bat", "05_skeleton", "06_slime_king", "07_nenek_wira", "08_ground", "09_props", "10_icons", "11_fx", "12_keyart"]
slide("e2_montage", f"""<h1>Satu template, sebelas aset<small>Hanya bagian subjek yang diganti</small></h1>
<div style="flex:1;display:grid;grid-template-columns:repeat(5,1fr);gap:22px;align-content:center">
{''.join(f'<div class="fig"><img src="{RAW}/{r}.png" style="height:330px;width:330px;object-fit:cover"><div class="cap" style="font-size:22px">{r[3:]}</div></div>' for r in raws)}
</div>""", E2)
slide("e2_chroma", f"""<h1>Kurasi 1: hapus latar magenta</h1>
<div class="row" style="align-items:flex-start"><div class="fig" style="flex:1.1"><img src="{DOC}/fig_chroma.png" style="width:100%">
<div class="cap">mentah dari AI &nbsp;·&nbsp; <span style="color:#E94F37">v1: semua piksel magenta dihapus</span> &nbsp;·&nbsp; <span style="color:#5fbf7f">v2: flood fill dari tepi</span></div></div>
<div style="flex:1">{code('''mag = np.clip(np.minimum(r, b) - g, 0, 1)
# v1 (gagal): alpha[mag > 0.45] = 0
#   -> tudung jamur ungu ikut bolong
# v2: hanya magenta yang TERHUBUNG ke tepi
near = mag > 0.45
lab, _ = ndimage.label(near)
border = np.unique(np.concatenate(
    [lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
bg = np.isin(lab, border[border > 0])
alpha[bg] = 0.0''')}</div></div>""", E2)
slide("e2_pixel", f"""<h1>Kurasi 2: jadikan pixel art asli</h1>
<div class="row"><div class="fig" style="flex:1"><img class="px" src="{A}/zoom_raw.png" style="height:640px"><div class="cap">Output AI 1024 px diperbesar:<br>"piksel" tidak sejajar grid</div></div>
<div class="arrow">›</div>
<div class="fig" style="flex:1"><img class="px" src="{A}/zoom_sprite.png" style="height:640px"><div class="cap">Setelah downscale BOX + ambang alpha:<br>sprite 26×40 px, import Point / 32 PPU</div></div></div>""", E2)
slide("e2_anim", f"""<h1>Kegagalan AI: konsistensi antar-pose</h1>
<div class="row"><div class="fig" style="flex:1"><img src="{RAW}/01_knight_initial.png" style="height:760px"></div>
<div class="col" style="flex:1"><div class="box red">Model gambar belum bisa menjaga satu karakter tetap sama di banyak frame → lembar ini tidak bisa jadi animasi.</div>
<div class="box green">Solusi: <b>1 pose</b> dari AI + <b>animasi prosedural</b> di kode:<ul class="b" style="margin-top:18px;font-size:32px"><li>memantul (bob) saat berjalan</li><li>squash &amp; stretch</li><li>miring sesuai arah gerak</li><li>kilat putih saat terkena serangan</li></ul></div></div></div>""", E2)
slide("e2_tile", f"""<h1>Tile tanah "seamless"<small>Zoom ke titik temu 4 tile (2×2)</small></h1>
<div class="row"><div class="fig" style="flex:1;position:relative"><img class="px" src="{A}/tile_raw_seam.png" style="height:640px">
<div class="cap">Mentah: selisih warna di tepi ≈ 3,7× rata-rata<br>→ pola kotak-kotak saat diulang di arena</div></div>
<div class="arrow">›</div>
<div class="fig" style="flex:1"><img class="px" src="{A}/tile_fixed_seam.png" style="height:640px"><div class="cap">Offset 50% + blend silang,<br>digelapkan 18% agar karakter terbaca</div></div></div>""", E2)
slide("e2_voice", f"""<h1>Suara Nenek Wira: Voice Design<small>Suara baru dari deskripsi teks — bukan kloning suara orang nyata</small></h1>
<div class="row" style="align-items:flex-start"><div class="col" style="flex:.85"><span class="tag t-green">VOICE DESIGN PROMPT</span>
<div class="box green mono" style="font-size:26px">elderly Indonesian grandmother in her seventies, wise forest witch who guards a campfire. warm, slightly raspy and breathy, slow gentle pacing, kind but mysterious. natural Indonesian accent</div></div>
<div class="fig" style="flex:1.15"><img src="{A}/chart_pitch.png" style="width:100%"><div class="cap">3 preview → dipilih <b style="color:#f2c14e">Preview 3</b>: nada paling rendah &amp; paling serak</div></div></div>""", E2)
slide("e2_king", f"""<h1>Suara Raja Slime<small>Voice Design "monster slime raksasa, berat, berlendir" + olahan ffmpeg</small></h1>
<div class="fig"><img src="{A}/chart_wave.png" style="width:1500px"></div>
<div class="box mono" style="font-size:25px;margin-top:26px">asetrate=44100*0.89, aresample=44100, atempo=1.12, aecho=0.8:0.6:60:0.25, acompressor, loudnorm=I=-16</div>""", E2)
slide("e2_sfx", f"""<h1>Efek suara &amp; musik</h1>
<div class="row" style="align-items:flex-start;gap:40px"><div class="col" style="flex:1.1">
<table><tr><th>Aset</th><th>Sumber · prompt</th></tr>
<tr><td>Tebas, pukul, parry, dash</td><td>AudioGen (praktikum audio)</td></tr>
<tr><td>Petir · 1,3 s</td><td class="mono" style="font-size:22px">"sharp magical lightning bolt… electric crackle… short punchy thunder crack. No music, no voice."</td></tr>
<tr><td>Raungan bos · 2,6 s</td><td>ElevenLabs Sound Effects</td></tr>
<tr><td>Musik kemah / malam / bos / fajar</td><td class="mono" style="font-size:22px">"Fast-paced dark fantasy chiptune battle loop… 140 BPM… seamless loop, instrumental"</td></tr></table></div>
<div class="col" style="flex:.9"><div class="box red">Musik AI <b>tidak benar-benar loop</b> → sambungan terdengar patah</div>
<svg viewBox="0 0 700 260" style="width:100%"><rect x="0" y="40" width="470" height="70" fill="#4CC9F0" opacity=".85"/><text x="20" y="85" fill="#120a1d" font-size="30">lagu (badan)</text>
<polygon points="470,40 600,110 470,110" fill="#4CC9F0" opacity=".85"/><polygon points="470,160 600,160 600,230" fill="#5fbf7f"/><rect x="600" y="160" width="100" height="70" fill="#5fbf7f"/>
<text x="400" y="205" fill="#f3ead7" font-size="26">awal lagu</text><text x="430" y="30" fill="#f2c14e" font-size="26">crossfade 2,5 s</text></svg>
<div class="cap">Ekor lagu di-crossfade ke awalnya (equal-power)</div></div></div>""", E2)
slide("e2_stt", f"""<h1>Quality check: AI memeriksa AI<small>Hasil TTS ditranskrip ulang dengan ElevenLabs Speech-to-Text</small></h1>
<div id="stt" class="col" style="gap:30px">__STT__</div>""", E2)
slide("e2_size", """<h1>Bug pipeline: file musik membengkak</h1>
<div class="row"><div class="box red" style="flex:1;text-align:center"><div style="font-family:P2P;font-size:64px;color:#E94F37">69 MB</div><div style="margin-top:20px">NS_MUS_Night.wav<br>setelah loudnorm</div><div class="mono" style="margin-top:20px;font-size:28px">192.000 Hz</div></div>
<div class="arrow">›</div>
<div class="box green" style="flex:1;text-align:center"><div style="font-family:P2P;font-size:64px;color:#5fbf7f">15 MB</div><div style="margin-top:20px">tambah <span class="mono">-ar 44100</span></div><div class="mono" style="margin-top:20px;font-size:28px">44.100 Hz</div></div></div>
<div class="cap" style="font-size:32px;margin-top:30px">Filter loudnorm ffmpeg diam-diam menaikkan sample rate ke 192 kHz</div>""", E2)
slide("e2_next", """<div style="flex:1;display:flex;flex-direction:column;justify-content:center;align-items:center;gap:30px">
<div style="font-family:P2P;font-size:30px;color:#c9b8dc">BERIKUTNYA</div>
<div style="font-family:P2P;font-size:50px;color:#f2c14e;text-align:center;line-height:1.4">Episode 3<br>Kode, Shader, Narasi<br>&amp; Integrasi Unity</div></div>""", E2)

# ---------------------------------------------------------------- EPISODE 3
E3 = "EPISODE 3 · KODE, SHADER, NARASI"
slide("e3_title", """<div style="flex:1;display:flex;flex-direction:column;justify-content:flex-end;padding-bottom:40px">
<div style="background:rgba(10,5,20,.78);padding:40px 50px;border-left:10px solid #f2c14e;width:fit-content">
<div style="font-family:P2P;font-size:58px;color:#f3ead7;text-shadow:5px 5px 0 #000">NIGHT SWARM</div>
<div style="font-size:40px;margin-top:20px;color:#f2c14e">Episode 3 — Kode, Shader, Narasi &amp; Integrasi Unity</div></div></div>""", clear=True)
slide("e3_prompt", """<h1>Prompt kode: luas vs terarah</h1>
<div class="row" style="align-items:stretch"><div class="col" style="flex:.8"><span class="tag t-red">INITIAL</span><div class="box red mono" style="font-size:34px">Buatkan game survivors-like di Unity.</div>
<div style="font-size:31px;color:#d8cce6">→ AI merancang toko upgrade, 3 karakter, sistem save… di luar target 3–5 menit</div></div>
<div class="col" style="flex:1.2"><span class="tag t-green">FINAL</span><div class="box green" style="font-size:29px"><ul class="b" style="gap:14px">
<li>Vertical slice dari GDD v0.1: 1 karakter (Brann)</li><li>4 senjata, 5 pasif, 3 musuh + Raja Slime di 3:00, fajar 5:00</li>
<li>Tanpa Physics2D → spatial hash grid</li><li>Object pooling untuk musuh, XP, partikel</li><li>Semua angka balancing di <span class="mono" style="font-size:26px">GameData.cs</span></li>
<li>UI dibangun lewat kode</li><li>Satu MonoBehaviour per file (aman untuk build)</li></ul></div></div></div>""", E3)
slide("e3_arch", """<h1>Arsitektur</h1>
<div style="flex:1;display:flex;flex-direction:column;align-items:center;gap:36px;justify-content:center">
<div class="node" style="border-color:#E94F37;font-size:34px"><b style="color:#E94F37">GameManager</b>Menu → Kemah → Malam → Hasil</div>
<div style="font-size:50px;color:#E94F37">⌄</div>
<div style="display:grid;grid-template-columns:repeat(4,1fr);gap:26px;width:100%">
""" + "".join(f'<div class="node" style="min-width:0"><b>{a}</b><span style="font-size:26px">{b}</span></div>' for a, b in [
    ("Player", "gerak, dash, HP"), ("EnemyManager", "spawn, pool, tick"), ("WeaponSystem", "4 senjata otomatis"), ("LevelSystem", "XP, kartu upgrade"),
    ("DialogueRunner", "dialog JSON + voice"), ("UIManager", "HUD, menu, dialog"), ("AudioManager", "SFX, musik, ducking"), ("WorldBuilder", "arena, cahaya 2D")]) + """</div>
<div class="cap" style="font-size:30px">Scene hanya berisi kamera + GameManager · semua aset dari Resources</div></div>""", E3)
slide("e3_grid", f"""<h1>Performa: spatial hash grid<small>Dunia dibagi sel 2×2 unit · senjata hanya memeriksa sel terdekat</small></h1>
<div class="row">{code('''public static void Query(Vector2 center, float radius,
                         List<Enemy> results)
{
    results.Clear();
    int x0 = Mathf.FloorToInt((center.x - radius - 1.2f) / Cell);
    int x1 = Mathf.FloorToInt((center.x + radius + 1.2f) / Cell);
    // ... y0, y1 sama
    for (int x = x0; x <= x1; x++)
        for (int y = y0; y <= y1; y++)
        {
            if (!cells.TryGetValue(Key(x, y), out var list)) continue;
            foreach (var e in list)
            {
                float r = radius + e.radius;
                if ((e.Pos - center).sqrMagnitude <= r * r)
                    results.Add(e);
            }
        }
}''')}
<div class="col" style="flex:.55"><div class="box green" style="text-align:center"><div style="font-family:P2P;font-size:50px;color:#5fbf7f">170</div>musuh aktif</div>
<div class="box green" style="text-align:center"><div style="font-family:P2P;font-size:50px;color:#5fbf7f">±60</div>FPS</div>
<div class="box" style="font-size:30px">+ object pooling: musuh mati disimpan, bukan dihapus</div></div></div>""", E3)
slide("e3_shader", f"""<h1>Shader SpriteFlash (URP 2D)<small>Kilat hit lewat MaterialPropertyBlock + outline 1 texel dari alpha tetangga</small></h1>
<div class="row">{code('''half4 frag(Varyings i) : SV_Target
{
    half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
    // piksel transparan yang menempel piksel solid = outline
    if (c.a < 0.5 && _RimColor.a > 0)
    {
        float2 t = _MainTex_TexelSize.xy * _RimSize;
        half n = A(i.uv + float2(t.x, 0)) + A(i.uv - float2(t.x, 0))
               + A(i.uv + float2(0, t.y)) + A(i.uv - float2(0, t.y));
        if (n > 0.5) return half4(_RimColor.rgb, _RimColor.a);
    }
    c *= i.color;
    c.rgb *= _Brightness;
    c.rgb = lerp(c.rgb, _FlashColor.rgb, _Flash);   // kilat putih
    return c;
}''')}
<div class="fig" style="flex:0 0 560px"><img class="px" src="{A}/outline_cmp.png" style="width:560px"><div class="cap">tanpa outline · dengan outline</div></div></div>""", E3)
slide("e3_review", f"""<h1>Kode AI tetap harus direview</h1>
<div class="col" style="gap:30px"><div><span class="tag t-red">SEBELUM (dari AI)</span>{code('''Cam = cam.GetComponent<CameraFollow>() ?? cam.gameObject.AddComponent<CameraFollow>();''')}</div>
<div><span class="tag t-green">SESUDAH</span>{code('''Cam = cam.GetComponent<CameraFollow>();
if (Cam == null) Cam = cam.gameObject.AddComponent<CameraFollow>();''')}</div>
<div class="box" style="font-size:32px">Referensi Unity yang kosong atau sudah di-<span class="mono">Destroy</span> bisa berupa objek "fake null" → operator <span class="mono">??</span> menganggapnya ada. Gunakan perbandingan <span class="mono">== null</span> / <span class="mono">!= null</span>.</div></div>""", E3)
slide("e3_narasi", f"""<h1>Narasi: prompt awal vs final</h1>
<div class="row" style="align-items:stretch"><div class="col" style="flex:1"><span class="tag t-red">INITIAL</span>
<div class="box red mono" style="font-size:27px">Buatkan dialog NPC nenek penyihir untuk game survival malam hari.</div>
<div class="box" style="font-size:25px;color:#d8cce6;font-style:italic">"…Kau harus menemukan <span style="color:#E94F37">tiga kristal suci</span> yang tersebar di seluruh penjuru hutan, mengalahkan para penjaga kegelapan, lalu membawa kristal itu ke <span style="color:#E94F37">altar di puncak gunung</span>…"</div>
<div style="font-size:28px">300+ karakter/baris · quest yang tidak ada · tanpa pilihan</div></div>
<div class="col" style="flex:1.1"><span class="tag t-green">FINAL → JSON</span>{code('''{ "id": "greet", "speaker": "Nenek Wira",
  "text": "Hm? Ksatria muda, sendirian, di malam
           bulan merah. Entah kau ini berani...
           atau tersesat.",
  "choices": [
    { "text": "Aku Brann. Desaku ...", "next": "why" },
    { "text": "Bulan merah? ...",      "next": "lore" },
    { "text": "Tak ada waktu, Nek...", "next": "hasty" } ] }''')}
<div style="font-size:26px">≤140 karakter · 3 cabang bertemu lagi · tutorial terselip · berkah · <b>JANGAN menambah quest</b></div></div></div>""", E3)
slide("e3_importer", f"""<h1>Integrasi: importer otomatis</h1>
<div class="row">{code('''void OnPreprocessTexture()
{
    if (!assetPath.StartsWith("Assets/Resources/Art/")) return;
    var ti = (TextureImporter)assetImporter;
    ti.textureType = TextureImporterType.Sprite;
    ti.filterMode = FilterMode.Point;          // tajam
    ti.spritePixelsPerUnit = 32;
    ti.textureCompression = TextureImporterCompression.Uncompressed;
}
void OnPreprocessAudio()
{
    bool sfx = assetPath.Contains("/SFX/");
    s.loadType = sfx ? AudioClipLoadType.DecompressOnLoad   // tanpa jeda
                     : AudioClipLoadType.CompressedInMemory; // hemat memori
    ai.forceToMono = sfx;
}''')}</div>""", E3)
slide("e3_smoke", f"""<div class="fig" style="flex:1;justify-content:center"><img src="{A}/chart_smoke.png" style="width:1650px"></div>""", E3)
slide("e3_web", f"""<h1>Build WebGL → GitHub Pages</h1>
<div class="fig" style="flex:1;justify-content:center"><img src="{A}/browser.png" style="height:720px"></div>
<div class="cap mono" style="font-size:32px;color:#4CC9F0">irvanfaturohman.github.io/NightSwarm</div>""", E3)
slide("e3_next", """<div style="flex:1;display:flex;flex-direction:column;justify-content:center;align-items:center;gap:30px">
<div style="font-family:P2P;font-size:30px;color:#c9b8dc">BERIKUTNYA</div>
<div style="font-family:P2P;font-size:50px;color:#f2c14e;text-align:center;line-height:1.4">Episode 4<br>Gameplay Final &amp; Refleksi</div></div>""", E3)

# ---------------------------------------------------------------- EPISODE 4
E4 = "EPISODE 4 · GAMEPLAY & REFLEKSI"
slide("e4_title", """<div style="flex:1;display:flex;flex-direction:column;justify-content:flex-end;padding-bottom:40px">
<div style="background:rgba(10,5,20,.78);padding:40px 50px;border-left:10px solid #5fbf7f;width:fit-content">
<div style="font-family:P2P;font-size:58px;color:#f3ead7;text-shadow:5px 5px 0 #000">NIGHT SWARM</div>
<div style="font-size:40px;margin-top:20px;color:#f2c14e">Episode 4 — Gameplay Final &amp; Refleksi</div></div></div>""", clear=True)
slide("e4_works", """<h1>Yang berhasil</h1><ul class="b" style="font-size:40px;gap:40px">
<li><b>Template prompt</b>: subjek + gaya + palet + komposisi + larangan + latar magenta → 12 aset konsisten</li>
<li><b>Output terstruktur</b>: dialog JSON, satu id = teks + logika + suara</li>
<li><b>Uji otomatis</b>: autopilot menemukan masalah balancing</li>
<li><b>AI memeriksa AI</b>: Speech-to-Text untuk QC suara</li></ul>""", E4)
slide("e4_limits", f"""<h1>Keterbatasan model</h1>
<div class="row" style="align-items:stretch;gap:28px">
<div class="fig" style="flex:1"><img src="{RAW}/01_knight_initial.png" style="height:420px"><div class="cap">Konsistensi karakter antar-pose</div></div>
<div class="fig" style="flex:1"><img src="{DOC}/fig_chroma.png" style="height:420px;width:100%;object-fit:cover;object-position:center"><div class="cap">"Pixel art" yang bukan pixel art asli</div></div>
<div class="fig" style="flex:1"><div class="box red" style="height:420px;font-size:28px;font-style:italic">"…tiga kristal suci… altar di puncak gunung…"<br><br><span style="font-style:normal">LLM menambah konten jika batasan tidak ditulis</span></div><div class="cap">Overscoping</div></div></div>
<div class="cap" style="font-size:32px;margin-top:20px">+ musik tidak benar-benar loop · TTS melewatkan seruan pendek ("Hm?")</div>""", E4)
slide("e4_ethics", """<h1>Etika &amp; hak cipta</h1><ul class="b" style="font-size:36px;gap:32px">
<li>Tidak ada prompt yang menyebut judul game, studio, atau seniman tertentu</li>
<li>Suara tokoh dari <b>Voice Design</b> (sintetis), bukan kloning suara orang nyata</li>
<li>AudioGen berlisensi CC-BY-NC → aset hanya untuk keperluan akademik</li>
<li>Penggunaan AI dicantumkan di menu game, README, dan video</li>
<li><b>Narasi video ini memakai suara AI (ElevenLabs)</b> dari naskah yang ditulis kelompok</li></ul>""", E4)
slide("e4_roles", """<h1>AI vs peran manusia</h1>
<div class="row" style="align-items:stretch;gap:40px"><div class="box cyan" style="flex:1"><span class="tag t-cyan">AI</span><ul class="b" style="margin-top:20px;font-size:34px">
<li>Menghasilkan gambar, suara, musik</li><li>Menulis draf kode &amp; dialog</li><li>Menjalankan pipeline &amp; tes</li></ul></div>
<div class="box" style="flex:1"><span class="tag t-gold">KAMI</span><ul class="b" style="margin-top:20px;font-size:34px">
<li>Konsep, GDD, batasan</li><li>Memilih hasil terbaik (kurasi)</li><li>Mengenali saat AI salah</li><li>Playtest &amp; keputusan "cukup baik"</li></ul></div></div>
<div class="cap" style="font-size:34px;margin-top:30px">AI mempercepat produksi — arah dan kualitas tetap ditentukan manusia</div>""", E4)
slide("e4_end", """<div style="flex:1;display:flex;flex-direction:column;justify-content:center;gap:40px">
<div style="font-family:P2P;font-size:56px;color:#f2c14e">Terima kasih!</div>
<table style="font-size:36px;width:auto"><tr><td>Main di browser</td><td class="mono" style="color:#4CC9F0;font-size:34px">irvanfaturohman.github.io/NightSwarm</td></tr>
<tr><td>Source + Log Book</td><td class="mono" style="color:#4CC9F0;font-size:34px">github.com/IrvanFaturohman/NightSwarm</td></tr></table>
<div style="font-size:32px;color:#c9b8dc">Irvan Faturohman · Yoas Nevil Sandy Samudra · Daffa Al Qomaro</div></div>""", E4)


def render(ids):
    for sid in ids:
        body, ep, clear = S[sid]
        h = TMP / f"{sid}.html"
        h.write_text(page(body, ep, "clear" if clear else ""), encoding="utf-8")
        args = [CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
                "--window-size=1920,1080", f"--screenshot={OUT / (sid + '.png')}", "--virtual-time-budget=1500"]
        if clear:
            args.append("--default-background-color=00000000")
        subprocess.run(args + [h.as_uri()], capture_output=True)
        print("ok", sid)


if __name__ == "__main__":
    stt = ROOT / "Video" / "assets" / "stt.html"
    if stt.exists():
        b, e, c = S["e2_stt"]
        S["e2_stt"] = (b.replace("__STT__", stt.read_text(encoding="utf-8")), e, c)
    render(sys.argv[1:] or list(S))
