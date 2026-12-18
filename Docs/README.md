# BTD6 Helper 0.9.5 • Windows x64

Versi uji lokal C# dan WPF. Mulai dengan **Simulation**. Otomatisasi game eksternal dapat melanggar aturan Ninja Kiwi. Paket ini belum divalidasi untuk transaksi langsung. Jangan gunakan tanpa pengawasan.

## Mulai

1. Tutup aplikasi lama. Cadangkan seluruh folder `%LOCALAPPDATA%\BTD6 Helper` sebelum membuka versi ini. Kedua versi menggunakan lokasi data yang sama.
2. Ekstrak seluruh ZIP. Jalankan **App/BTD6 Helper.exe** bersama DLL dan kedua JSON di folder yang sama. Diperlukan Microsoft .NET 10 Desktop Runtime x64. Program tidak ditandatangani. SHA256SUMS.txt memeriksa integritas berkas.
3. Untuk mencoba tanpa game, buka Settings → Game & Controls → Set up automatically → Load offline screenshot. Pilih **Tests/Synthetic-client.png**. Ini contoh uji yang dibuat dari gambar pengguna dengan tambahan 10 baris di bawah. Empat gambar desktop asli di Tests/Frames hanya dapat dipratinjau. Jangan gunakan profil contoh untuk aksi nyata.
4. Untuk pengaturan jendela, buka permainan baru sendiri. Tampilkan toko sisi kanan, tutup panel upgrade dan pindahkan overlay keluar dari game. Jika hanya ada satu jendela, aplikasi memilihnya. Jika lebih dari satu, pilih jendela yang benar. Tekan Check screen lalu fokuskan game dalam tiga detik. Aplikasi mengambil dua gambar tanpa klik.
5. Cocokkan uang, ronde dan area bermain. Pilih Capture again jika terganggu. Untuk koreksi, pilih Money, Round atau Play area lalu Correct field. Koreksi angka manual memerlukan contoh angka yang cukup. Konfirmasikan hanya jika hasil cocok.
6. Di Review readiness, perluas **Link visible shop items** jika ingin menggunakan kembali satu kontrol untuk beberapa penempatan. Periksa nama dan gambar. Misalnya pada gambar contoh, pilih 1R untuk Dart di baris pertama sebelah kanan. Biarkan item yang tidak terlihat pada Unlinked. Jangan memilih berdasarkan harga saja. Satu pilihan disimpan untuk jenis aksi dan nama item yang sama. Referensi manual khusus aksi mendapat prioritas.
7. Simpan profil. Angka harga dibaca ulang ketika diperlukan. Status referensi strategi ditampilkan terpisah. Untuk bagian yang belum lengkap, buka kembali Set up automatically dan pilih Locate on another screenshot. Tanda keadaan bermain, target terpilih, hasil aksi, upgrade, kemampuan, barang jatuh dan stok power masih membutuhkan bukti tersendiri.
8. Setelah membuka ulang, mengganti jendela atau mengubah profil, jalankan Test screen reading sebelum menggunakan kontrol game. Perubahan ukuran atau skala yang terdeteksi meminta pemeriksaan ulang. Peta tetap dipilih manual. F8 menghentikan semua fitur secara default.

Advanced diagnostics menyediakan pembacaan gambar, editor manual, ekspor profil dan reset. Profil berisi potongan visual dan pintasan lokal. Jangan membagikannya sembarangan. Paket lengkap juga memuat screenshot pengguna dengan ikon desktop. Untuk membagikan program saja gunakan ZIP App.

## Pemulihan

Tutup program. Simpan salinan data terbaru, pulihkan cadangan seluruh folder data sebelum peningkatan lalu gunakan paket 0.9.4. Untuk memulihkan satu profil, salin cadangan calibration.json.*.bak yang sesuai sebagai calibration.json. Pembaca lama dapat menolak properti baru meskipun profil manual tetap memakai nomor 2. Jangan membuka dua versi bersamaan.

[Manual lengkap](../Source/README.md) · [Audit](AUDIT.md) · [Pengujian](TEST_MATRIX.md) · [Kalibrasi](CALIBRATION_REPORT.md) · [Kinerja](PERFORMANCE_REPORT.md) · [Catatan perubahan](CHANGELOG.md)
