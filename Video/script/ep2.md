# Episode 2 — Membuat Aset Visual & Audio dengan AI (target ±9 menit)

## e2_01 — Pembuka
**Visual:** grid semua sprite final di atas latar ungu.

Di episode ini kita membuat seluruh aset game: gambar dengan Figma AI, lalu suara, efek, dan musik dengan ElevenLabs. Kita juga akan melihat beberapa kegagalan AI dan cara kami mengatasinya.

## e2_02 — Prompt awal yang gagal
**Visual:** prompt "pixel art knight character for a game" → gambar 01_knight_initial.

Kita mulai dari karakter utama, Brann. Prompt pertama kami sangat singkat: pixel art knight character for a game. Hasilnya terlihat bagus sekilas, tetapi tidak bisa dipakai. AI membuat puluhan pose dalam satu lembar, menambahkan label teks, latar belakangnya putih, dan warnanya tidak sesuai palet di GDD. Yang paling bermasalah, setiap pose terlihat seperti karakter yang sedikit berbeda.

## e2_03 — Prompt final
**Visual:** prompt final ditampilkan per bagian dengan sorotan warna: subjek, gaya, palet, pose, komposisi, larangan, latar magenta → gambar 02_knight_refined.

Prompt final kami jauh lebih panjang dan terstruktur. Pertama, subjek beserta ciri khasnya: ksatria muda bertubuh pendek, helm bulat dengan jambul merah, dan jubah ungu. Kedua, gaya: pixel art enam belas bit dengan outline gelap satu piksel. Ketiga, palet warna dalam kode hex dari GDD. Keempat, pose dan sudut kamera: menghadap kanan, tampak atas tiga perempat. Kelima, komposisi: tepat satu karakter, sekitar enam puluh persen kanvas. Keenam, larangan: tanpa teks, tanpa pose tambahan, tanpa bayangan. Terakhir, latar belakang magenta polos. Warna magenta dipilih karena hampir tidak pernah muncul di karakter, sehingga mudah dihapus secara otomatis.

## e2_04 — Template untuk semua aset
**Visual:** montase 11 hasil Figma (slime, kelelawar, tengkorak, Raja Slime, Nenek Wira, tile, props, ikon, efek, key art).

Setelah polanya ketemu, kami memakainya sebagai template untuk sebelas aset lain. Cukup bagian subjeknya yang diganti, misalnya slime hijau dengan mata merah, atau Raja Slime dengan mahkota emas. Karena gaya, palet, dan aturan komposisinya sama, semua aset terlihat berasal dari satu game. Untuk aset kecil seperti properti dan ikon, kami meminta satu lembar berisi tiga kali dua atau tiga kali tiga objek, lalu memotongnya dengan skrip.

## e2_05 — Kurasi: chroma key
**Visual:** fig_chroma (jamur mentah → v1 bolong → v2 bersih); potongan kode flood fill.

Hasil AI tidak langsung masuk ke game. Skrip Python kami memprosesnya dulu. Langkah pertama adalah menghapus latar magenta. Versi pertama skrip menghapus semua piksel yang warnanya mirip magenta, dan ternyata itu merusak jamur ungu: tudungnya ikut berlubang. Solusinya, versi kedua memakai flood fill dari tepi gambar. Skrip hanya menghapus area magenta yang tersambung ke pinggir kanvas, sehingga warna ungu di dalam objek tetap aman.

## e2_06 — Kurasi: menjadi pixel art asli
**Visual:** zoom gambar 1024 px (grid piksel tidak rata) → sprite 26×40 diperbesar.

Masalah kedua: gambar dari AI hanya bergaya pixel art. Ukurannya seribu dua puluh empat piksel dan grid pikselnya tidak rata. Kami mengecilkannya menjadi sprite sungguhan, misalnya Brann menjadi dua puluh enam kali empat puluh piksel, dengan filter box dan ambang transparansi. Di Unity, sprite diimpor dengan filter point dan tiga puluh dua piksel per unit, sehingga tetap tajam saat diperbesar.

## e2_07 — Kegagalan: animasi
**Visual:** zoom beberapa pose di 01_knight_initial (helm/pedang berubah); lalu footage Brann berjalan dengan bob dan squash.

Lembar hasil prompt pertama tadi sebenarnya juga memperlihatkan masalah lain. Kalau beberapa pose diperbesar, helm, pedang, bahkan proporsi tubuhnya berubah di setiap gambar. Artinya, model gambar belum bisa menjaga konsistensi satu karakter di banyak frame, sehingga lembar seperti ini tidak bisa dipakai sebagai animasi. Solusi kami adalah memakai satu pose saja, lalu membuat animasi secara prosedural di kode: karakter sedikit memantul saat berjalan, memipih saat mendarat, dan miring sesuai arah gerak. Hasilnya justru terlihat hidup dan konsisten.

