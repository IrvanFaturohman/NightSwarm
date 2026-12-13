# Episode 1 — Dari Ide ke Pipeline AI (target ±6 menit)

> Format: setiap `## id` = satu segmen. **Visual** = apa yang tampil di layar. Paragraf setelahnya = narasi (dibacakan apa adanya).

## e1_01 — Hook
**Visual:** footage malam + bos Raja Slime melompat, potong cepat; judul "Night Swarm — Membuat Game dengan Generative AI".

Apa jadinya kalau satu game kecil dibuat dengan bantuan kecerdasan buatan di setiap bagiannya? Gambar karakternya, suara tokohnya, musiknya, dialognya, sampai kode program dan shader-nya. Di seri ini kami akan menunjukkan prosesnya dari awal sampai akhir, termasuk bagian ketika AI gagal dan bagaimana kami memperbaikinya.

## e1_02 — Perkenalan
**Visual:** kartu tim (nama + NRP), logo mata kuliah.

Kami dari kelompok Night Swarm, mata kuliah Kecerdasan Buatan Generatif untuk Game. Seri ini terdiri dari empat episode. Episode pertama membahas ide, dokumen desain, dan rancangan pipeline AI. Episode kedua membuat aset visual dan audio. Episode ketiga membahas kode, shader, narasi, dan cara menyatukannya di Unity. Episode keempat memperlihatkan gameplay lengkap dan refleksi kami.

## e1_03 — Konsep game
**Visual:** key art menu; diagram alur Kemah → Malam 5 menit → Bos 3:00 → Fajar.

Game kami bernama Night Swarm, Malam Pertama. Genrenya survivors-like: pemain hanya bergerak dan menghindar, sementara senjata menyerang secara otomatis. Tantangannya datang dari jumlah musuh yang terus bertambah. Kami membatasi lingkupnya menjadi satu vertical slice, yaitu potongan kecil game yang sudah bisa dimainkan utuh dalam tiga sampai lima menit. Pemain mulai di kemah, berbicara dengan Nenek Wira, memilih satu berkah, lalu bertahan satu malam. Di menit ketiga, bos Raja Slime muncul. Pemain menang jika mengalahkan bos atau bertahan sampai fajar.

## e1_04 — GDD
**Visual:** halaman GDD v0.1 (scroll), sorot bagian pilar desain, daftar musuh, angka balancing.

Semua berawal dari dokumen desain game, atau GDD, yang kami tulis pada workshop sebelumnya. Di sana sudah ada pilar desain, daftar senjata, tiga jenis musuh, bos, dan palet warna. Dokumen ini penting karena menjadi konteks yang kami berikan ke setiap AI. Pelajaran pertama kami sederhana: AI bekerja jauh lebih baik ketika diberi batasan yang jelas. Tanpa GDD, AI cenderung menambah fitur yang tidak kita butuhkan.

## e1_05 — Empat bagian GenAI
**Visual:** tabel 4 kolom: Visual / Narasi / Audio / Code & Shader dengan logo tool masing-masing.

Tugas ini mensyaratkan minimal tiga dari empat bagian memakai AI generatif. Kami memakai keempatnya. Untuk visual, kami memakai Figma AI untuk membuat sprite karakter, musuh, ikon, tile tanah, dan key art. Untuk narasi dan kode, kami memakai Claude Code, asisten pemrograman berbasis model Claude. Untuk audio, kami memakai ElevenLabs untuk suara tokoh, efek suara, dan musik, ditambah AudioGen dan AudioLDM dari praktikum audio sebelumnya.

## e1_06 — Pipeline
**Visual:** diagram pipeline: Prompt → output mentah (ai_raw) → skrip kurasi Python → Assets/Resources → Unity importer otomatis → game.

Supaya rapi, kami menyusun pipeline yang sama untuk semua aset. Pertama, prompt ditulis dan dicatat di log. Kedua, hasil mentah AI disimpan apa adanya di folder ai_raw, sehingga perbandingan sebelum dan sesudah selalu bisa dilihat. Ketiga, skrip Python mengkurasi hasil itu: memotong latar belakang, mengecilkan gambar menjadi pixel art, atau menormalkan volume audio. Keempat, hasilnya masuk ke folder Resources di Unity, dan sebuah skrip editor mengatur setting import secara otomatis. Dengan cara ini, kalau satu aset dibuat ulang, kita cukup menjalankan pipeline lagi tanpa mengatur apa pun secara manual.

## e1_07 — Prinsip prompt
**Visual:** tiga kartu: "Konteks", "Batasan", "Format output".

Ada tiga prinsip prompt yang kami pakai sepanjang proyek. Pertama, konteks: beri tahu AI peran dan dunia game-nya. Kedua, batasan: ukuran, palet warna, panjang kalimat, dan hal yang tidak boleh ada. Ketiga, format output: minta hasil dalam bentuk yang langsung bisa dipakai, misalnya latar belakang magenta untuk gambar, atau JSON untuk dialog. Di episode berikutnya, kalian akan melihat perbedaan besar antara prompt pertama kami yang terlalu singkat dan prompt akhir yang sudah disempurnakan.

## e1_08 — Penutup
**Visual:** cuplikan 5 detik gameplay; teks "Episode 2: Aset Visual & Audio".

Itulah fondasi proyek kami: ide yang dibatasi dengan jelas, dokumen desain sebagai konteks, dan pipeline yang bisa diulang. Di episode berikutnya, kita mulai membuat aset, dari sprite pixel art sampai suara Nenek Wira. Sampai jumpa.
