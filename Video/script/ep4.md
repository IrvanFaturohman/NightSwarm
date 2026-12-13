# Episode 4 — Gameplay Final & Refleksi (target ±5 menit)

## e4_01 — Pembuka
**Visual:** menu → kemah.

Ini episode terakhir. Kita mainkan Night Swarm dari awal sampai akhir, lalu kami bagikan refleksi tentang penggunaan AI dalam proyek ini.

## e4_02 — Gameplay
**Visual:** footage run penuh dipercepat: kemah & dialog (normal), malam awal, level up, gelombang kelelawar menit 1:30, bos 3:00, lompatan bos dihindari, bos kalah, fajar, layar hasil.

Di kemah, Brann berbicara dengan Nenek Wira dan memilih berkah Bara Api, yaitu tambahan lima belas persen damage. Malam dimulai. Senjata menyerang sendiri, dan setiap kristal biru mengisi bar pengalaman. Saat naik level, pemain memilih satu dari tiga kartu: senjata baru seperti panah dan petir, atau peningkatan pasif. Di menit satu setengah, kawanan kelelawar mengepung dari segala arah. Di menit ketiga, Raja Slime muncul. Bos ini melompat, dan lingkaran merah menunjukkan tempat ia akan mendarat. Kalau bos berhasil dikalahkan, fajar datang lebih cepat, dan Nenek Wira menutup cerita dengan epilog sesuai hasil permainan.

## e4_03 — Apa yang berhasil
**Visual:** 4 poin di layar.

Apa yang berhasil? Pertama, template prompt. Dengan pola subjek, gaya, palet, komposisi, larangan, dan latar magenta, kami membuat dua belas aset bergaya konsisten dalam waktu singkat. Kedua, output terstruktur. Dialog dalam format JSON langsung dibaca game, dan satu id menghubungkan teks, logika, dan suara. Ketiga, pengujian otomatis yang menemukan masalah balancing. Keempat, pengecekan AI oleh AI, seperti Speech-to-Text untuk memeriksa hasil suara.

## e4_04 — Keterbatasan
**Visual:** contoh kegagalan berjejer (sheet animasi, jamur bolong, quest 3 kristal).

Kami juga menemukan banyak keterbatasan. Model gambar belum bisa menjaga konsistensi karakter di banyak pose. Gambar bergaya pixel art belum tentu pixel art sungguhan. Musik AI tidak bisa di-loop dengan mulus. Model bahasa cenderung menambah konten jika batasannya tidak ditulis. Di semua kasus itu, solusinya datang dari kami: menulis batasan yang lebih jelas, membuat skrip kurasi, atau mengganti pendekatan, seperti memakai animasi prosedural.

## e4_05 — Etika & hak cipta
**Visual:** poin etika + kredit.

Soal etika, kami tidak menyebut nama game, studio, atau seniman tertentu di prompt mana pun. Dunia dan karakternya orisinal dari GDD kami. Suara tokoh dibuat dengan Voice Design, bukan dengan meniru suara orang sungguhan. Beberapa model, seperti AudioGen, berlisensi non-komersial, sehingga aset ini hanya kami gunakan untuk keperluan akademik. Penggunaan AI kami cantumkan di layar menu game, di README, dan di video ini. Narasi video ini juga dibuat dengan suara AI dari ElevenLabs berdasarkan naskah yang kami tulis.

## e4_06 — Peran manusia
**Visual:** dua kolom "AI" vs "Kami".

Jadi, apa peran kami jika AI bisa membuat hampir semuanya? Ternyata cukup banyak. Kami menentukan konsep dan batasan, memilih hasil terbaik, mengenali ketika hasil AI salah, menguji game, dan memutuskan kapan sesuatu sudah cukup baik. AI mempercepat produksi, tetapi arah dan kualitas tetap ditentukan oleh manusia.

## e4_07 — Penutup
**Visual:** link GitHub, GitHub Pages, itch.io; kartu tim; "Terima kasih".

Seluruh source code, aset mentah dari AI, log prompt, dan build game bisa kalian akses lewat tautan di deskripsi. Game-nya juga bisa langsung dimainkan di browser. Terima kasih sudah menonton seri ini. Selamat mencoba membuat game kalian sendiri bersama AI.