## e2_08 — Tile tanah
**Visual:** zoom titik temu 4 tile: tile mentah (garis sambungan halus) → setelah make_seamless.

Untuk tanah, kami meminta tekstur hutan yang seamless atau bisa diulang. Hasilnya hampir berhasil, tetapi saat empat tile disusun dan diperbesar, masih ada garis sambungan halus di tepinya. Dalam game, garis seperti ini berulang di seluruh arena dan membentuk pola kotak-kotak. Kami memperbaikinya dengan teknik klasik: menggeser gambar setengah ukurannya, lalu mencampur tepinya. Kami juga menggelapkannya sedikit supaya karakter dan musuh lebih mudah terlihat.

## e2_09 — Audio: suara tokoh
**Visual:** halaman Voice Design; tiga preview Nenek Wira dengan grafik pitch.

Sekarang audio. Nenek Wira butuh suara nenek Indonesia yang hangat dan sedikit serak. Pilihan suara bawaan terdengar terlalu muda atau berlogat asing, jadi kami memakai fitur Voice Design di ElevenLabs. Fitur ini membuat suara baru hanya dari deskripsi teks, tanpa meniru suara orang sungguhan. Deskripsinya: nenek berusia tujuh puluhan, penyihir hutan yang bijak, suara hangat, sedikit serak, tempo lambat, dengan aksen Indonesia. AI memberi tiga pilihan. Kami membandingkannya dengan mendengarkan sekaligus mengukur nada dasarnya, lalu memilih yang paling rendah dan paling serak.

## e2_10 — Audio: Raja Slime
**Visual:** waveform sebelum/sesudah; teks rantai filter ffmpeg.

Untuk Raja Slime, kami mendesain suara monster yang berat dan berlendir. Supaya lebih lucu sekaligus mengancam, hasil TTS-nya kami olah lagi dengan ffmpeg: nada diturunkan dua semitone, ditambah gema seperti di gua, lalu dikompres. Semua teks dialog dikirim lewat model multilingual, dan setiap file diberi nama sesuai id dialognya, sehingga game tahu suara mana yang diputar.

## e2_11 — Quality check AI ke AI
**Visual:** output Speech-to-Text: teks asli vs transkrip, bahasa "ind".

Bagaimana memastikan pelafalannya benar? Kami memakai AI lagi, yaitu Speech-to-Text, untuk mentranskrip hasil suara lalu membandingkannya dengan naskah. Hasilnya cocok, dan bahasanya terdeteksi sebagai Bahasa Indonesia. Kami juga menemukan bahwa TTS kadang melewatkan seruan pendek seperti "Hm?" di awal kalimat. Hal kecil seperti ini baru ketahuan jika dicek.

## e2_12 — Efek suara & musik
**Visual:** daftar prompt SFX dengan durasi; diagram crossfade loop musik.

Efek suara pertarungan seperti tebasan dan pukulan kami ambil dari praktikum audio sebelumnya, yang dibuat dengan AudioGen. Untuk panah, petir, dan raungan bos, kami memakai fitur sound effects ElevenLabs dengan prompt yang spesifik, termasuk durasinya, dan larangan memakai musik atau suara manusia. Musik dibuat dengan fitur Music: satu lagu tenang untuk kemah, satu lagu cepat untuk malam, satu lagu bos, dan jingle fajar. Masalahnya, musik dari AI tidak bisa diputar berulang dengan mulus. Kami menyambung ujung lagu ke awalnya dengan crossfade dua setengah detik, sehingga loop-nya tidak terdengar patah.

## e2_13 — Bug ukuran file
**Visual:** ls ukuran file 69 MB → 15 MB.

Satu kejutan terakhir: setelah volume dinormalkan, ukuran file musik membengkak sampai enam puluh sembilan megabyte. Penyebabnya, filter loudnorm di ffmpeg diam-diam menaikkan sample rate ke seratus sembilan puluh dua kilohertz. Setelah sample rate dipaksa kembali ke empat puluh empat koma satu kilohertz, ukurannya turun sekitar empat kali lipat. Pelajarannya, hasil pipeline otomatis tetap harus diperiksa.

## e2_14 — Penutup
**Visual:** contact sheet aset + putar potongan musik malam.

Sekarang semua aset sudah siap: gambar, suara, efek, dan musik. Di episode ketiga, kita menyatukannya menjadi game dengan kode, shader, dan dialog bercabang.
