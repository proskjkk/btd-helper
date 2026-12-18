# Pengukuran lokal

Windows x64, 16 prosesor logis terdeteksi. Satu proses per versi, Release, harness yang sama. Input 1680 × 1050 dari PNG 1, padding sintetis. Log [0.9.4](Results/Before.csv) dan [0.9.5](Results/After.csv). Persentase CPU dihitung terhadap kapasitas seluruh prosesor. RAM adalah working set akhir fase dalam MiB. Alokasi adalah laju byte terkelola yang dialokasikan, termasuk objek yang kemudian dibersihkan.

| Beban | CPU % 094 → 095 | RAM MiB 094 → 095 | Alokasi MiB/s 094 → 095 | Median ms 094 → 095 | p95 ms 094 → 095 |
|---|---:|---:|---:|---:|---:|
| Diam | 0,273 → 0,351 | 135,25 → 161,60 | 0,01 → 0,02 | — | — |
| Baca gambar | 0,663 → 0,741 | 143,31 → 143,98 | 1,01 → 1,00 | 8,28 → 8,96 | 25,73 → 30,64 |
| Baca + Assist simulasi | 0,429 → 0,377 | 147,60 → 148,80 | 1,01 → 1,00 | 8,19 → 8,27 | 10,73 → 14,00 |
| Baca berulang | 0,449 → 0,573 | 143,20 → 149,44 | 2,52 → 2,50 | 8,21 → 7,71 | 9,65 → 9,10 |

Tiga fase awal masing-masing 30 siklus berinterval 250 ms. Fase terakhir 300 siklus berinterval 100 ms selama 30 detik. Latensi hanya untuk Board.Find dan Inspect. CPU dan alokasi juga mencakup loop dispatcher dan satu siklus simulasi per pembacaan. Assist menjalankan simulasi pisang dan kemampuan tanpa power. Proses sudah memuat tes gambar WPF sebelum fase diam. Hasil tidak mewakili start dingin atau kondisi diam instalasi pengguna.

Satu pengulangan tiap versi dengan urutan tetap tidak cukup untuk mengisolasi pengaruh cache, pengumpulan sampah atau beban latar. Tidak ada kesimpulan peningkatan kinerja keseluruhan. Latensi penangkapan layar Windows, sesi berjam-jam, penggunaan Assist nyata dan FPS belum diukur. BTD6 tidak aktif. Harness di Tests/Performance menggunakan salinan source sementara dan menambahkan pengukuran sebelum pemeriksaan wizard disimpan.
