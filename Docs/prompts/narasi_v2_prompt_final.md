# Narasi — Iterasi v2 (prompt final)

**Tool:** Claude Code (Claude Opus 5.5), 13 Des 2026
**Output:** `NightSwarm/Assets/Resources/Dialog/nenek_wira.json` (dipakai langsung oleh `DialogueRunner`)

## Prompt

```
Peran: kamu penulis narasi game. Konteks: GDD Night Swarm v0.1 (terlampir) — game
survivors-like 2D; vertical slice = 1 kemah + 1 malam 5 menit; bos Raja Slime muncul di 3:00;
pemain: Brann (ksatria muda). Tone: fantasi gelap ringan, "imut-seram", bukan horor.

Tulis dialog bercabang untuk NPC "Nenek Wira", penjaga api unggun di kemah sebelum malam dimulai.
Syarat:
1. Bahasa Indonesia santai-puitis, sapaan "Nak". Maks 140 karakter per baris (kotak dialog 2 baris).
2. Node pertama punya 3 pilihan pemain (tujuan, tanya lore, terburu-buru); semua cabang bertemu lagi.
3. Selipkan tutorial secara natural: senjata otomatis, ambil kristal biru (XP), Spasi = dash,
   hindari lingkaran merah lompatan bos.
4. Satu node "berkah" dengan 3 pilihan yang mengubah gameplay:
   bless_heart (+30 HP), bless_might (+15% damage), bless_magnet (+50% radius XP).
5. Node "ready" dengan pilihan mulai malam (effect: start_night) atau tanya lagi soal Raja Slime.
6. Tambahkan barks pendek (≤70 karakter): night_start, boss_spawn, boss_half, boss_death
   (Raja Slime bicara lucu-mengancam, ada bunyi "GLORP").
7. Tambahkan epilog 1 kalimat dari Nenek Wira: win_boss, win_dawn, lose_early, lose_boss.
8. JANGAN menambah quest/lokasi/item yang tidak ada di game.
Format: JSON valid persis skema ini (tanpa komentar):
{ "start": "...", "nodes": [ { "id","speaker","text","next","effect","choices":[{"text","next","effect"}] } ],
  "barks": [ {"id","speaker","text"} ], "epilogues": [ {"id","speaker","text"} ] }
```

## Hasil & kurasi manual

- 14 node, 4 barks, 4 epilog (total 1.841 karakter). Baris terpanjang 126 karakter (lolos batas 140).
- Catatan kejujuran: dialog ditulis Claude Code langsung di sesi kerja dengan batasan di atas; teks prompt ini adalah formulasi tertulis batasan tersebut. Untuk Episode 3, jalankan ulang prompt ini di depan kamera sebagai demonstrasi.
- Diedit manual: "Hm?" di awal sapaan dipertahankan meski TTS ElevenLabs melewatkannya (dicek via Speech-to-Text).
- Divalidasi otomatis oleh `JsonUtility.FromJson<DialogueFile>` di Unity (tidak ada error parse).
- Setiap `id` dipakai juga sebagai nama file voice line ElevenLabs (`Resources/Audio/Voice/<id>.wav`).
