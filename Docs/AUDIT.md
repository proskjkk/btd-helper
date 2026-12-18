# Audit perubahan 0.9.4 → 0.9.5

## Temuan prioritas tinggi

| Temuan terkonfirmasi | Akar masalah dan tindakan | Bukti |
|---|---|---|
| 9.999.999 terbaca 999.999 | GlyphReader.Components hanya menghasilkan karakter terlihat. Board.Money kini memeriksa blok gelap penutup dan jarak antarkelompok pada tata letak yang didukung. | cash-last, cash-first, cash-hidden dan penghapusan akhiran dengan latar berwarna |
| Harga 920 terbaca 92 | Shop sebelumnya menerima sisa digit tanpa memeriksa posisi keseluruhan. Pusat teks kini harus cocok dengan kolom. Permukaan dan harga positif juga diperiksa. PriceAt menolak sel kosong. | shop-digit, Missing price, kontrol sintetis 92, harga upgrade asli 75 dan 85 |
| Dua pembacaan salah konsisten lolos | Evidence.Observe menerima angka yang telah kehilangan konteks gambar. Validasi kelengkapan dilakukan sebelum Frame.Read mengembalikan angka. Ketidakpastian menghasilkan nilai kosong, dan Require menolak. | [Probe lama](Results/original-probe.txt), [regresi merah](Results/red.txt), [probe final](Results/probe.txt) |
| Laporan sukses saat probe gagal | Probe hanya menulis log. FrameChecks.Check menambah penghitung kegagalan dan mengembalikan kode bukan nol. RecognitionGate.ps1 dan Tests/Verify.ps1 memeriksa keberadaan kedua kasus. | Versi lama dengan asersi baru keluar 1, empat kegagalan. Versi baru keluar 0. |

Reproduksi menggunakan klien sintetis 1680 × 1050. Kosongkan bagian x=490 y=59 ukuran 28 × 42 untuk uang, atau x=1518 y=286 ukuran 20 × 31 untuk harga. Buat dua Frame berbeda dari piksel identik. Periksa status, ketiadaan angka dan penolakan Require. Tidak ada transaksi yang dijalankan. Hasil ini tidak membuktikan terjadinya pembelian salah pada versi sebelumnya.

## Kalibrasi dan batas bukti

- Automatic.cs memisahkan deteksi area, hasil angka, identitas tampilan dan referensi toko. Profiles.Validated memeriksa geometri inti dan nilai dasar laporan. Harga tetap diuji tersendiri. Setup.cs menampilkan kondisi per bagian. Memilih jendela tidak mengaktifkan input.
- Slot toko memerlukan konfirmasi manusia. Referensi dibagi berdasarkan jenis aksi dan item yang sama. AutoProfile.Resolve membuat salinan per sesi. Posisi dan target tidak dibagikan. Perubahan peta tetap membatalkan tanda tangan aksi. Upgrade dan hasil visual masih spesifik aksi.
- Klik game memerlukan pemeriksaan jendela, harga relevan, kecocokan visual dan persyaratan lama. Keadaan aktual masih dapat berubah di antara pemeriksaan. Beberapa item yang tidak sekaligus terlihat dapat menghalangi strategi. Tidak ada pengguliran toko otomatis.
- Profil otomatis memuat dimensi, skala jika diketahui, jenis tata letak, versi pustaka digit, sumber, waktu, area dan kaitan item. Asal PNG dan jendela dibedakan. Profil menyatakan verifikasi aksi belum ada. Simulasi tidak menaikkannya. Identifikasi bahasa dan versi game otomatis belum tersedia. Penggantian versi game dengan geometri serupa perlu pemeriksaan manual.
- Saat startup aplikasi membaca profil dan memilih jendela tunggal. Pengujian visual memerlukan jendela game di depan dan perintah pengguna. Tidak ada penangkapan diam-diam saat startup. Perubahan ukuran, DPI jendela yang diketahui atau pustaka mengharuskan pemeriksaan ulang. Profil PNG tidak memiliki bukti DPI langsung.
- Batas teknis mencakup gambar benar-benar hilang, latar yang menyerupai teks, angka berwarna, nilai bergerak, panel bergeser dan pustaka yang sempit. Koreksi digit manual tetap menggunakan jalur pembacaan lama. Jaminan uji penutupan berlaku pada jalur otomatis dan sampel yang diuji. Identitas tidak dapat dipastikan dari jumlah harga yang terbaca.

Cadangan distribusi 0.9.4 tetap terpisah. Lihat README untuk pemulihan. Tidak ada input game, instalasi dependensi, penggantian data pengguna atau perubahan desain besar dalam fase ini.
