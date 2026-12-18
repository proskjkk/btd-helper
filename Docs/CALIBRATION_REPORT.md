# Laporan kalibrasi otomatis

## Lingkungan dan sumber

Empat gambar desktop 1917 × 1078 dari pengguna, dengan area game selebar 1680. PNG 1 dan 4 dipakai untuk contoh digit. PNG 2 dan 3 pernah diuji sebelumnya. Keduanya adalah validasi regresi dan tidak independen untuk pengukuran akurasi baru. Tidak ada sesi tangkapan baru. Window list tidak menunjukkan BloonsTD6. Gambar pengembangan, validasi serta kasus buatan tercatat di Tests/DATASET.md.

## Hasil numerik

| Kelompok | Nilai cocok | Diterima salah | Ditolak | Cakupan |
|---|---:|---:|---:|---:|
| 4 PNG asli, 58 bidang numerik | 58/58 | 0/58 | 0/58 | 100% |
| 5 bidang tertutup pada dua tangkapan sintetis masing-masing | 0 diharapkan terbaca | 0/5 | 5/5 | 0% sesuai harapan |
| 4 skala sintetis yang tata letaknya terbaca, 3 angka per skala | 10/12 | 0/12 | 2/12 | 83,3% |

Angka asli terdiri dari 4 saldo, 4 ronde, 42 harga toko, 6 upgrade, 2 nilai jual. Metrik ini menghitung angka dibandingkan label, termasuk contoh pembelajaran, bukan 58 sesi independen. Cakupan berarti angka tersedia untuk dibaca, belum membuktikan identitas item atau izin transaksi. Akurasi eksak dibagi seluruh target bersih. Rasio salah-terima nol pada kelompok kecil ini tidak menentukan laju kesalahan populasi.

| Lebar sintetis | Uang, ronde | Harga pertama |
|---:|---|---|
| 840 | Tata letak ditolak | Tidak tersedia |
| 1260, 1344 | 9.999.999 dan 1 | Tidak tersedia |
| 1680, 2016 | 9.999.999 dan 1 | 920 |

Metode nearest-neighbor ini tidak menguji resolusi atau DPI Windows nyata. Semua PNG asli menampilkan ronde 1. Kasus 11, 111, saldo 9/99/999 serta harga 92 dibuat dengan menyusun ulang karakter dalam memori. Belum ada saldo pendek asli yang dapat diukur. Harga rendah asli 75/85 berasal dari upgrade. Deteksi panel kiri, kanan dan tertutup diuji. Untuk menyimpan profil otomatis tutup panel terlebih dahulu.

## Alur wizard WPF

Satu dari satu skenario simpan sintetis yang dijadwalkan selesai. Uji batal terpisah menjaga profil sebelumnya. Nol koreksi persegi panjang pada skenario bersih. Satu konfirmasi angka dan satu pemetaan manual Dart ke 1R melalui kontrol WPF. Waktu [317,30 ms](Results/setup-ms.txt) dari pemeriksaan frame yang sudah ada di memori hingga dialog simpan selesai pada build terbit, termasuk render tes. Pemilihan file, waktu manusia, koneksi dan penangkapan jendela tidak termasuk. Waktu pengguna sebenarnya dan target 30 detik belum diverifikasi.

Pemeriksaan dilakukan melalui jendela WPF tersembunyi dan event kontrol. Pembacaan ulang melalui instance Shell baru dalam proses yang sama. Reset berkas diuji melalui fungsi produksi, tanpa mengklik konfirmasi reset di profil pengguna. Tidak ada konfirmasi pengguna atau penyimpanan profil game nyata yang dilakukan selama uji ini.

[Pengaturan](Preview/SavedSettings.png) · [Konfirmasi](Preview/Setup2.png) · [Kaitan toko](Preview/ShopLinks.png) · [Simpan](Preview/Setup4.png)
