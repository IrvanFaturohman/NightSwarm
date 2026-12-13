"""
Night Swarm - SFX UI chiptune (prosedural, tanpa AI).
GDD bagian 11 meminta "ambil XP (nada naik bertahap)" & "level up" bergaya chiptune.
Bunyi sesederhana ini lebih presisi dibuat dengan sintesis daripada dengan model AI audio
(AudioGen cenderung menghasilkan noise/reverb untuk nada murni pendek).
Output: Assets/Resources/Audio/SFX/NS_SFX_Pickup.wav, NS_SFX_LevelUp.wav, NS_SFX_UIClick.wav
"""
from pathlib import Path

import numpy as np
from scipy.io import wavfile

SR = 44100
OUT = Path(__file__).resolve().parent.parent / "Assets" / "Resources" / "Audio" / "SFX"


def square(freq, dur, duty=0.5):
    t = np.arange(int(SR * dur)) / SR
    return np.where((t * freq) % 1.0 < duty, 1.0, -1.0)


def env(n, a=0.005, r=0.08):
    e = np.ones(n)
    na, nr = int(SR * a), int(SR * r)
    e[:na] = np.linspace(0, 1, na)
    if nr < n:
        e[-nr:] = np.linspace(1, 0, nr) ** 2
    return e


def save(name, x, gain=0.5):
    x = x / (np.max(np.abs(x)) + 1e-9) * gain
    OUT.mkdir(parents=True, exist_ok=True)
    wavfile.write(OUT / name, SR, (x * 32767).astype(np.int16))
    print(name, f"{len(x) / SR:.2f}s")


# Pickup: dua nada naik cepat (pitch dinaikkan lagi oleh AudioManager saat beruntun)
a = square(1318.5, 0.04, 0.25)
b = square(1975.5, 0.07, 0.25)
x = np.concatenate([a * env(len(a), r=0.01), b * env(len(b), r=0.06)])
save("NS_SFX_Pickup.wav", x, 0.35)

# Level up: arpeggio mayor naik C-E-G-C + kilau
notes = [523.25, 659.25, 783.99, 1046.5, 1318.5]
parts = []
for i, f in enumerate(notes):
    d = 0.07 if i < len(notes) - 1 else 0.35
    s = square(f, d, 0.5) * 0.6 + square(f * 2, d, 0.25) * 0.3
    parts.append(s * env(len(s), r=0.03 if i < len(notes) - 1 else 0.3))
save("NS_SFX_LevelUp.wav", np.concatenate(parts), 0.45)

# UI click: blip pendek
c = square(880, 0.035, 0.125)
save("NS_SFX_UIClick.wav", c * env(len(c), r=0.025), 0.3)
