"""
Night Swarm - pipeline audio ElevenLabs
=======================================
1. voice  : membaca Assets/Resources/Dialog/nenek_wira.json lalu membuat voice line per node/bark/epilog
            (model eleven_multilingual_v2, bahasa Indonesia). Suara Raja Slime diproses ulang dengan
            ffmpeg (pitch turun + gema) agar lebih "monster".
2. sfx    : Sound Effects API untuk bunyi yang belum ada di soundbank AudioGen (panah, petir, raungan bos).
3. music  : Music API untuk musik latar (kemah, malam, bos, fajar).

API key dibaca dari file ~/.config/elevenlabs/key (atau env ELEVENLABS_API_KEY). JANGAN di-commit.
Pakai:  python3 Tools/elevenlabs_generate.py voice|sfx|music [--only id1,id2] [--force]
"""
import json
import os
import subprocess
import sys
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
RES = ROOT / "Assets" / "Resources"
RAW = ROOT.parent / "ai_raw" / "elevenlabs"
API = "https://api.elevenlabs.io/v1"

VOICES = {
    "Nenek Wira": "1I3evyzurRZF3rrKoV1A",  # Voice Design: nenek penyihir hutan, serak & hangat
    "Raja Slime": "4V3XZSJwUp2XSZRohhHc",  # Voice Design: raja slime, berat & "berlendir"
    "Brann": "TMvmhlKUioQA4U7LOoko",       # "Fajar - Clear and Calm" (Voice Library)
}
VOICE_SETTINGS = {
    "Nenek Wira": {"stability": 0.45, "similarity_boost": 0.8, "style": 0.35, "use_speaker_boost": True},
    "Raja Slime": {"stability": 0.3, "similarity_boost": 0.75, "style": 0.6, "use_speaker_boost": True},
    "Brann": {"stability": 0.5, "similarity_boost": 0.8, "style": 0.2, "use_speaker_boost": True},
}

SFX = {
    "NS_SFX_Arrow": ("A single wooden arrow released from a short bow: quick string twang and a fast airy whoosh. "
                     "Close-up, dry, no music, no voice. Fantasy game sound effect.", 0.8),
    "NS_SFX_Lightning": ("A sharp magical lightning bolt striking the ground: bright electric crackle and zap "
                         "followed by a short punchy thunder crack. No music, no voice. Fantasy game sound effect.", 1.3),
    "NS_SFX_BossRoar": ("A giant slime monster king roaring: deep, wet, gurgling and bubbly roar, menacing but slightly "
                        "comedic, with a squelchy tail. No music. Fantasy game boss sound effect.", 2.6),
}

MUSIC = {
    "NS_MUS_Night": ("Fast-paced dark fantasy chiptune battle loop for a pixel-art survival game at night under a blood "
                     "red moon. 140 BPM, driving 16-bit synth bass, square-wave lead melody, retro drum machine, "
                     "tense but fun, seamless loop, instrumental, no vocals.", 90000),
    "NS_MUS_Boss": ("Intense chiptune boss battle music for a pixel-art game: a giant slime king attacks. 160 BPM, "
                    "aggressive 16-bit synth arpeggios, heavy bass, dramatic minor key, epic and slightly comedic, "
                    "seamless loop, instrumental, no vocals.", 60000),
    "NS_MUS_Camp": ("Calm, mysterious campfire music for a dark fantasy pixel-art game: soft 16-bit synth pads, gentle "
                    "music box melody, crackling warmth, slow 80 BPM, cozy but eerie forest at night, seamless loop, "
                    "instrumental, no vocals.", 60000),
    "NS_MUS_Dawn": ("Short triumphant victory jingle for a pixel-art game as the sun rises after a long night: bright "
                    "major key 16-bit synth fanfare, hopeful and warm, ends with a sustained chord, instrumental.", 15000),
}


def key():
    # file lebih diutamakan daripada env (env di mesin ini bisa milik akun lain)
    p = Path.home() / ".config" / "elevenlabs" / "key"
    k = p.read_text().strip() if p.exists() else os.environ.get("ELEVENLABS_API_KEY")
    if not k:
        sys.exit("API key ElevenLabs tidak ditemukan")
    return k


