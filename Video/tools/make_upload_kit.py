"""Bahan upload: thumbnail YouTube, aset halaman itch.io, social preview GitHub.
Jalankan dari folder Project_WGAI_NightSwarm:  python3 Video/tools/make_upload_kit.py"""
import shutil
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
UP = ROOT / "Upload"
TMP = ROOT / "Video" / "tmp" / "kit_html"
TMP.mkdir(parents=True, exist_ok=True)
CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
ART = (ROOT / "NightSwarm/Assets/Resources/Art").as_uri()
RAW = (ROOT / "ai_raw").as_uri()
SHOT = (UP / "itch" / "screenshots").as_uri()
FONTS = (ROOT / "NightSwarm/Assets/Resources/Fonts").as_uri()

BASE = f"""
@font-face {{ font-family: P2P; src: url('{FONTS}/PressStart2P-Regular.ttf'); }}
* {{ margin:0; padding:0; box-sizing:border-box; }}
html, body {{ overflow:hidden; background:#120a1d; color:#f3ead7; font-family:"Helvetica Neue",Arial,sans-serif; }}
.bg {{ position:absolute; inset:0; background-size:cover; background-position:center; }}
.shade {{ position:absolute; inset:0; }}
.px {{ image-rendering: pixelated; position:absolute; }}
.logo {{ font-family:P2P; color:#f3ead7; text-shadow:5px 5px 0 #000, -2px -2px 0 #000, 2px -2px 0 #000, -2px 2px 0 #000; }}
.big {{ font-family:P2P; line-height:1.18; text-shadow:6px 6px 0 #000, -3px -3px 0 #000, 3px -3px 0 #000, -3px 3px 0 #000; }}
.badge {{ position:absolute; font-family:P2P; background:#E94F37; color:#fff; padding:18px 24px; border:5px solid #000; box-shadow:8px 8px 0 #000; }}
.chip {{ position:absolute; font-family:P2P; font-size:22px; background:#f2c14e; color:#120a1d; padding:12px 16px; border:4px solid #000; }}
"""


def render(name, w, h, body, out):
    p = TMP / f"{name}.html"
    p.write_text(f"<!DOCTYPE html><html><head><meta charset='utf-8'><style>{BASE} html,body{{width:{w}px;height:{h}px}}</style></head><body>{body}</body></html>", encoding="utf-8")
    out.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
                    f"--window-size={w},{h}", f"--screenshot={out}", "--virtual-time-budget=1500", p.as_uri()], capture_output=True)
    print("ok", out.relative_to(ROOT))


def thumb(n, bg, title, color, extra=""):
    body = f"""<div class="bg" style="background-image:url('{bg}')"></div>
<div class="shade" style="background:linear-gradient(90deg, rgba(10,5,20,.92) 0%, rgba(10,5,20,.75) 48%, rgba(10,5,20,.05) 78%)"></div>
{extra}
<div class="logo" style="position:absolute;left:56px;top:48px;font-size:34px">NIGHT SWARM</div>
<div class="badge" style="left:56px;top:118px;font-size:34px">EP {n}</div>
<div class="big" style="position:absolute;left:56px;top:250px;width:760px;font-size:68px;color:{color}">{title}</div>
<div class="chip" style="left:56px;bottom:52px">GAME + GENERATIVE AI</div>"""
    render(f"thumb{n}", 1280, 720, body, UP / "youtube" / f"thumbnail_ep{n}.png")


