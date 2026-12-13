# Checklist Upload Tugas — Night Swarm

**Status 13 Des 2026:** YouTube, itch.io, dan link sudah selesai. Tinggal langkah 5 (ethol); langkah 3 opsional.

Urutan yang disarankan: link YouTube dan itch.io dibutuhkan oleh lembar pengumpulan.

## 1. YouTube (±30 menit, termasuk proses upload)
- [x] Unggah 4 video dari `Video/render/NightSwarm_Ep1.mp4` … `Ep4.mp4`
- [x] Judul dan deskripsi: salin dari `Video/youtube.md`
- [x] Thumbnail: `Upload/youtube/thumbnail_ep1.png` … `ep4.png` (custom thumbnail butuh channel terverifikasi nomor HP)
- [x] Subtitle: Subtitles → Upload file → "With timing" → `Video/render/NightSwarm_EpN.srt` (Indonesia)
- [x] "Altered or synthetic content" → **Yes** (narasi suara AI)
- [x] Audience: "No, it's not made for kids"
- [x] Buat playlist **Night Swarm — Membuat Game dengan Generative AI**, urutkan Ep1 → Ep4
- [x] Visibility: Public atau Unlisted (sesuai ketentuan dosen)

## 2. itch.io (±10 menit)
- [x] Ikuti `Upload/itch/itch_page.md` (form, gambar, deskripsi)
- [x] Setelah playlist jadi, ganti `[ISI LINK PLAYLIST]` di deskripsi itch.io
- [x] Buka halaman game, pastikan game berjalan di browser

## 3. GitHub (opsional, ±3 menit)
- [ ] Settings → General → Social preview → upload `Upload/github/social_preview_1280x640.png`
- [ ] About (ikon gerigi) → Website: `https://irvanfaturohman.github.io/NightSwarm/`, Topics: `unity`, `game`, `generative-ai`, `survivors-like`, `pixel-art`

## 4. Isi link → generate lembar pengumpulan
- [x] Isi `Upload/links.json` (playlist, ep1–ep4, itch), atau kirim link-nya ke Claude
- [x] Jalankan `python3 Video/tools/make_submission.py`. Hasilnya `Upload/ethol/Pengumpulan_NightSwarm.pdf` dan `teks_pengumpulan.txt`
- [x] Tambahkan link playlist ke README repo

## 5. ethol (sebelum minggu ke-16, tidak menerima keterlambatan)
- [ ] Tempel isi `Upload/ethol/teks_pengumpulan.txt` di kolom jawaban/komentar
- [ ] Lampirkan `Upload/ethol/PromptLogBook_NightSwarm.pdf` (wajib)
- [ ] Lampirkan `Upload/ethol/Pengumpulan_NightSwarm.pdf` (lembar ringkasan dan link)
- [ ] Bila diminta file build: `Builds/NightSwarm_WebGL_itch.zip`, atau cukup link Release
