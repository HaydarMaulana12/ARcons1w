# ARCons: Dokumentasi UI

Versi 1, 24 Desember 2026. Unity 6000.6.7f1, UI Toolkit, AR Foundation 6.x.

Tampilan 6 layar ARCons dirapikan supaya terlihat lebih profesional. Alur, rumus, dan penyimpanan data **tidak diubah**. Kodenya sudah terpasang di project, tetapi belum dijalankan di Unity.

## 1. Status

| Pemeriksaan | Hasil |
|---|---|
| Kode dicocokkan dengan sumber referensi C# Unity 6000.6 | 0 error pada `AppUI.cs`. AR Foundation dan Input System diganti tiruan karena tidak ada di sumber itu |
| Render 68 tampilan (landscape sempit dan lebar, portrait, tema terang) | Tidak ada teks terpotong. Layar Desain di portrait bisa digulir sedikit |
| Alur dibandingkan dengan versi 21 Des | Tujuan pindah layar, simpan, hapus, ekspor, dan hitungan sama, juga setelah animasi ditambahkan |
| Dijalankan di Unity Editor | **Belum** (dicek sendiri, lihat bagian 5) |
| Dijalankan di HP | **Belum** |

Render dibuat dengan perender tiruan di luar Unity, jadi hasil di Unity bisa sedikit berbeda. Semua angka di gambar pratinjau adalah **contoh**, bukan hasil uji.

## 2. Yang berubah

| Bagian | Sekarang |
|---|---|
| Font | Hanken Grotesk (Regular, Medium, SemiBold). Lebar semua angkanya sama |
| Latar | Gradient biru navy tetap dipertahankan |
| Panel | Navy hampir solid (kepekatan 84%). Kotak isian dan tombol solid |
| Angka yang diisi | Rata tengah di kotaknya, judul kolom ikut di tengah |
| Angka hasil hitungan | Rata kanan, supaya mudah dibandingkan ke bawah |
| Margin kiri dan kanan | 32 (landscape), 20 (portrait), selalu sama besar walau ada notch |
| Portrait | Isi yang pendek berada di tengah layar. Tombol menu sekarang ada di semua layar project |
| Tombol utama | Satu per layar, warna putih. Di layar project selalu di kanan bawah (landscape) atau baris bawah (portrait) |
| Kartu Verifikasi | Galat maks jadi angka terbesar, lalu PASS/FAIL, penggaris Ta, dan n, rata-rata, SD, RMSE |
| Kolom Rencana | Dipisah jadi X dan Y |
| Denah | Ada grid meter, ukuran sisi, dan garis antar-marker sesuai status |
| Notifikasi | Di landscape muncul di kolom kanan supaya tidak menutupi denah. Di Viewer muncul di atas panel kontrol |

### Animasi

| Saat | Yang bergerak |
|---|---|
| Tombol ditekan | Mengecil sedikit, dengan riak dari titik sentuh |
| Pindah tahap | Maju: isi datang dari kanan. Mundur: dari kiri. Nomor tahap ikut berganti |
| Hitung posisi marker | Marker keluar dari sudut bangunan ke titik offsetnya |
| Isi jarak di Kalibrasi | Garis pasangannya memanjang dengan warna status. Tombol Kunci & publish membesar sekali saat siap ditekan |
| Posisi terkunci di Viewer | Tepi kartu akurasi menyala sekali |
| Layar penuh di Viewer | Kartu dan kontrol bergeser keluar atau masuk |
| Masuk Verifikasi | Angka statistik menghitung naik, jarum penggaris meluncur, centang muncul berurutan |
| Tambah atau hapus | Baris baru disorot sebentar, baris yang dihapus memudar |

Angka akurasi di Viewer sengaja **tidak** dianimasikan, supaya yang terbaca selalu nilai terakhir.

Untuk mematikan semua animasi: pilih objek yang memuat `AppUI` di Hierarchy, lalu hapus centang **Animasi** di Inspector.

## 3. Enam layar

| Layar | Fungsi | Tombol utama |
|---|---|---|
| Beranda | Daftar project: buat, buka, hapus | + Project baru |
| 1 Desain | Nama, Ta dan dasar standarnya, titik desain | Simpan & lanjut: Titik |
| 2 Titik | Offset marker 1–2 m di luar sudut, denah, koordinat marker | Lanjut: Stakeout & kalibrasi |
| 3 Kalibrasi | Isi jarak antar-marker hasil meteran, cek terhadap Ta | Kunci & publish |
| 4 Viewer AR | Estimasi akurasi, mode tampilan, slider Progres | Kunci, lalu berubah jadi Verifikasi |
| 5 Verifikasi | Isi posisi hasil ukur, hitung galat, PASS/FAIL | Ekspor CSV |

Rumus yang dipakai:

- ΔX = X ukur − X rencana, ΔY = Y ukur − Y rencana
- Galat D = √(ΔX² + ΔY²)
- PASS bila galat maks ≤ Ta

## 4. Aturan tampilan

Pegang aturan ini kalau menambah layar baru.

1. Hijau, kuning, dan merah hanya untuk status dan peringatan. Jangan dipakai sebagai hiasan. Arti untuk akurasi di Viewer:
   - Hijau: akurasi ≤ Ta
   - Kuning: di atas Ta sampai 2,5 × Ta
   - Merah: lebih dari 2,5 × Ta
2. Satu tombol utama per layar.
3. Jarak antar-elemen kelipatan 4.
4. Teks paling kecil 12.
5. Data contoh selalu diberi label "Contoh".

Warna tema gelap:

| Peran | Nama di kode | Warna |
|---|---|---|
| Latar dasar | `cBg` | `#050914` |
| Panel | `cPanel` | `#0F1930`, 84% |
| Panel di atas kamera | `cHud` | `#0E172B`, 90% |
| Kotak isian | `cField` | `#1C2947` |
| Tombol biasa | `cRaised` | `#283859` |
| Tombol utama | `cPrimary` | `#F2F6FF`, teks `#0A1733` |
| Teks utama | `cText` | `#F4F7FF` |
| Hijau / kuning / merah | `cGood` / `cWarn` / `cBad` | `#55C58A` / `#F0C04E` / `#F07360` |

## 5. Cara mengecek di Unity

1. Klik jendela Unity dan tunggu sampai kompilasi dan impor font selesai.
2. Buka **Window > General > Console**. Peringatan kuning tentang `FindFirstObjectByType` boleh diabaikan. Kalau ada tulisan merah, kirim screenshot-nya.
3. Tekan **Play**.
4. Centang satu per satu:
   - [ ] Font berubah (bukan Jost lagi)
   - [ ] Nama project terbaca utuh di layar Desain
   - [ ] Angka di kotak isian berada di tengah, juga saat sedang diketik
   - [ ] Hasil Selisih dan Status di Kalibrasi berubah setelah angka diisi
   - [ ] Slider Progres bisa digeser
   - [ ] Tombol beriak saat ditekan, dan animasi pindah layar terasa lancar
   - [ ] Tombol tema terang berfungsi
   - [ ] Ekspor CSV membuat file di `04_Pengujian`
5. Ubah Game view ke ukuran portrait (misalnya 1080 × 2160), lalu cek ulang.

## 6. Mengubah tampilan sendiri

Semua ada di `Assets/ARCons/Scripts/AppUI.cs`:

| Mau mengubah | Cari di kode |
|---|---|
| Warna | `SetTheme` |
| Kepekatan panel | `cPanel`, angka `0.84f` (1 = solid penuh) |
| Margin layar | `Edge` dan `HudEdge` |
| Font | `Fonts/HankenGrotesk-` |
| Perataan angka isian | `Field(TextAnchor.MiddleCenter)` |

## 7. File

| File | Keterangan |
|---|---|
| `Scripts/AppUI.cs` | Diganti dengan versi baru |
| `Resources/Fonts/HankenGrotesk-*.ttf` dan `HankenGrotesk-OFL.txt` | Font yang dipakai dan lisensinya |
| `ArConsData.cs`, `SiteLocalizer.cs`, `MarkerPreview.cs`, `ARConsSetup.cs` | Tidak diubah |

`Jost-Regular`, `Jost-Bold`, dan `Jost-Light` tetap disimpan sebagai font pengganti dan untuk versi lama. Font percobaan lain (Barlow, IBM Plex Sans, Jost-Medium, Jost-Tabular) dipindahkan ke `_Arsip` oleh `Tools/rapikan_laptop.ps1`.

**Kembali ke versi lama:** versi 21 Desember tersimpan di git, commit `96fdfac`. Jalankan `git checkout 96fdfac -- Assets/ARCons/Scripts/AppUI.cs`.

## 8. Batasan

- UI yang rapi tidak menambah akurasi. Akurasi tetap harus dibuktikan lewat uji meja dan uji lapangan.
- Ta 10 mm di aplikasi masih angka contoh. Ganti dengan nilai yang punya dasar standar.
- Panel transparan tidak memburamkan latar di belakangnya, hanya tembus pandang.
- Karena rata tengah, koma di kotak isian tidak lurus kalau jumlah digitnya beda (13,002 dan 8,004).
- Data masih tersimpan di perangkat. Sinkron ke server belum dibuat.
- Viewer AR belum diuji di HP. HP Android yang ada tidak mendukung ARCore.

## 9. Langkah berikutnya

1. Cek di Unity dengan daftar di bagian 5.
2. Pinjam HP Android yang mendukung ARCore untuk menguji Viewer AR.
3. Tentukan dasar standar untuk Ta sebelum uji meja.