if __name__ == "__main__":
    shots = {"01_kemah_dialog": 32, "02_kawanan_kelelawar": 300, "03_naik_level": 330, "04_lompatan_bos": 462,
             "05_petir_vs_bos": 516, "06_fajar": 552}
    for name, t in shots.items():
        out = UP / "itch" / "screenshots" / f"{name}.png"
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-ss", str(t), "-i", str(ROOT / "Video/footage/run1.mp4"), "-frames:v", "1", str(out)])

    thumb(1, f"{ART}/UI/keyart.png", "DARI IDE<br>KE PIPELINE<br>AI", "#f3ead7")
    thumb(2, f"{SHOT}/02_kawanan_kelelawar.png", "ASET<br>DIBUAT<br>AI", "#4CC9F0",
          f"""<img src="{RAW}/02_knight_refined.png" style="position:absolute;right:330px;top:150px;height:420px;border:6px solid #000;box-shadow:10px 10px 0 #000">
<div class="big" style="position:absolute;right:262px;top:330px;font-size:60px;color:#f2c14e">→</div>
<div style="position:absolute;right:40px;top:150px;width:210px;height:420px;background:#2E1A47;border:6px solid #000;box-shadow:10px 10px 0 #000"></div>
<img class="px" src="{ART}/Characters/brann.png" style="right:58px;top:190px;height:340px">""")
    thumb(3, f"{SHOT}/05_petir_vs_bos.png", "KODE &amp;<br>SHADER<br>DARI AI", "#f2c14e",
          """<pre style="position:absolute;right:40px;top:110px;width:520px;font:22px/1.45 Menlo,monospace;color:#9ee59e;background:rgba(8,4,16,.88);border:5px solid #000;box-shadow:10px 10px 0 #000;padding:22px">half4 frag(Varyings i)
{
  half4 c = SAMPLE(_MainTex, i.uv);
  if (c.a &lt; 0.5 &amp;&amp; _Rim.a &gt; 0)
    <span style="color:#ff7ab8">return</span> _RimColor;
  c.rgb = lerp(c.rgb,
     _FlashColor, _Flash);
  <span style="color:#ff7ab8">return</span> c;
}</pre>""")
    thumb(4, f"{SHOT}/04_lompatan_bos.png", "GAMEPLAY<br>FINAL &amp;<br>REFLEKSI", "#5fbf7f",
          f"""<img class="px" src="{ART}/Enemies/slime_king.png" style="right:60px;bottom:40px;height:430px;filter:drop-shadow(10px 10px 0 #000)">""")

    # itch.io: cover 630x500 (rasio wajib 315:250), banner header 960x240
    render("cover", 630, 500, f"""<div class="bg" style="background-image:url('{ART}/UI/keyart.png');background-position:42% 50%"></div>
<div class="shade" style="background:linear-gradient(180deg, rgba(10,5,20,.85) 0%, rgba(10,5,20,0) 38%, rgba(10,5,20,0) 70%, rgba(10,5,20,.85) 100%)"></div>
<div class="logo" style="position:absolute;left:0;right:0;top:34px;text-align:center;font-size:40px">NIGHT SWARM</div>
<div style="position:absolute;left:0;right:0;top:94px;text-align:center;font-size:24px;color:#f2c14e;font-weight:700;text-shadow:2px 2px 0 #000">Malam Pertama di Hutan Kelam</div>
<div style="position:absolute;left:0;right:0;bottom:26px;text-align:center;font-family:P2P;font-size:15px;color:#f3ead7;text-shadow:2px 2px 0 #000">BERTAHAN SAMPAI FAJAR</div>""", UP / "itch" / "cover_630x500.png")
    render("banner", 960, 240, f"""<div class="bg" style="background-image:url('{ART}/UI/keyart.png');background-position:50% 30%"></div>
<div class="shade" style="background:rgba(10,5,20,.45)"></div>
<div class="logo" style="position:absolute;left:0;right:0;top:70px;text-align:center;font-size:58px">NIGHT SWARM</div>
<div style="position:absolute;left:0;right:0;top:152px;text-align:center;font-size:26px;color:#f2c14e;font-weight:700;text-shadow:2px 2px 0 #000">Survivors-like 2D · dibuat dengan Generative AI</div>""", UP / "itch" / "banner_960x240.png")

    # GitHub social preview 1280x640
    render("social", 1280, 640, f"""<div class="bg" style="background-image:url('{ART}/UI/keyart.png')"></div>
<div class="shade" style="background:linear-gradient(90deg, rgba(10,5,20,.92) 0%, rgba(10,5,20,.6) 55%, rgba(10,5,20,.1) 85%)"></div>
<div class="logo" style="position:absolute;left:64px;top:140px;font-size:64px">NIGHT SWARM</div>
<div style="position:absolute;left:66px;top:240px;font-size:34px;color:#f2c14e;font-weight:700;text-shadow:2px 2px 0 #000">Vertical slice survivors-like 2D · Unity 6</div>
<div style="position:absolute;left:66px;top:300px;width:640px;font-size:27px;line-height:1.45;color:#e6dcf2;text-shadow:2px 2px 0 #000">Visual: Figma AI · Audio: ElevenLabs + AudioGen<br>Narasi, kode &amp; shader: Claude Code</div>
<div class="chip" style="left:64px;bottom:70px;font-size:20px">github.com/IrvanFaturohman/NightSwarm</div>""", UP / "github" / "social_preview_1280x640.png")
