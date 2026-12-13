# Checklist Upload Tugas — Night Swarm

Urutan yang disarankan: link YouTube dan itch.io dibutuhkan oleh lembar pengumpulan.

## 1. YouTube (±30 menit, termasuk proses upload)
- [ ] Unggah 4 video dari `Video/render/NightSwarm_Ep1.mp4` … `Ep4.mp4`
- [ ] Judul dan deskripsi: salin dari `Video/youtube.md`
- [ ] Thumbnail: `Upload/youtube/thumbnail_ep1.png` … `ep4.png` (custom thumbnail butuh channel terverifikasi nomor HP)
- [ ] Subtitle: Subtitles → Upload file → "With timing" → `Video/render/NightSwarm_EpN.srt` (Indonesia)
- [ ] "Altered or synthetic content" → **Yes** (narasi suara AI)
- [ ] Audience: "No, it's not made for kids"
- [ ] Buat playlist **Night Swarm — Membuat Game dengan Generative AI**, urutkan Ep1 → Ep4
- [ ] Visibility: Public atau Unlisted (sesuai ketentuan dosen)

## 2. itch.io (±10 menit)
- [ ] Ikuti `Upload/itch/itch_page.md` (form, gambar, deskripsi)
- [ ] Setelah playlist jadi, ganti `[ISI LINK PLAYLIST]` di deskripsi itch.io
- [ ] Buka halaman game, pastikan game berjalan di browser

## 3. GitHub (opsional, ±3 menit)
- [ ] Settings → General → Social preview → upload `Upload/github/social_preview_1280x640.png`
- [ ] About (ikon gerigi) → Website: `https://irvanfaturohman.github.io/NightSwarm/`, Topics: `unity`, `game`, `generative-ai`, `survivors-like`, `pixel-art`

## 4. Isi link → generate lembar pengumpulan
- [ ] Isi `Upload/links.json` (playlist, ep1–ep4, itch), atau kirim link-nya ke Claude
- [ ] Jalankan `python3 Video/tools/make_submission.py`. Hasilnya `Upload/ethol/Pengumpulan_NightSwarm.pdf` dan `teks_pengumpulan.txt`
- [ ] Tambahkan link playlist ke README repo

## 5. ethol (sebelum minggu ke-16, tidak menerima keterlambatan)
- [ ] Tempel isi `Upload/ethol/teks_pengumpulan.txt` di kolom jawaban/komentar
- [ ] Lampirkan `Upload/ethol/PromptLogBook_NightSwarm.pdf` (wajib)
- [ ] Lampirkan `Upload/ethol/Pengumpulan_NightSwarm.pdf` (lembar ringkasan dan link)
- [ ] Bila diminta file build: `Builds/NightSwarm_WebGL_itch.zip`, atau cukup link Release
