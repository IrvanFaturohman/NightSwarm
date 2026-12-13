"""Rakit episode video: slide + footage gameplay + voice-over + subtitle (burn-in) + mix audio.

  python3 Video/tools/assemble.py ep1 [ep2 ...]          # pakai VO asli di Video/tmp/vo/<id>.mp3
  python3 Video/tools/assemble.py ep1 --placeholder      # VO belum ada: durasi diperkirakan, tanpa suara

Output: Video/render/NightSwarm_EpN.mp4 + .srt (untuk YouTube)."""
import json
import re
import subprocess
import sys
import textwrap
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
V = ROOT / "Video"
SLIDES, FOOT, VO = V / "slides", V / "footage", V / "tmp" / "vo"
TMP, REND = V / "tmp" / "build", V / "render"
MUSIC = ROOT / "NightSwarm/Assets/Resources/Audio/Music"
SR, FPS, W, H = 48000, 30, 1920, 1080
PAD_IN, PAD_OUT = 0.35, 0.55          # jeda sebelum/sesudah tiap segmen narasi
CPS = 14.0                            # perkiraan karakter/detik untuk mode placeholder
FONT = ImageFont.truetype("/System/Library/Fonts/Supplemental/Arial Bold.ttf", 40)


def S(name):
    return {"kind": "slide", "name": name}


def C(t, dur=None, run="run1", overlay=None):
    return {"kind": "clip", "run": run, "t": t, "dur": dur, "overlay": overlay}


# Rencana shot per segmen. Shot tanpa 'dur' membagi rata sisa durasi segmen.
# 'tail' = detik ekstra setelah narasi selesai (footage/audio game terdengar penuh).
PLAN = {
    "e1_01": dict(shots=[C(448, overlay="e1_title")], lead=18),
    "e1_02": dict(shots=[S("e1_team")]),
    "e1_03": dict(shots=[S("e1_concept"), C(20, 7), C(100, 7), C(440, 8)]),
    "e1_04": dict(shots=[S("e1_gdd")]),
    "e1_05": dict(shots=[S("e1_four")]),
    "e1_06": dict(shots=[S("e1_pipeline")]),
    "e1_07": dict(shots=[S("e1_principles")]),
    "e1_08": dict(shots=[C(186), S("e1_next")], tail=40),

    "e2_01": dict(shots=[C(300, 6, overlay="e2_title"), S("e2_sprites")]),
    "e2_02": dict(shots=[S("e2_initial")]),
    "e2_03": dict(shots=[S("e2_refined")]),
    "e2_04": dict(shots=[S("e2_montage")]),
    "e2_05": dict(shots=[S("e2_chroma")]),
    "e2_06": dict(shots=[S("e2_pixel")]),
    "e2_07": dict(shots=[S("e2_anim"), C(165, 9)]),
    "e2_08": dict(shots=[S("e2_tile")]),
    "e2_09": dict(shots=[S("e2_voice"), C(20, 9)]),
    "e2_10": dict(shots=[S("e2_king")]),
    "e2_11": dict(shots=[S("e2_stt")]),
    "e2_12": dict(shots=[S("e2_sfx")]),
    "e2_13": dict(shots=[S("e2_size")]),
    "e2_14": dict(shots=[C(360), S("e2_next")], tail=20),

    "e3_01": dict(shots=[C(250, overlay="e3_title")]),
    "e3_02": dict(shots=[S("e3_prompt")]),
    "e3_03": dict(shots=[S("e3_arch")]),
    "e3_04": dict(shots=[S("e3_grid"), C(396, 20)]),
    "e3_05": dict(shots=[S("e3_shader")]),
    "e3_06": dict(shots=[S("e3_review")]),
    "e3_07": dict(shots=[S("e3_narasi")]),
    "e3_08": dict(shots=[C(22)], tail=50),
    "e3_09": dict(shots=[S("e3_importer")]),
    "e3_10": dict(shots=[S("e3_smoke"), C(326, 22)], tail=14),
    "e3_11": dict(shots=[S("e3_web"), S("e3_next")]),

    "e4_01": dict(shots=[C(2, 5, overlay="e4_title"), C(14)]),
    "e4_02": dict(shots=[C(100, 9), C(141, 10), C(174, 6), C(205, 20), C(296, 16), C(436, 112), C(548, 14)]),
    "e4_03": dict(shots=[S("e4_works")]),
    "e4_04": dict(shots=[S("e4_limits")]),
    "e4_05": dict(shots=[S("e4_ethics")]),
    "e4_06": dict(shots=[S("e4_roles")]),
    "e4_07": dict(shots=[S("e4_end")], tail=3),
}
BED = {"ep1": "NS_MUS_Camp", "ep2": "NS_MUS_Camp", "ep3": "NS_MUS_Camp", "ep4": "NS_MUS_Camp"}


def run(cmd):
    r = subprocess.run(cmd, capture_output=True, text=True)
    if r.returncode:
        raise RuntimeError(r.stderr[-2000:])
    return r.stdout


