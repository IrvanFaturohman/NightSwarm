# Night Swarm — Malam Pertama

Vertical slice game *survivors-like* 2D top-down (3–5 menit) untuk Project **Video Tutorial Series —
Kecerdasan Buatan Generatif untuk Game**. Seluruh aset visual, audio, narasi, dan kode dibuat dengan
bantuan Generative AI, lalu dikurasi dan diintegrasikan di Unity 6.

![Key art](Docs/img/shot_menu.png)

**Main di browser:** https://irvanfaturohman.github.io/NightSwarm/ · **itch.io:** https://irvantesting.itch.io/night-swarm ·
**Playlist YouTube:** https://www.youtube.com/playlist?list=PLDdaimlRhJBA

| ![Kemah](Upload/itch/screenshots/01_kemah_dialog.png) | ![Kawanan](Upload/itch/screenshots/02_kawanan_kelelawar.png) | ![Bos](Upload/itch/screenshots/04_lompatan_bos.png) |
|---|---|---|

| Anggota | NRP |
|---|---|
| Irvan Faturohman | 5224600093 |
| Yoas Nevil Sandy Samudra | 5224600094 |
| Daffa Al Qomaro | 5224600107 |

## Gameplay
1. **Kemah:** bicara dengan Nenek Wira (dialog bercabang, voice acting). Pilih satu **berkah**
   (+30 HP / +15% damage / +50% radius XP).
2. **Malam (5 menit):** senjata menyerang otomatis. Kumpulkan kristal biru → naik level → pilih
   1 dari 3 upgrade (4 senjata, 5 pasif). Gelombang slime, kelelawar, dan tengkorak.
3. **3:00 — Raja Slime:** bos melompat; hindari lingkaran merah. Kalahkan bos atau bertahan sampai
   fajar (5:00) untuk menang. Epilog berbeda untuk tiap akhir.

Kontrol: **WASD/Panah** gerak · **Spasi** dash · **E/Enter** bicara · **Esc** pause · gamepad didukung.
Tombol **F8** menyalakan *autopilot* (demo/tes otomatis).

## Penggunaan Generative AI (4 dari 4 bagian)
| Bagian | Tool | Hasil |
|---|---|---|
| Visual | Figma AI (`generate_image`, gpt-image-2.5-flare) | sprite karakter, musuh, bos, NPC, tile, prop, ikon, efek, key art |
| Narasi | Claude Code (Claude Opus 5.5) | lore, dialog bercabang JSON, bark bos, 4 epilog |
| Audio | ElevenLabs (Voice Design, TTS multilingual v2, Sound Effects, Music) + AudioGen/AudioLDM 2 | 22 voice line Bahasa Indonesia, SFX, 4 musik, ambience |
| Code & Shader | Claude Code (Claude Opus 5.5) | seluruh skrip C#, shader HLSL URP 2D, pipeline Python |

Detail prompt (awal vs final), troubleshooting, dan refleksi: **[Docs/PromptLogBook_NightSwarm.pdf](Docs/PromptLogBook_NightSwarm.pdf)**.
Log prompt mentah ada di [Docs/prompts/](Docs/prompts/). Hasil mentah AI (sebelum dikurasi) ada di [ai_raw/](ai_raw/).

## Struktur repo
```
NightSwarm/                  Proyek Unity 6000.3.9f1 (URP 2D)
  Assets/Scripts/Runtime/    Gameplay (GameManager, Player, Enemy, Weapon, Dialogue, UI, ...)
  Assets/Scripts/Editor/     Import otomatis aset AI + menu build "Night Swarm/..."
  Assets/Shaders/            SpriteFlash (hit flash + outline), SpriteAdditive
  Assets/Resources/          Art, Audio, Dialog, Fonts (dimuat saat runtime)
  Tools/                     Pipeline Python: kurasi gambar AI, generator ElevenLabs, loop musik
ai_raw/                      Output mentah Figma AI & ElevenLabs
Docs/                        Prompt Log Book (PDF + HTML), log prompt per bagian
```

## Menjalankan dari source
1. Buka folder `NightSwarm/` dengan Unity **6000.3.9f1** (modul WebGL/macOS bila ingin build).
2. Scene: `Assets/Scenes/Main.unity` → Play.
3. Build: menu **Night Swarm → 2. Build WebGL** atau **3. Build macOS** (output ke `../Builds/`).

Regenerasi aset (opsional):
```bash
cd NightSwarm
python3 Tools/ai_asset_pipeline.py ../ai_raw          # gambar mentah -> sprite pixel art
python3 Tools/elevenlabs_generate.py voice|sfx|music   # butuh API key di ~/.config/elevenlabs/key
```

Rekam footage (dipakai untuk video tutorial):
```bash
"NightSwarm.app/Contents/MacOS/Night Swarm" -capture out/run -captureSeconds 300 -autopilot \
  -ffmpeg /opt/homebrew/bin/ffmpeg -screen-width 1280 -screen-height 720 -screen-fullscreen 0
```

## Kredit & lisensi
- Kode: MIT (lihat `LICENSE`).
- Aset yang dihasilkan AI hanya untuk keperluan non-komersial/akademik. SFX AudioGen memakai bobot
  model berlisensi CC-BY-NC 4.0. Output Figma AI dan ElevenLabs mengikuti ketentuan layanan masing-masing.
- Font: Press Start 2P (CodeMan38) dan VT323 (Peter Hull), SIL Open Font License 1.1.
- Suara karakter dibuat dengan ElevenLabs Voice Design (sintetis), bukan kloning suara orang nyata.
