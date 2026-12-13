"""HTML khusus impor Google Docs (lembar pengumpulan + Log Book).
Docs mengabaikan CSS grid & <style>, jadi: kolom -> tabel, style di-inline (premailer),
gambar diberi lebar piksel tetap. Pakai: python make_gdoc_html.py <out.html>"""
import base64, re, sys
from pathlib import Path
from premailer import transform

ROOT = Path(__file__).resolve().parents[2]
lb = (ROOT / "Docs/PromptLogBook.html").read_text(encoding="utf-8")
sub = (ROOT / "Upload/ethol/Pengumpulan_NightSwarm.html").read_text(encoding="utf-8")
style = lambda s: s[s.index("<style>") + 7:s.index("</style>")]
body = lambda s: s[s.index("<body>") + 6:s.index("</body>")]

def cols(html, cls, fill=""):
    """<div class=cls><div>A</div><div>B</div></div> -> tabel tanpa garis 2 kolom."""
    out, i = "", 0
    while True:
        a = html.find(f'<div class="{cls}"', i)
        if a < 0: return out + html[i:]
        # cari penutup div yang seimbang
        depth, j = 0, a
        while True:
            o, c = html.find("<div", j), html.find("</div>", j)
            if o != -1 and o < c: depth += 1; j = o + 4
            else:
                depth -= 1; j = c + 6
                if depth == 0: break
        inner = html[html.index(">", a) + 1:j - 6]
        kids, k, d, st = [], 0, 0, None
        for m in re.finditer(r"<(?:div|figure)[^>]*>|</(?:div|figure)>", inner):
            if not m.group().startswith("</"):
                if d == 0: st = m.end()
                d += 1
            else:
                d -= 1
                if d == 0: kids.append(inner[st:m.start()])
        if cls == "meta":
            kids = ["<br>".join(kids[0::2]), "<br>".join(kids[1::2])]
        w = 100 // len(kids)
        bg = f"background-color:{fill};" if fill else ""
        tds = "".join(f'<td style="width:{w}%;vertical-align:top;border:none;padding:4pt 6pt;{bg}">{x}</td>' for x in kids)
        out += html[i:a] + f'<table style="width:100%;border-collapse:collapse;border:none"><tr>{tds}</tr></table>'
        i = j

def img(m):
    f = m.group(1)
    w = {"fig_knight.png": 520, "fig_chroma.png": 440}.get(Path(f).name, 195)
    data = base64.b64encode((ROOT / "Docs" / f).read_bytes()).decode()
    return f'<img width="{w}" style="width:{w}px" src="data:image/png;base64,{data}"'

css = (style(sub) + "\n" + style(lb)).replace("figure img { width: 100%;", "figure img {")
s1 = cols(body(sub), "meta", "#f4f0f8")
s2 = body(lb)
s2 = re.sub(r'<div style="display:grid;grid-template-columns:1fr 1fr 1fr[^"]*">', '<div class="tri">', s2)
for c in ("tri", "cmp", "two"): s2 = cols(s2, c)
s2 = cols(s2, "meta", "#f4f0f8")
s2 = re.sub(r'<img src="(img/[^"]+)">', lambda m: img(m) + "><br>", s2)
s2 = s2.replace("<figcaption>", '<span style="font-size:7.8pt;color:#5b5266">').replace("</figcaption>", "</span>")
s2 = s2.replace('<figure style="width:82%;margin-left:auto;margin-right:auto">', '<figure style="text-align:center">')
s2 = s2.replace('<figure style="width:78%;margin-left:auto;margin-right:auto">', '<figure style="text-align:center">')
html = f'<html><head><meta charset="utf-8"><style>{css}</style></head><body>{s1}<br style="page-break-before:always">{s2}</body></html>'
html = transform(html, keep_style_tags=False, remove_classes=True, disable_validation=True,
                 cssutils_logging_level="CRITICAL", allow_network=False)
# Docs: div berwarna -> paragraf berwarna (prompt & catatan)
html = re.sub(r"<div (style=\"[^\"]*background[^\"]*\")>", r"<p \1>", html)
Path(sys.argv[1]).write_text(html, encoding="utf-8")
print("ok", len(html))
