# Matriks uji Windows • 17 Desember 2026

SDK .NET 11.0.101, net10.0-windows, win-x64, framework-dependent. Jumlah PASS mencakup asersi dan render, bukan jumlah permainan. Pengulangan tidak ditambahkan.

| Langkah | Hasil | Bukti |
|---|---|---|
| ZIP 0.9.4 baru diekstrak | 95 hash cocok, Verify.ps1 keluar 0 | [143 aplikasi](Results/baseline-tests.txt), [58 gambar](Results/baseline-frames.txt) |
| Probe QA-094 pada 0.9.4 | Keluar 0 meski dua nilai salah | [Log](Results/original-probe.txt) |
| Tambah asersi tanpa perbaikan | Keluar 1 sesuai harapan, 4 gagal | [Merah](Results/red.txt) |
| Perbaikan awal | Dua pemeriksaan nilai jual lebar gagal. Padding kiri ditangani mulai tanda mata uang. Asersi dipertahankan. | [Setelah koreksi](Results/fixed.txt) |
| Integrasi | Perbaikan deklarasi inisialisasi, akses helper pengujian dan pemanggilan ganda ContentRendered saat pergantian halaman | Uji ulang simpan, tautan toko dan migrasi |
| Source/test.ps1 | Keluar 0, 143 + 111 | Pengujian logika dan frame wajib |
| Source/publish.ps1 | Keluar 0, 143 + 111 | [Aplikasi](Results/tests.txt), [gambar](Results/frames.txt), [diagnostik](Results/probe.txt) |

143 mencakup 22 render dan 111 mencakup 9 render. Perubahan jumlah berasal dari regresi baru. Kemunculan kata Failed dalam nama uji pemulihan yang berawalan PASS menandakan kegagalan yang memang disimulasikan.

## Mengulang

Dari direktori hasil ekstraksi di Windows, jalankan setiap baris PowerShell dari akar paket. Verify memakai runtime dan menyalin PNG ke lokasi pengujian baru. Dua skrip terakhir membutuhkan SDK desktop dan direktori Tests di samping Source.

```powershell
.\Tests\Verify.ps1
Push-Location
try { .\Source\test.ps1 } finally { Pop-Location }
Push-Location
try { .\Source\publish.ps1 } finally { Pop-Location }
```

## Batas pengujian

- WPF tersembunyi, tema Graphite/Light/System, dua overlay, ukuran kecil, wizard dan persistensi terisolasi. Modal file asli, navigasi keyboard menyeluruh, pembaca layar, konfirmasi reset interaktif dan restart desktop penuh belum diuji.
- Player, tujuh jenis aksi, interupsi mouse, kehilangan fokus, antrean, Assist, Recorder, F8 dan perebutan sesi diperiksa dengan data simulasi/perangkat tiruan. Tidak ada penilaian efektivitasnya di game langsung.
- Pengujian langsung 0.9.4 tidak dihitung untuk 0.9.5. Pengujian baru memerlukan game berjalan dan izin eksplisit untuk input. DPI 125/150%, fullscreen, banyak monitor, saldo serta ronde permainan normal, harga tidak terjangkau dan kemenangan/kekalahan asli masih memerlukan sesi tambahan.
- Pengukuran terpisah di [PERFORMANCE_REPORT.md](PERFORMANCE_REPORT.md).
