# Log Prompt Aset Visual (Figma AI — `generate_image`, model gpt-image-2.5-flare)

File Figma: "Night Swarm — AI Asset Generation" (13 Des 2026). Hasil mentah 1024 px ada di `ai_raw/`.
Semua gambar diproses `NightSwarm/Tools/ai_asset_pipeline.py` (chroma key → potong sheet → downscale pixel art).

## Iterasi 1 — prompt awal (DITOLAK)
`01_knight_initial.png`
```
pixel art knight character for a game
```
Masalah: keluar 1 sprite sheet berisi ±25 pose + label teks + palet warna, background putih,
warna biru-perak tidak cocok palet GDD, pose antar-frame tidak konsisten → tidak bisa dipakai langsung.

## Iterasi 2 — prompt final (template gaya)
Pola: **[subjek + ciri khas] + [gaya: 16-bit pixel art, outline 1 px] + [palet hex dari GDD] +
[pose/arah/sudut kamera] + [komposisi: 1 objek, % kanvas] + [larangan: no text/shadow/ground] +
[background magenta #FF00FF untuk chroma key]**

| File | Prompt (inti, sisanya mengikuti template) |
|---|---|
| 02_knight_refined | Brann, short stocky young knight, round steel helmet with small red plume, dark purple cape, short sword, chibi proportions; facing right, idle, 3/4 top-down; ~60% canvas |
| 03_slime | small cute-spooky green slime, two glowing red eyes, tiny fang, glossy jelly, slightly desaturated |
| 04_bat | small cute-spooky night bat, wings spread wide, big ears, glowing red eyes |
| 05_skeleton | small cute-spooky skeleton warrior, rusty bone club, cracked skull, red eye sockets, tattered purple loincloth, walking pose |
| 06_slime_king | Slime King boss: huge menacing green slime, crooked golden crown with red gems, angry red eyes, wide fanged grin, small slimes and bones inside translucent body; ~75% canvas |
| 07_nenek_wira | elderly forest witch guarding a campfire, long white braided hair, deep green hooded shawl, wooden staff with glowing blue crystal lantern, belt pouches; facing left |
| 08_ground | seamless tileable top-down dark haunted forest floor, short dark grass, pebbles, fallen leaves, low contrast so characters stay readable; flat orthographic, no objects |
| 09_props | sheet 3x2: tall dark pine, gnarled dead oak, mossy boulder, glowing purple mushrooms, cracked gravestone, thorny bush with red berries |
| 10_icons | sheet 3x3 icons on dark purple #2E1A47 rounded tiles with gold border: sword, arrow, lightning, thorn ring, red fist, blue hourglass, heart, winged boot, magnet |
| 11_fx | sheet 2x2: cyan #4CC9F0 crystal gem (XP), wooden arrow pointing right, small campfire, closed golden chest |
| 12_keyart | key art 16:9: huge blood-red moon (#E94F37), purple sky, chibi knight raising sword surrounded by slimes, bats, skeletons; cyan gems; empty top third for logo; no text |

Contoh prompt lengkap (02_knight_refined):
```
A single game sprite of Brann, a short stocky young knight with a round steel helmet with a small red
plume, dark purple cape, holding a short sword, cute chibi proportions (big head, small body). 16-bit
pixel art, chunky visible pixels, clean 1-pixel dark outline, limited palette: dark purple #2E1A47, deep
forest green #1F4D3A, steel grey, warm skin tone, blood-moon red #E94F37 accents. Full body, facing
right, idle standing pose, 3/4 top-down view like classic action RPGs. Exactly one character, centered,
occupying about 60% of the canvas. No text, no labels, no extra poses, no shadow, no ground. Isolated on
a perfectly flat solid magenta background (#FF00FF) filling the entire canvas.
```

## Troubleshooting saat AI "gagal"
1. **Sprite sheet animasi tidak konsisten** (iterasi 1) → minta 1 pose saja, animasi dibuat prosedural di
   kode (bob, squash-stretch, tilt) — `PlayerController.cs`, `Enemy.cs`.
2. **Chroma key v1 menghapus jamur ungu** (warna mirip magenta) → v2 flood-fill dari tepi gambar.
3. **"Seamless" tidak benar-benar seamless** → offset 50% + blend silang manual (`make_seamless`).
4. **Gambar 1024 px bukan pixel art asli** (grid tidak rata) → downscale filter BOX + threshold alpha,
   import Point filter 32 PPU.
5. **Musuh tenggelam di tanah gelap** → shader `SpriteFlash` memberi outline ungu tua untuk musuh,
   outline krem untuk pemain.
