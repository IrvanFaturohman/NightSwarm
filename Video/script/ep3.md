# Episode 3 — Kode, Shader, Narasi & Integrasi Unity (target ±8 menit)

## e3_01 — Pembuka
**Visual:** struktur folder Assets/Scripts; footage malam.

Aset sudah siap. Sekarang kita menyatukannya menjadi game. Di episode ini kita membahas cara kami memakai Claude Code untuk menulis kode, shader, dan dialog, serta cara menguji game secara otomatis untuk menemukan masalah yang tidak terlihat dari sekadar membaca kode.

## e3_02 — Prompt kode: terlalu luas vs terarah
**Visual:** prompt awal "Buatkan game survivors-like di Unity" vs prompt final (daftar batasan).

Prompt kode pertama kami adalah: buatkan game survivors-like di Unity. Hasilnya terlalu luas. AI mulai merancang toko upgrade, tiga karakter, dan sistem save, padahal semua itu tidak ada di target kami. Prompt finalnya kami tulis sebagai spesifikasi: satu karakter, empat senjata, lima item pasif, tiga musuh, bos di menit ketiga, fajar di menit kelima. Kami juga menambahkan batasan teknis: tanpa physics engine, memakai object pooling, semua angka balancing di satu file, dan satu MonoBehaviour per file supaya aman saat build.

## e3_03 — Arsitektur
**Visual:** diagram GameManager → (Player, EnemyManager, WeaponSystem, LevelSystem, UIManager, AudioManager, WorldBuilder).

Hasilnya adalah arsitektur sederhana. GameManager mengatur alur dari menu ke kemah, malam, lalu layar hasil. EnemyManager mengatur semua musuh secara terpusat. WeaponSystem menembakkan senjata otomatis, LevelSystem mengatur pengalaman dan kartu upgrade, dan UIManager membangun seluruh antarmuka lewat kode. Scene di Unity hanya berisi kamera dan GameManager, dan semua aset dimuat dari folder Resources saat game berjalan.

## e3_04 — Performa: pooling & spatial grid
**Visual:** kode SpatialGrid.Query; footage 170 musuh dengan FPS counter.

Game survivors-like bisa berisi ratusan musuh. Kalau setiap musuh punya collider dan rigidbody, performa cepat turun, apalagi di browser. Karena itu, kami meminta AI memakai dua teknik. Pertama, object pooling: musuh yang mati tidak dihapus, melainkan disimpan untuk dipakai lagi. Kedua, spatial hash grid: dunia dibagi menjadi kotak-kotak berukuran dua unit, sehingga senjata hanya memeriksa musuh di kotak terdekat, tidak semua musuh. Hasilnya, seratus tujuh puluh musuh tetap berjalan sekitar enam puluh frame per detik.

## e3_05 — Shader
**Visual:** kode SpriteFlash.shader (bagian _Flash dan rim); perbandingan musuh tanpa/dengan outline di arena gelap.

Untuk shader, kami meminta AI membuat shader sprite untuk URP 2D dengan dua fitur. Pertama, kilatan putih saat musuh terkena serangan, yang dikendalikan per objek lewat MaterialPropertyBlock supaya tidak perlu membuat material baru. Kedua, outline satu texel yang dihitung dari transparansi piksel tetangga. Outline ini penting karena arena kami gelap: tanpa outline, slime hijau tenggelam di rumput. Musuh diberi outline ungu tua, sedangkan pemain diberi outline krem supaya selalu menonjol.

## e3_06 — Review kode AI
**Visual:** diff GameManager.cs: `GetComponent<CameraFollow>() ?? AddComponent` → cek `== null`.

Kode dari AI tetap harus direview. Contohnya, AI sempat memakai operator null coalescing, yaitu tanda tanya ganda, untuk mengambil komponen kamera. Di Unity, referensi komponen yang kosong atau sudah dihancurkan bisa berupa objek palsu yang tidak benar-benar null, sehingga operator itu bisa menghasilkan bug yang sulit dilacak. Kami menggantinya dengan pemeriksaan null eksplisit.

## e3_07 — Narasi: prompt awal vs final
**Visual:** output v1 (paragraf panjang, quest 3 kristal) vs JSON final.

Untuk narasi, prompt pertama kami hanya: buatkan dialog NPC nenek penyihir untuk game survival malam hari. Hasilnya satu paragraf panjang tanpa pilihan, dan AI menambahkan quest mengumpulkan tiga kristal suci lalu membawanya ke altar di gunung. Quest itu tidak ada di game kami. Prompt final memberi batasan yang jelas: maksimal seratus empat puluh karakter per baris, tiga pilihan di awal yang bertemu lagi, tutorial yang terselip secara natural, satu node berkah yang mengubah statistik, dan larangan menambah quest baru. Outputnya harus JSON dengan skema tertentu.

## e3_08 — Dialog bercabang di game
**Visual:** footage kemah: dialog muncul, pilihan dipilih, berkah dipilih, suara diputar.

Karena outputnya JSON, Unity bisa langsung membacanya tanpa diketik ulang. Setiap node punya id, dan id yang sama dipakai sebagai nama file suara dari ElevenLabs. Jadi saat node "greet" tampil, game otomatis memutar suara greet. Pilihan berkah memberi efek nyata pada gameplay: tambahan nyawa, tambahan damage, atau radius pengambilan kristal yang lebih besar. Ada juga bark pendek saat bos muncul, dan epilog yang berbeda sesuai cara pemain menang atau kalah.

## e3_09 — Integrasi: importer otomatis
**Visual:** kode NightSwarmImporter (sprite: Point, PPU 32; audio: DecompressOnLoad untuk SFX).

Supaya aset AI langsung siap pakai, kami menulis importer otomatis di Unity. Setiap gambar di folder Art otomatis menjadi sprite dengan filter point dan tiga puluh dua piksel per unit. Efek suara dibuat mono dan didekompresi saat dimuat supaya bisa diputar tanpa jeda, sedangkan musik tetap terkompresi supaya hemat memori.

## e3_10 — Uji otomatis dengan autopilot
**Visual:** footage autopilot; grafik hasil 4 smoke test (14 kill → mati 0:40 → mati di bos 4:06 → menang 4:19).

Bagian yang paling banyak mengajari kami adalah pengujian. Kami membuat autopilot, yaitu bot sederhana yang memainkan game: menghindari musuh, mengambil kristal, dan memilih upgrade. Tes pertama hanya menghasilkan empat belas kill dalam lima menit. Ternyata pedang menebas ke arah gerak pemain, sehingga saat mundur, tebasannya mengenai udara. Setelah pedang diarahkan ke musuh terdekat, game justru menjadi terlalu sulit dan pemain mati di detik keempat puluh. Laju kemunculan musuh ternyata tiga kali lipat dari angka di GDD. Setelah disesuaikan, pemain kalah melawan bos di menit keempat. Kami menurunkan darah dan damage bos, dan di tes keempat pemain menang di menit empat lebih sembilan belas detik. Pelajarannya, balancing tidak bisa ditebak dari kode. Harus diuji, dan AI membantu kita mengujinya lebih cepat.

## e3_11 — Penutup
**Visual:** build WebGL berjalan di browser.

Terakhir, game di-build ke WebGL dan dipublikasikan di GitHub Pages, sehingga bisa dimainkan langsung di browser. Di episode terakhir, kita memainkan game ini dari awal sampai akhir, lalu merefleksikan apa yang kami pelajari tentang bekerja bersama AI.