def post(path, body, out: Path, accept="audio/mpeg"):
    req = urllib.request.Request(API + path, data=json.dumps(body).encode(), method="POST",
                                 headers={"xi-api-key": key(), "Content-Type": "application/json", "Accept": accept})
    try:
        with urllib.request.urlopen(req, timeout=300) as r:
            out.write_bytes(r.read())
    except urllib.error.HTTPError as e:
        sys.exit(f"HTTP {e.code} untuk {path}: {e.read().decode()[:400]}")


def ffmpeg(*args):
    subprocess.run(["ffmpeg", "-y", "-v", "error", *args], check=True)


def lines():
    d = json.loads((RES / "Dialog" / "nenek_wira.json").read_text())
    for n in d["nodes"]:
        yield n["id"], n["speaker"], n["text"]
    for group in ("barks", "epilogues"):
        for n in d[group]:
            yield n["id"], n["speaker"], n["text"]


def gen_voice(only, force):
    out_dir = RES / "Audio" / "Voice"
    out_dir.mkdir(parents=True, exist_ok=True)
    RAW.mkdir(parents=True, exist_ok=True)
    total = 0
    for vid, speaker, text in lines():
        if only and vid not in only:
            continue
        final = out_dir / f"{vid}.wav"
        if final.exists() and not force:
            continue
        raw = RAW / f"voice_{vid}.mp3"
        body = {"text": text, "model_id": "eleven_multilingual_v2",
                "voice_settings": VOICE_SETTINGS[speaker]}
        post(f"/text-to-speech/{VOICES[speaker]}?output_format=mp3_44100_128", body, raw)
        total += len(text)
        if speaker == "Raja Slime":
            # finishing manual: pitch -2 semitone, sedikit gema gua, kompresi
            ffmpeg("-i", str(raw), "-af",
                   "asetrate=44100*0.89,aresample=44100,atempo=1.12,aecho=0.8:0.6:60:0.25,acompressor,loudnorm=I=-16",
                   "-ar", "44100", "-c:a", "pcm_s16le", str(final))
        else:
            ffmpeg("-i", str(raw), "-af", "highpass=f=70,loudnorm=I=-16", "-ar", "44100", "-c:a", "pcm_s16le", str(final))
        print(f"voice {vid:14s} [{speaker}] {len(text)} karakter")
    print("total karakter:", total)


def gen_sfx(only, force):
    out_dir = RES / "Audio" / "SFX"
    for name, (prompt, dur) in SFX.items():
        if only and name not in only:
            continue
        final = out_dir / f"{name}.wav"
        if final.exists() and not force:
            continue
        raw = RAW / f"{name}.mp3"
        post("/sound-generation?output_format=mp3_44100_128",
             {"text": prompt, "duration_seconds": dur, "prompt_influence": 0.6}, raw)
        # trim hening di awal (onset cepat = terasa responsif), normalisasi
        ffmpeg("-i", str(raw), "-af", "silenceremove=start_periods=1:start_threshold=-45dB,loudnorm=I=-14",
               "-ar", "44100", "-c:a", "pcm_s16le", str(final))
        print("sfx", name)


def gen_music(only, force):
    out_dir = RES / "Audio" / "Music"
    for name, (prompt, ms) in MUSIC.items():
        if only and name not in only:
            continue
        final = out_dir / f"{name}.wav"
        if final.exists() and not force:
            continue
        raw = RAW / f"{name}.mp3"
        post("/music?output_format=mp3_44100_128", {"prompt": prompt, "music_length_ms": ms}, raw)
        ffmpeg("-i", str(raw), "-af", "loudnorm=I=-18", "-ar", "44100", "-c:a", "pcm_s16le", str(final))
        print("music", name)


if __name__ == "__main__":
    mode = sys.argv[1]
    only = None
    if "--only" in sys.argv:
        only = set(sys.argv[sys.argv.index("--only") + 1].split(","))
    force = "--force" in sys.argv
    {"voice": gen_voice, "sfx": gen_sfx, "music": gen_music}[mode](only, force)
