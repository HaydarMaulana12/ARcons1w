# Log Kerja ARCons – 19 Desember 2026 (v2)

Catatan lengkap: apa yang sudah dikerjakan, perubahannya, cara menjalankan, dan lokasi seluruh file proyek. Untuk ringkasan status singkat, lihat `06_ProgressARCons_v2_20261219.md`.

> Semua angka hasil uji di aplikasi saat ini adalah **data contoh**, bukan hasil pengujian. Akurasi AR di HP belum terbukti.

## 1. Yang sudah dikerjakan (urut waktu)

1. **Memilih skema lomba.** Dari 3 PDF sosialisasi PKM 2027 (Fakultas Teknik UNDIP) dipilih **PKM-KC** (karya prototipe, tanpa mitra). Batas pengumpulan di fakultas: **8 Januari 2027**.
2. **Menyusun draf proposal** di Claude Doc: 2 opsi judul, Innovation Canvas, draf Bab 1, dan checklist. Masih ada placeholder `[ ... ]` dan `[SITASI]`.
3. **Menulis kode aplikasi (frontend & lokalisasi)** dalam C#: 6 layar (Beranda, Input desain, Rencana titik, Kalibrasi, Viewer AR, Verifikasi), model data, penyimpanan lokal, rumus statistik, solver *2D rigid least squares*, dan ekspor CSV.
4. **Memasang Unity** (6000.6.7f1) dan membuat project **ARCons** dengan template **AR Mobile**. Modul Android (SDK, NDK, OpenJDK) sudah terpasang.
5. **Memasang kode ke project** dan menjalankan menu **ARCons > 1. Setup Scene** (mengatur marker, Panel Settings, dan objek AR di scene).
6. **Membuat marker M01–M04** siap cetak (PNG dan PDF A4, ukuran 180 mm) dengan pola asimetris kontras tinggi dan crosshair di titik pusat.
7. **Menguji alur di laptop** (Play mode) dengan data contoh: input desain, hitung posisi marker, kalibrasi 6 pasangan, verifikasi 4 titik, ekspor CSV.
8. **Mengubah folder ekspor CSV** ke `04_Pengujian` di dalam folder project.
9. **Audit teknis & perbaikan kesiapan build Android (v2):**
   - Menurunkan `AndroidMinSdkVersion` di `ProjectSettings.asset` dari **API 34 (Android 14)** menjadi **API 24 (Android 7.0)** agar APK bisa dipasang di mayoritas HP Android pinjaman.
   - Mengubah `applicationIdentifier` Android & iOS dari `com.unity.template.ar_mobile` menjadi `id.ac.undip.arcons` (membiarkan `companyName` tetap `DefaultCompany` agar path JSON lokal lama tidak berpindah).
   - Menambahkan `designMaterialTemplate` (`Assets/ARCons/ARConsDesignMat.mat`) di `SiteLocalizer.cs` & `ARConsSetup.cs` agar shader `Universal Render Pipeline/Unlit` tidak terbuang (*stripped*) saat build HP, sekaligus memperbaiki warna garis outline agar benar-benar tampil sesuai `outlineColor`.
   - Menambahkan kontrol `ARSession` otomatis di `AppUI.cs` (AR hanya aktif pada layar Viewer AR).
   - Melonggarkan batas bawah input offset dari `0,20 m` menjadi `0,03 m` (3 cm) untuk mendukung **uji meja skala 1:20**.
   - Menambahkan helper `CsvExport.BuildVerificationCsv()` di `ArConsData.cs` dan tombol **Salin CSV** (clipboard) di layar Verifikasi agar data dari HP mudah dipindahkan ke WhatsApp/Excel.
   - Memperbarui `ARConsSetup.cs` agar otomatis menonaktifkan `EventSystem`, `ARPlaneManager`, dan `Object Spawner` bawaan template.
