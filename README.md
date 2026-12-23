# ARCons — AR Presisi untuk Stakeout & Verifikasi As-Built Konstruksi Sipil

Prototipe aplikasi Augmented Reality (Unity 6 + AR Foundation) untuk membantu *stakeout* dan verifikasi *as-built* konstruksi sipil dengan pendekatan lokalisasi multi-marker, *2D rigid least squares*, penguncian `ARAnchor`, kalibrasi lapangan, dan evaluasi galat statistik terhadap toleransi $T_a$.

- **Skema:** PKM-KC 2027 (Fakultas Teknik, Universitas Diponegoro)
- **Versi Unity:** `6000.6.7f1` (URP, AR Foundation `6.6.2`, ARCore `6.6.2`, ARKit `6.6.2`)
- **Status saat ini:** Prototipe antarmuka, lokalisasi, dan perhitungan berjalan di Unity Editor; **belum diuji di perangkat HP (ARCore/ARKit)** dan **belum memiliki data uji akurasi**.

---

## Alur Aplikasi (6 Layar)

1. **Beranda** — manajemen project lokal (buat, buka, hapus, indikator tahap).
2. **1 · Input desain** — nama project, toleransi $T_a$ (mm), **dasar standar $T_a$** (wajib sebelum publish), daftar koordinat titik desain $(X, Y, H)$, dan status prefab model 3D.
3. **2 · Rencana titik & offset** — perhitungan otomatis posisi marker di luar sudut bangunan (*bouwplank offset*), denah 2D blueprint, dan editor koordinat pusat marker.
4. **3–4 · Stakeout & kalibrasi** — verifikasi jarak horizontal antar-pusat marker menggunakan alat ukur fisik terhadap $T_a$ sebagai gerbang **Kunci & publish**.
5. **6 · Viewer AR** — pelacakan marker dengan *robust averaging* (Median + MAD) dan *2D rigid least squares* pada `ARAnchor`, indikator akurasi *live drift* / residu kunci, mode tampilan (*Struktur / Kelistrikan / Bangunan jadi*), dan slider progres.
6. **7 · Verifikasi as-built** — input koordinat ukur lapangan, perhitungan $\Delta X$, $\Delta Y$, galat $D$, rata-rata, SD sampel $(n-1)$, maksimum, RMSE, status **PASS/FAIL**, serta **Ekspor CSV** & **Salin CSV**.

---

## Struktur Folder

| Folder | Isi |
|---|---|
| `01_Proposal/` | PRD dan proposal PKM-KC |
| `02_Desain_UI/` | Pratinjau layar dan animasi (hasil simulasi, angkanya contoh) |
| `03_Unity/` | Dokumentasi UI. Kodenya ada di `Assets/ARCons/` |
| `04_Pengujian/` | Marker siap cetak, skrip uji offline, dan tempat CSV hasil ekspor |
| `06_Laporan/` | Log kerja dan progres |
| `Assets/`, `Packages/`, `ProjectSettings/` | Project Unity. Jangan dipindahkan |
| `Tools/` | Skrip bantu |

---

## Struktur Kode Utama

| File | Fungsi |
|---|---|
| `Assets/ARCons/Scripts/ArConsData.cs` | Model data JSON, penyimpanan lokal (`ProjectStore`), geometri offset & pasangan (`ArConsGeo`), statistik galat (`AccuracyStats`), dan ekspor CSV (`CsvExport`) |
| `Assets/ARCons/Scripts/SiteLocalizer.cs` | Sampling multi-frame marker, outlier rejection (Median + MAD), solver *2D rigid least squares*, penempatan `ARAnchor`, pemantauan drift, dan render garis/titik desain |
| `Assets/ARCons/Scripts/AppUI.cs` | Antarmuka 6 layar UI Toolkit (latar gradient navy, font Hanken Grotesk, animasi yang bisa dimatikan di Inspector), responsif **Portrait & Landscape** |
| `Assets/ARCons/Editor/ARConsSetup.cs` | Menu editor `ARCons > 1. Setup Scene`, pembuatan Reference Image Library (`ARConsMarkers.asset`), material URP Unlit (`ARConsDesignMat.mat`), pembersihan komponen template, dan pengaturan platform Android/iOS |
| `Assets/ARCons/Markers/M01.png` – `M04.png` | 4 gambar marker ARCore kontras tinggi dengan *crosshair* pusat (ukuran fisik default `180 mm`) |

---

## Cara Menjalankan di Unity Editor

1. Buka folder ini lewat **Unity Hub** (Unity `6000.6.7f1`).
2. Buka `Assets/Scenes/SampleScene.unity`.
3. Jalankan menu **ARCons > 1. Setup Scene** (otomatis menyusun library marker, material desain, Panel Settings, mematikan `EventSystem` / `ARPlaneManager` / `Object Spawner` bawaan template, dan mengatur orientasi serta Android Min SDK 24).
4. Tekan **Play** di tab **Game** (mendukung tampilan **Portrait** maupun **Landscape**).

---

## Catatan Ilmiah & Batasan

- Semua angka yang muncul saat pengujian alur di laptop adalah **data contoh**, bukan data pengujian akurasi.
- Nilai default $T_a = 10\text{ mm}$ merupakan *placeholder* dan wajib diganti dengan nilai yang merujuk pada standar konstruksi resmi sebelum pengujian & publikasi.
- Dokumentasi UI: `03_Unity/03_DokumentasiUI_v1_20261224.md`.
- Dokumentasi progres dan log kerja lengkap tersimpan di `06_Laporan/`:
  - `06_Laporan/06_ProgressARCons_v2_20261219.md`
  - `06_Laporan/06_LogKerjaARCons_v2_20261219.md`