def dur_of(path):
    return float(run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(path)]))


def pcm(path, start=0.0, dur=None):
    cmd = ["ffmpeg", "-v", "error", "-ss", f"{start:.3f}"] + (["-t", f"{dur:.3f}"] if dur else []) + \
          ["-i", str(path), "-f", "f32le", "-ac", "2", "-ar", str(SR), "-"]
    return np.frombuffer(subprocess.run(cmd, capture_output=True).stdout, np.float32).reshape(-1, 2).copy()


def sub_chunks(text):
    """Pecah narasi jadi potongan subtitle (≤2 baris × ~52 karakter)."""
    sents = re.split(r"(?<=[.?!])\s+", text.strip())
    out = []
    for s in sents:
        if len(s) <= 100:
            out.append(s); continue
        parts = re.split(r"(?<=[,:;])\s+", s)
        cur = ""
        for p in parts:
            if cur and len(cur) + len(p) > 100:
                out.append(cur); cur = p
            else:
                cur = (cur + " " + p).strip()
        if cur: out.append(cur)
    fin = []
    for c in out:  # potongan yang masih terlalu panjang → bagi per kata
        while len(c) > 110:
            cut = c.rfind(" ", 0, 100); fin.append(c[:cut]); c = c[cut + 1:]
        fin.append(c)
    return fin


def sub_png(text, path):
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    lines = textwrap.wrap(text, 56)
    lh = 52
    bw = max(d.textlength(l, font=FONT) for l in lines) + 56
    bh = lh * len(lines) + 30
    x0, y0 = (W - bw) / 2, H - 70 - bh
    d.rounded_rectangle((x0, y0, x0 + bw, y0 + bh), 12, fill=(8, 4, 16, 200))
    for i, l in enumerate(lines):
        tw = d.textlength(l, font=FONT)
        d.text(((W - tw) / 2, y0 + 14 + i * lh), l, font=FONT, fill=(245, 238, 222, 255))
    img.save(path)


def srt_time(t):
    ms = int(round(t * 1000)); h, ms = divmod(ms, 3600000); m, ms = divmod(ms, 60000); s, ms = divmod(ms, 1000)
    return f"{h:02}:{m:02}:{s:02},{ms:03}"


