# Narasi — Iterasi v1 (prompt awal, belum disempurnakan)

**Tool:** Claude Code (Claude Opus 5.5), 13 Des 2026
**Prompt:**

> Buatkan dialog NPC nenek penyihir untuk game survival malam hari.

**Output v1 (dipotong, apa adanya):**

> **Nenek Penyihir:** "Ah, akhirnya kau datang juga, wahai pengembara. Sudah lama sekali aku menunggu seseorang yang cukup berani untuk menginjakkan kaki di hutan terkutuk ini. Dahulu kala, hutan ini adalah tempat yang damai, penuh dengan nyanyian burung dan cahaya matahari yang hangat, sampai suatu malam bulan berubah merah dan kutukan kuno itu bangkit kembali dari tidurnya yang panjang..."
>
> **Pemain:** "Apa yang harus kulakukan?"
>
> **Nenek Penyihir:** "Kau harus menemukan tiga kristal suci yang tersebar di seluruh penjuru hutan, mengalahkan para penjaga kegelapan, lalu membawa kristal itu ke altar di puncak gunung sebelum fajar. Hanya dengan begitu kutukan ini bisa dipatahkan untuk selamanya. Tapi berhati-hatilah, karena..."

## Evaluasi (mengapa ditolak)

| Masalah | Dampak ke game |
|---|---|
| Satu kalimat 300+ karakter | Tidak muat di kotak dialog (±140 karakter / 2 baris) |
| Quest "3 kristal + altar + gunung" | Tidak ada di vertical slice → menjanjikan konten yang tidak ada (overscoping) |
| Tidak ada pilihan bercabang | Syarat "dialog percabangan" tidak terpenuhi |
| Tidak menjelaskan kontrol / mekanik | Pemain baru tidak tahu dash & lingkaran lompatan bos |
| Format prosa | Harus diketik ulang manual ke data game |

→ Lanjut ke prompt v2: `narasi_v2_prompt_final.md`.