10. **Perombakan estetika UI & dukungan Portrait + Landscape (v2):**
    - Mengubah gaya tampilan `AppUI.cs` ke tema **Dark Navy Glass** (mengikuti referensi desain `AR_Sipil_UI_Landscape.zip`) dengan latar *midnight navy* + *ambient blue glow* prosedural, kartu gelap transparan ber-border halus, ikon vektor tajam via `Painter2D`, dan denah 2D gaya blueprint gelap.
    - Menjaga **flow 6 layar 100% sama** seperti versi awal tanpa mengubah logika program.
    - Mengganti seluruh sudut `borderRadius = 999` (yang membentuk oval di UI Toolkit) menjadi **kotak membulat rapi** (`radius 6–14 px`).
    - Membuat tampilan responsif otomatis untuk **Portrait (`400 × 800`)** maupun **Landscape (`852 × 393`)** serta mengaktifkan rotasi otomatis Portrait + Landscape di `ProjectSettings.asset` dan `ARConsSetup.cs`.

## 2. Cara mengulang alur di laptop

1. Buka Unity Hub, lalu buka project **ARCons**.
2. Kalau menu **ARCons** belum muncul, jalankan **Assets > Refresh**.
3. Jalankan **ARCons > 1. Setup Scene** sekali saja setelah perubahan skrip/marker (sekarang otomatis mematikan `EventSystem`, `ARPlaneManager`, dan `Object Spawner`, serta membuat `ARConsDesignMat.mat`).
4. Tekan **Play**. Di Game view bebas pilih **Portrait** (mis. `18:9 Portrait`) atau **Landscape** (mis. `18:9 Landscape` / `16:9`) — UI otomatis menyesuaikan.
5. Klik **+ Project baru**, lalu ikuti 6 layar:
   - **1 · Input desain:** isi nama, Ta, **dasar standar Ta** (wajib sebelum publish), dan titik desain (atau tombol *Isi CONTOH 10 x 5 m*).
   - **2 · Rencana titik:** atur offset (1–2 m lapangan, atau mulai 0,03 m untuk uji meja), lalu tekan **Hitung posisi marker**.
   - **3–4 · Kalibrasi:** isi kolom Ukur (jarak antar-pusat marker, meter). **Kunci & publish** aktif bila semua pasangan lolos Ta dan dasar standar Ta sudah terisi.
   - **6 · Viewer AR:** lihat kartu akurasi, mode tampilan (*Struktur / Kelistrikan / Bangunan jadi*), slider Progres, dan detail marker.
   - **7 · Verifikasi:** isi X ukur & Y ukur, lihat statistik galat & status PASS/FAIL, lalu **Ekspor CSV** atau **Salin CSV**.

Catatan: layar Viewer AR tidak menampilkan kamera di laptop. Itu normal, karena kamera AR hanya jalan di HP.

## 3. Rumus yang dipakai

- ΔX = X ukur − X rencana, ΔY = Y ukur − Y rencana
- Galat D = √(ΔX² + ΔY²)
- Dilaporkan: n, rata-rata, SD sampel (n − 1), maks, RMSE
- Status **PASS** bila galat maksimum ≤ Ta
- Lokalisasi AR (`SiteLocalizer.cs`): *robust averaging* per marker (Median + MAD, `outlierK = 2,5`, jarak maks 3 m, sudut maks 55°, sebaran SD ≤ 4 mm) → *2D rigid least squares* (rotasi yaw + translasi 3D, tanpa skala) → dipasang ke `ARAnchor` + pemantauan *live drift*.

## 4. Penyimpanan file

### Di laptop

