# Progress ARCons – 19 Desember 2026 (v2)

Aplikasi AR presisi untuk stakeout dan verifikasi as-built konstruksi sipil. Skema lomba: **PKM-KC 2027** (karya prototipe). Batas pengumpulan di fakultas: **8 Januari 2027**.

## Ringkasan

Prototipe tampilan dan hitungan aplikasi sudah berjalan di laptop (Unity Editor) dengan tampilan baru bergaya **Dark Navy Glass** yang responsif untuk **Portrait maupun Landscape**. Perbaikan kesiapan build Android (Min SDK API 24, material shader URP Unlit, pembersihan komponen template) sudah diterapkan. Kamera AR di HP **belum pernah diuji**, dan **belum ada hasil pengujian akurasi**. Semua angka yang muncul di aplikasi saat ini adalah **data contoh** untuk menguji alur, bukan hasil uji.

## Yang sudah selesai

| Bagian | Status |
|---|---|
| Pilihan skema PKM-KC dan rencana menuju 8 Jan 2027 | Selesai |
| Draf proposal: 2 opsi judul, Innovation Canvas, draf Bab 1, checklist | Ada di Claude Doc (masih ada placeholder `[ ... ]` dan `[SITASI]`) |
| Project Unity 6000.6.7f1 (template AR Mobile, Android terpasang) | Selesai |
| Kode aplikasi: `AppUI.cs`, `ArConsData.cs`, `SiteLocalizer.cs`, `ARConsSetup.cs` | Terpasang dan diperbarui di Unity |
| 6 layar asli: Beranda, Input desain, Rencana titik, Kalibrasi, Viewer AR, Verifikasi | Tampilan dirombak ke **Dark Navy Glass** (kotak membulat rapi), responsif **Portrait & Landscape**, flow tetap sama |
| Kesiapan build Android & kebersihan scene | `AndroidMinSdkVersion` diturunkan 34 → **24 (Android 7.0)**, package ID `id.ac.undip.arcons`, material `ARConsDesignMat.mat` (URP Unlit), `ARSession` hemat baterai, serta otomatisasi nonaktifkan `EventSystem`, `ARPlaneManager`, dan `Object Spawner` di `ARConsSetup.cs` |
| Marker M01–M04 (180 mm) siap cetak, PDF A4 | Dibuat, **belum dicetak dan diukur** |
| Ekspor CSV ke `04_Pengujian` + **Salin CSV** (clipboard untuk HP) | Kode selesai, **belum dicoba ulang untuk memastikan folder `04_Pengujian` terbentuk** |
| Dukungan offset skala kecil (uji meja 1:20) | Batas bawah input offset dilonggarkan ke `0,03 m` (3 cm) |

## Yang sudah dicoba (dengan data contoh)

- Kalibrasi: 6 pasangan jarak antar-marker. Status OK dan lewat Ta tampil dengan benar.
- Verifikasi: 4 titik (A–D), n = 4. Statistik galat (rata-rata, SD, maks, RMSE) dan status PASS/FAIL tampil.
- Contoh keluaran (**angka contoh, bukan hasil uji**): rata-rata 7,3 mm, SD 2,0 mm, maks 9,4 mm, RMSE 7,4 mm, Ta 10 mm, status PASS.
- Ekspor CSV versi awal berhasil dibuka di Excel.

## Yang belum

- Jalankan ulang **ARCons > 1. Setup Scene** setelah pembaruan skrip, lalu uji ekspor CSV ke `04_Pengujian`.
- Backup project Unity (`Assets`, `ProjectSettings`, `Packages`, `06_Laporan`) ke GitHub / Google Drive.
- Uji kamera AR di HP Android (pinjam HP support ARCore untuk build APK & tes deteksi marker).
- Cetak marker M01–M04 skala 100%, cek ukuran 180 mm (atau versi lebih kecil bila uji meja di kertas A3).
- **Nilai Ta dan dasar standarnya**. Angka 10 mm sekarang masih placeholder.
- Uji meja (skala 1:20) dan uji lapangan (5 × 10 m, 4 marker offset).
- Fitur tahap lanjut (masuk rencana Bab 3 proposal, belum dikerjakan sebelum 8 Jan): sinkronisasi server (Firebase/Supabase), impor model asli (IFC/glTF), upgrade ke AprilTag/ArUco, heatmap akurasi, laporan as-built PDF.
- **Proposal PKM-KC**: kunci anggota tim, prodi, dan dosen pembimbing; lengkapi sitasi Bab 1; susun Bab 2–4 & lampiran sebelum **8 Januari 2027**.

## Batasan yang perlu dijaga

- Akurasi AR di HP belum terbukti. Jangan mengklaim angka akurasi sebelum ada data uji.
- Akurasi 0 cm tidak mungkin. Selalu bicara dalam toleransi Ta (mm) yang punya dasar standar.
- Pembanding hasil ukur harus alat ukur fisik yang lebih teliti dari target Ta (meteran baja, laser distance meter, atau total station).
- Tidak perlu training AI untuk akurasi. Akurasi datang dari geometri (multi-marker, *2D rigid least squares*), kalibrasi, dan verifikasi.

## Langkah berikutnya (urut prioritas menuju 8 Januari 2027)

1. Kunci **anggota tim & dosen pembimbing** secepatnya (antisipasi libur akhir Desember).
2. Cari **standar toleransi konstruksi** (mis. SNI / ACI 117 / ISO 4463) untuk menentukan Ta yang berdasar. Simpan di `05_Referensi`.
3. Backup folder proyek Unity, jalankan **ARCons > 1. Setup Scene**, dan tes ekspor CSV ke `04_Pengujian`.
4. Pinjam HP Android (ARCore), build APK, cetak marker 100%, dan lakukan **uji meja skala 1:20** (bila sempat sebelum deadline).
5. Fokus selesaikan **Bab 1–4 proposal PKM-KC + lampiran** target **5–6 Januari 2027** (buffer 2 hari untuk review dosen pembimbing sebelum **8 Januari 2027**).

## Catatan teknis (diperbarui)

- Konflik `EventSystem` dengan UI Toolkit sudah ditangani otomatis di **ARCons > 1. Setup Scene** (juga mematikan `ARPlaneManager` & `Object Spawner` bawaan template).
- `ARSession` otomatis dijeda pada layar non-Viewer agar HP tidak boros baterai/panas.
- Warna garis outline pada `SiteLocalizer` sudah diperbaiki agar memakai `outlineColor` pada shader URP Unlit (dan shader dijamin ikut terbawa saat build melalui aset `ARConsDesignMat.mat`).
- Di HP Android, selain menyimpan ke `Application.persistentDataPath/exports`, hasil verifikasi kini bisa langsung disalin lewat tombol **Salin CSV** (clipboard).