def build(ep, placeholder=False):
    segs = [s for s in json.loads((VO / "segments.json").read_text()) if s["ep"] == ep]
    out_dir = TMP / ep
    out_dir.mkdir(parents=True, exist_ok=True)
    seg_files, srt, t_ep = [], [], 0.0
    audio_parts = []
    for s in segs:
        sid, plan = s["id"], PLAN[s["id"]]
        lead, tail = plan.get("lead", 0), plan.get("tail", 0)
        if placeholder:
            vo_d, vo = len(s["text"]) / CPS, None
        else:
            vo = pcm(VO / f"{sid}.mp3"); vo_d = len(vo) / SR
        vo_start = PAD_IN + lead
        total = vo_start + vo_d + PAD_OUT + tail
        fixed = sum(sh["dur"] for sh in plan["shots"] if sh.get("dur"))
        free = [sh for sh in plan["shots"] if not sh.get("dur")]
        if fixed > total and not free:
            total = fixed
        each = max(1.5, (total - fixed) / len(free)) if free else 0
        total = fixed + each * len(free)

        # ---- video shot per shot (tanpa audio), lalu gabung + subtitle
        parts, game_audio = [], np.zeros((int(round(total * SR)), 2), np.float32)
        tcur = 0.0
        for k, sh in enumerate(plan["shots"]):
            d = sh.get("dur") or each
            f = out_dir / f"{sid}_{k}.mp4"
            if sh["kind"] == "slide":
                run(["ffmpeg", "-v", "error", "-y", "-loop", "1", "-framerate", str(FPS), "-t", f"{d:.3f}", "-i", str(SLIDES / f"{sh['name']}.png"),
                     "-vf", f"scale={W}:{H},format=yuv420p", "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-r", str(FPS), str(f)])
                bed = pcm(MUSIC / f"{BED[ep]}.wav", (t_ep + tcur) % 55.0, d) * 0.16
            else:
                src = FOOT / f"{sh['run']}.mp4"
                inp = ["-ss", f"{sh['t']:.3f}", "-t", f"{d:.3f}", "-i", str(src)]
                vf = f"[0:v]scale={W}:{H}:flags=lanczos,setsar=1"
                if sh.get("overlay"):
                    inp += ["-loop", "1", "-t", f"{d:.3f}", "-i", str(SLIDES / f"{sh['overlay']}.png")]
                    vf += "[b];[1:v]format=rgba,fade=t=out:st=" + f"{max(0.5, min(d, 6) - 0.6):.2f}" + ":d=0.6:alpha=1[o];[b][o]overlay=0:0:shortest=1"
                run(["ffmpeg", "-v", "error", "-y"] + inp + ["-filter_complex", vf + ",format=yuv420p", "-c:v", "libx264", "-preset", "medium",
                     "-crf", "18", "-r", str(FPS), "-an", str(f)])
                bed = pcm(FOOT / f"{sh['run']}.wav", sh["t"], d) * 0.55
            a0 = int(round(tcur * SR)); n = min(len(bed), len(game_audio) - a0)
            game_audio[a0:a0 + n] += bed[:n]
            parts.append(f); tcur += d

        lst = out_dir / f"{sid}_list.txt"
        lst.write_text("".join(f"file '{p.as_posix()}'\n" for p in parts))
        joined = out_dir / f"{sid}_joined.mp4"
        run(["ffmpeg", "-v", "error", "-y", "-f", "concat", "-safe", "0", "-i", str(lst), "-c", "copy", str(joined)])

        # ---- subtitle: waktu sebanding jumlah karakter dalam rentang VO
        chunks = sub_chunks(s["text"]); tot = sum(len(c) for c in chunks)
        bounds = None
        aj = VO / f"{sid}.json"
        if not placeholder and aj.exists():   # timing asli dari alignment per karakter (eleven_v4 with-timestamps)
            sys.path.insert(0, str(Path(__file__).parent)); from narrate import speakable
            al = json.loads(aj.read_text())["alignment"]; st = al["character_start_times_seconds"]
            idx, bounds = 0, [0.0]
            for c in chunks[:-1]:
                idx = min(len(st) - 1, idx + len(speakable(c)) + 1); bounds.append(st[idx])
            bounds.append(vo_d)
        overlays, tt = [], vo_start
        for j, c in enumerate(chunks):
            dd = (bounds[j + 1] - bounds[j]) if bounds else vo_d * len(c) / tot
            png = out_dir / f"{sid}_sub{j}.png"; sub_png(c, png)
            overlays.append((png, tt, tt + dd)); srt.append((t_ep + tt, t_ep + tt + dd, c)); tt += dd
        inputs = ["-i", str(joined)]
        fc, last = [], "0:v"
        for j, (png, a, b) in enumerate(overlays):
            inputs += ["-i", str(png)]
            fc.append(f"[{last}][{j + 1}:v]overlay=0:0:enable='between(t,{a:.3f},{b:.3f})'[v{j}]"); last = f"v{j}"
        seg = out_dir / f"{sid}.mp4"
        run(["ffmpeg", "-v", "error", "-y"] + inputs + ["-filter_complex", ";".join(fc), "-map", f"[{last}]",
             "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-pix_fmt", "yuv420p", "-r", str(FPS), str(seg)])
        seg_files.append(seg)

        # ---- audio segmen: game/bed di-duck saat narasi + VO
        env = np.ones(len(game_audio), np.float32)
        a, b = int((vo_start - 0.25) * SR), int((vo_start + vo_d + 0.3) * SR)
        env[max(0, a):b] = 0.3
        k = int(0.25 * SR); env = np.convolve(env, np.ones(k) / k, mode="same")
        mix = game_audio * env[:, None]
        if vo is not None:
            a0 = int(vo_start * SR); mix[a0:a0 + len(vo)] += vo[:len(mix) - a0]
        audio_parts.append(mix)
        t_ep += total
        print(f"  {sid}: {total:5.1f}s", file=sys.stderr)

    # ---- gabung episode
    REND.mkdir(parents=True, exist_ok=True)
    n = int(ep[2:])
    lst = TMP / f"{ep}_list.txt"
    lst.write_text("".join(f"file '{p.as_posix()}'\n" for p in seg_files))
    vid = TMP / f"{ep}_video.mp4"
    run(["ffmpeg", "-v", "error", "-y", "-f", "concat", "-safe", "0", "-i", str(lst), "-c", "copy", str(vid)])
    audio = np.concatenate(audio_parts)
    peak = np.abs(audio).max()
    if peak > 0.98: audio *= 0.98 / peak
    wav = TMP / f"{ep}_audio.wav"
    import wave
    with wave.open(str(wav), "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(audio, -1, 1) * 32767).astype("<i2").tobytes())
    final = REND / f"NightSwarm_Ep{n}{'_preview' if placeholder else ''}.mp4"
    run(["ffmpeg", "-v", "error", "-y", "-i", str(vid), "-i", str(wav), "-map", "0:v", "-map", "1:a", "-c:v", "copy",
         "-c:a", "aac", "-b:a", "192k", "-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-ar", str(SR), "-shortest",
         "-movflags", "+faststart", str(final)])
    (REND / f"NightSwarm_Ep{n}.srt").write_text("".join(f"{i + 1}\n{srt_time(a)} --> {srt_time(b)}\n{c}\n\n" for i, (a, b, c) in enumerate(srt)), encoding="utf-8")
    print(f"{final.name}: {t_ep / 60:.1f} menit", file=sys.stderr)


if __name__ == "__main__":
    ph = "--placeholder" in sys.argv
    for ep in [a for a in sys.argv[1:] if a.startswith("ep")]:
        build(ep, ph)
