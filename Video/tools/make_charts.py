"""Grafik & gambar pendukung video (pitch preview suara, waveform, hasil smoke test, tile, zoom piksel).
Jalankan dari folder Project_WGAI_NightSwarm:  python3 Video/tools/make_charts.py"""
import subprocess
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
RAW = ROOT / "ai_raw"
EL = RAW / "elevenlabs"
OUT = ROOT / "Video" / "assets"
OUT.mkdir(parents=True, exist_ok=True)

BG, FG, GOLD, RED, CYAN, GREEN = "#1a1029", "#f3ead7", "#f2c14e", "#E94F37", "#4CC9F0", "#5fbf7f"
plt.rcParams.update({"figure.facecolor": BG, "axes.facecolor": BG, "axes.edgecolor": FG, "text.color": FG,
                     "axes.labelcolor": FG, "xtick.color": FG, "ytick.color": FG, "font.size": 20,
                     "axes.spines.top": False, "axes.spines.right": False})


def decode(path, sr=16000):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(path), "-f", "s16le", "-ac", "1", "-ar", str(sr), "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.int16).astype(np.float32) / 32768, sr


def f0_track(x, sr, fmin=80, fmax=400):
    hop, win = 160, 640
    out = []
    for s in range(0, len(x) - win, hop):
        fr = x[s:s + win] * np.hanning(win)
        if np.sqrt(np.mean(fr ** 2)) < 0.02:
            continue
        ac = np.correlate(fr, fr, "full")[win - 1:]
        lo, hi = int(sr / fmax), int(sr / fmin)
        k = lo + np.argmax(ac[lo:hi])
        if ac[k] / (ac[0] + 1e-9) > 0.35:
            out.append(sr / k)
    return np.array(out)


def pitch_chart():
    med, jit = [], []
    for i in range(3):
        x, sr = decode(EL / f"nenek_preview_{i}.mp3")
        f = f0_track(x, sr)
        med.append(np.median(f))
        jit.append(np.median(np.abs(np.diff(f)) / f[:-1]) * 100)
    fig, ax = plt.subplots(1, 2, figsize=(16, 6.5))
    cols = [FG, FG, GOLD]
    ax[0].bar(["Preview 1", "Preview 2", "Preview 3"], med, color=cols)
    ax[0].set_title("Nada dasar (F0 median, Hz) — lebih rendah = lebih tua", fontsize=19)
    ax[0].set_ylim(150, max(med) * 1.12)
    for i, v in enumerate(med):
        ax[0].text(i, v + 3, f"{v:.0f}", ha="center", fontsize=22)
    ax[1].bar(["Preview 1", "Preview 2", "Preview 3"], jit, color=cols)
    ax[1].set_title("Variasi nada antar-frame (%) — lebih tinggi = lebih serak", fontsize=19)
    for i, v in enumerate(jit):
        ax[1].text(i, v * 1.02, f"{v:.1f}", ha="center", fontsize=22)
    fig.tight_layout()
    fig.savefig(OUT / "chart_pitch.png", dpi=100)
    print("pitch", [round(m) for m in med], [round(j, 1) for j in jit])


def wave_chart():
    a, sr = decode(EL / "voice_boss_spawn.mp3", 22050)
    b, _ = decode(ROOT / "NightSwarm/Assets/Resources/Audio/Voice/boss_spawn.wav", 22050)
    fig, ax = plt.subplots(2, 1, figsize=(16, 6.5), sharex=True)
    for axx, y, c, t in [(ax[0], a, FG, "Sebelum: output TTS ElevenLabs"), (ax[1], b, GREEN, "Sesudah: pitch −2 semiton + gema gua + kompresor")]:
        tt = np.arange(len(y)) / sr
        axx.plot(tt, y, color=c, lw=0.6)
        axx.set_title(t, fontsize=20, loc="left")
        axx.set_ylim(-1, 1)
        axx.set_yticks([])
    ax[1].set_xlabel("detik")
    fig.tight_layout()
    fig.savefig(OUT / "chart_wave.png", dpi=100)


def smoke_chart():
    names = ["Tes 1\n→ pedang diarahkan\nke musuh terdekat", "Tes 2\n→ laju spawn\n0,8 + 0,022·t",
             "Tes 3\n→ HP bos 1300→950\ndamage 20→12", "Tes 4\n(final)"]
    t = [300, 40, 246, 259]
    cols = ["#7a6a8a", RED, RED, GREEN]
    notes = ["bertahan, tapi\nhanya 14 kill", "mati di 0:40\n(spawn 3× GDD)", "kalah dari bos\ndi 4:06", "MENANG 4:19\n741 kill, Lv 19"]
    fig, ax = plt.subplots(figsize=(16, 8))
    ax.bar(range(4), t, color=cols, width=0.6)
    ax.set_xticks(range(4)); ax.set_xticklabels(names, fontsize=16)
    ax.axhline(180, color=GOLD, ls="--", lw=2)
    ax.text(-0.45, 186, "bos muncul 3:00", color=GOLD, ha="left", fontsize=17)
    for i in range(4):
        ax.text(i, t[i] + 8, notes[i], ha="center", va="bottom", fontsize=17)
    ax.set_ylim(0, 380)
    ax.set_ylabel("lama bertahan")
    ax.set_yticks([0, 60, 120, 180, 240, 300])
    ax.set_yticklabels(["0:00", "1:00", "2:00", "3:00", "4:00", "5:00"])
    ax.set_title("Smoke test otomatis (autopilot) — iterasi balancing", fontsize=22)
    fig.tight_layout()
    fig.savefig(OUT / "chart_smoke.png", dpi=100)


def tile_compare():
    """Zoom ke titik temu 4 tile (2x2) agar garis sambungan terlihat; garis bantu tipis di luar crop."""
    def junction(im, crop, scale):
        w, h = im.size
        s = Image.new("RGB", (w * 2, h * 2))
        for x in (0, w):
            for y in (0, h):
                s.paste(im, (x, y))
        c = s.crop((w - crop, h - crop, w + crop, h + crop))
        return c.resize((c.width * scale, c.height * scale), Image.NEAREST)
    raw = Image.open(RAW / "08_ground.png").convert("RGB")
    junction(raw, 192, 2).save(OUT / "tile_raw_seam.png")
    fixed = Image.open(ROOT / "NightSwarm/Assets/Resources/Art/Tiles/ground.png").convert("RGB")
    junction(fixed, 64, 6).save(OUT / "tile_fixed_seam.png")


def zoom_compare():
    raw = Image.open(RAW / "02_knight_refined.png").convert("RGB")
    w, h = raw.size
    crop = raw.crop((int(w * .40), int(h * .18), int(w * .40) + 160, int(h * .18) + 160)).resize((640, 640), Image.NEAREST)
    crop.save(OUT / "zoom_raw.png")
    sp = Image.open(ROOT / "NightSwarm/Assets/Resources/Art/Characters/brann.png").convert("RGBA")
    big = sp.resize((sp.width * 16, sp.height * 16), Image.NEAREST)
    bg = Image.new("RGBA", big.size, (46, 26, 71, 255))
    bg.alpha_composite(big)
    bg.convert("RGB").save(OUT / "zoom_sprite.png")


def anim_zoom():
    raw = Image.open(RAW / "01_knight_initial.png").convert("RGB")
    raw.save(OUT / "knight_initial.png")


if __name__ == "__main__":
    pitch_chart(); wave_chart(); smoke_chart(); tile_compare(); zoom_compare(); anim_zoom()
    print("ok", sorted(p.name for p in OUT.glob("*.png")))