| Isi | Lokasi |
|---|---|
| Folder project Unity | `C:\Users\62852\Documents\Universitas Diponegoro\ARCons` |
| Dokumentasi utama | `...\ARCons\README.md` |
| Laporan & log kerja (v2) | `...\ARCons\06_Laporan\06_ProgressARCons_v2_20261219.md`, `06_LogKerjaARCons_v2_20261219.md` |
| Kode aplikasi | `...\ARCons\Assets\ARCons\Scripts\` (`AppUI.cs`, `ArConsData.cs`, `SiteLocalizer.cs`) |
| Skrip setup editor | `...\ARCons\Assets\ARCons\Editor\ARConsSetup.cs` |
| Gambar marker | `...\ARCons\Assets\ARCons\Markers\` (`M01–M04.png`) |
| Library marker & material | `...\Assets\ARCons\ARConsMarkers.asset`, `...\Assets\ARCons\ARConsDesignMat.mat` (dibuat saat Setup Scene) |
| Pengaturan UI | `...\Assets\ARCons\UI\ARConsPanelSettings.asset` |
| Scene | `...\Assets\Scenes\SampleScene.unity` |
| CSV hasil ekspor (Editor) | `...\ARCons\04_Pengujian\` (dibuat otomatis saat ekspor pertama) |
| CSV lama (data contoh) | `C:\Users\62852\AppData\LocalLow\DefaultCompany\ARCons\exports\` |
| Data project (JSON) | `C:\Users\62852\AppData\LocalLow\DefaultCompany\ARCons\projects\` |

Menu pintas di Unity: **ARCons > 2. Buka folder data (JSON & CSV)** dan **ARCons > 3. Buka folder JSON project (internal)**.

### Di cloud / Claude

| Isi | Lokasi |
|---|---|
| Draf proposal | Claude Doc "ARCons – Innovation Canvas & Draf Bab 1 PKM-KC 2027" |
| Salinan kode lama | Project "AR Pimnas" (`03_Unity/...`) — **belum memuat pembaruan v2; versi terbaru ada di laptop** |
| PDF marker | `ARCons_Marker_M01-M04_180mm.pdf` (simpan ke `04_Pengujian` atau `06_Laporan`) |

### Struktur folder yang disarankan

```
01_Proposal      proposal, latar belakang
02_Desain_UI     desain layar (PNG / Figma export)
03_Unity         salinan kode / referensi build
04_Pengujian     workbook, CSV mentah, foto dan video uji
05_Referensi     materi dosen, jurnal, standar toleransi
06_Laporan       laporan, progres, log kerja, poster, slide
```

Format nama file: `[Tahap]_[Isi]_v[nomor]_[YYYYMMDD]`, contoh `04_UjiLapangan_v2_20261224.xlsx`.

## 5. Checklist Build APK Android (saat sudah pinjam HP ARCore)

1. Pastikan sudah menjalankan **ARCons > 1. Setup Scene** dan menyimpan scene (`Ctrl+S`).
2. Pastikan `File > Build Profiles > Android` aktif (IL2CPP, ARM64, OpenGL ES 3, Minimum API Level 24 — sudah diatur di `ProjectSettings.asset`).
3. Aktifkan *Developer Options* & *USB Debugging* di HP Android, lalu **Build And Run** (atau build `.apk` ke folder `Builds/` lalu kirim ke HP).
4. Pastikan **Google Play Services for AR (ARCore)** terpasang di HP.
5. Sebelum uji sungguhan, hapus data contoh lama (`V1` dan CSV contoh) agar tidak tercampur data asli.

## 6. Saran pengamanan

- Folder project Unity **belum memakai Git / belum di-backup ke cloud**. Segera salin folder `Assets`, `Packages`, `ProjectSettings`, dan `06_Laporan` ke Google Drive / flashdisk atau inisialisasi repositori Git.

## 7. Belum selesai

- Jalankan **ARCons > 1. Setup Scene** & uji ulang ekspor CSV ke `04_Pengujian`.
- Uji kamera AR di HP Android (ARCore).
- Cetak marker M01–M04 dan ukur fisik 180 mm (atau sesuaikan ukuran cetak + `MarkerSizeM` untuk uji meja kertas A3).
- Nilai Ta dan dasar standarnya (10 mm sekarang masih placeholder).
- Uji meja (skala 1:20) dan uji lapangan (5 × 10 m).
- Fitur lanjutan (rencana Bab 3): server, impor IFC/glTF, AprilTag/ArUco, heatmap, laporan as-built PDF.
- Proposal PKM-KC: Bab 2–4, sitasi Bab 1, biodata tim, prodi, dan dosen pembimbing.
