"""
Membuat musik AI (ElevenLabs Music) bisa di-loop tanpa "klik"/lompatan:
ekor lagu di-crossfade ke awal lagu (equal-power, default 2,5 detik).
Pakai: python3 Tools/make_loop.py <input.mp3> <output.wav> [crossfade_detik]
"""
import subprocess
import sys

import numpy as np
from scipy.io import wavfile

SR = 44100


def load(p):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", p, "-af", "loudnorm=I=-18", "-ar", str(SR), "-ac", "2",
                          "-f", "s16le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.int16).reshape(-1, 2).astype(np.float32) / 32768


def main(src, dst, xf=2.5):
    x = load(src)
    f = int(SR * float(xf))
    t = np.linspace(0, np.pi / 2, f)[:, None]
    head = x[:f] * np.sin(t) + x[-f:] * np.cos(t)       # ekor memudar ke awal
    loop = np.concatenate([head, x[f:-f]])
    loop /= max(1.0, np.abs(loop).max() / 0.98)
    wavfile.write(dst, SR, (loop * 32767).astype(np.int16))
    print(f"{dst}: {len(loop) / SR:.1f}s (crossfade {xf}s)")


if __name__ == "__main__":
    main(*sys.argv[1:])
