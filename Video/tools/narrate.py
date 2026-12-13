"""Generate voice-over narasi dari Video/script/ep*.md dengan ElevenLabs TTS.
Satu file per segmen: Video/tmp/vo/<id>.mp3 (dilewati jika sudah ada, kecuali --force <id>).

  python3 Video/tools/narrate.py --count            # hitung karakter, tanpa memanggil API
  python3 Video/tools/narrate.py --sample e1_01     # generate 1 segmen untuk dicek dulu
  python3 Video/tools/narrate.py                    # semua segmen yang belum ada

API key dibaca dari ~/.config/elevenlabs/key (tidak pernah dicetak / di-commit)."""
import argparse
import json
import re
import sys
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SCRIPT = ROOT / "Video" / "script"
VO = ROOT / "Video" / "tmp" / "vo"
VOICE = "TIXYCOMzK2Vw9OZovSLs"  # Janu — narator channel YouTube Irvan (library ElevenLabs)
MODEL = "eleven_v4"
SETTINGS = None  # None = pengaturan default suara itu sendiri (GET /v1/voices/{id}/settings)

# Pelafalan: istilah Inggris/teknis ditulis ulang agar dibaca natural oleh suara Indonesia.
PRON = {
    "GenAI": "Gen A I", "AI": "A I", "GDD": "G D D", "JSON": "jason", "URP": "U R P", "2D": "dua D",
    "Figma": "Figma", "ElevenLabs": "Eleven Labs", "AudioGen": "Audio Gen", "AudioLDM": "Audio L D M",
    "MonoBehaviour": "Mono Behaviour", "MaterialPropertyBlock": "Material Property Block", "WebGL": "Web G L",
    "GameManager": "Game Manager", "EnemyManager": "Enemy Manager", "WeaponSystem": "Weapon System",
    "LevelSystem": "Level System", "UIManager": "U I Manager", "ffmpeg": "F F mpeg", "TTS": "T T S",
    "SFX": "S F X", "XP": "X P", "FPS": "F P S", "ai_raw": "ai raw", "GitHub": "Git Hub", "HP": "H P",
    "vertical slice": "vertical slice", "Speech-to-Text": "Speech to Text", "crossfade": "cross fade",
}


def segments():
    out = []
    for f in sorted(SCRIPT.glob("ep*.md")):
        txt = f.read_text(encoding="utf-8")
        for blk in re.split(r"\n## ", txt)[1:]:
            lines = blk.split("\n")
            sid = lines[0].split()[0]
            visual = next((l for l in lines if l.startswith("**Visual")), "")
            body = " ".join(l.strip() for l in lines[1:] if l.strip() and not l.startswith("**Visual") and not l.startswith(">"))
            out.append({"id": sid, "ep": f.stem, "visual": visual, "text": body})
    return out


def speakable(t):
    for k, v in sorted(PRON.items(), key=lambda kv: -len(kv[0])):
        t = re.sub(rf"(?<![\w-]){re.escape(k)}(?![\w-])", v, t)
    return t


def key():
    return (Path.home() / ".config/elevenlabs/key").read_text().strip()


def voice_settings():
    req = urllib.request.Request(f"https://api.elevenlabs.io/v1/voices/{VOICE}/settings", headers={"xi-api-key": key()})
    with urllib.request.urlopen(req, timeout=60) as r:
        return json.loads(r.read())


def tts(text, out, settings):
    """Satu paragraf utuh per request; simpan juga alignment per karakter untuk timing subtitle."""
    import base64
    body = {"text": text, "model_id": MODEL, "voice_settings": settings}
    req = urllib.request.Request(f"https://api.elevenlabs.io/v1/text-to-speech/{VOICE}/with-timestamps?output_format=mp3_44100_128",
                                 data=json.dumps(body).encode(), method="POST",
                                 headers={"xi-api-key": key(), "Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=300) as r:
        d = json.loads(r.read())
    out.write_bytes(base64.b64decode(d["audio_base64"]))
    al = d.get("alignment") or d.get("normalized_alignment")
    out.with_suffix(".json").write_text(json.dumps({"text": text, "alignment": al}, ensure_ascii=False), encoding="utf-8")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--count", action="store_true")
    ap.add_argument("--sample")
    ap.add_argument("--force", nargs="*", default=[])
    a = ap.parse_args()
    segs = segments()
    VO.mkdir(parents=True, exist_ok=True)
    (VO / "segments.json").write_text(json.dumps(segs, ensure_ascii=False, indent=1), encoding="utf-8")
    if a.count:
        per = {}
        for s in segs: per[s["ep"]] = per.get(s["ep"], 0) + len(speakable(s["text"]))
        print(per, "total", sum(per.values()))
        return
    todo = [s for s in segs if (a.sample is None or s["id"] == a.sample)]
    settings = SETTINGS or voice_settings()
    for s in todo:
        out = VO / f"{s['id']}.mp3"
        if out.exists() and s["id"] not in a.force: continue
        tts(speakable(s["text"]), out, settings)
        print("ok", s["id"], len(s["text"]), file=sys.stderr)


if __name__ == "__main__":
    main()
