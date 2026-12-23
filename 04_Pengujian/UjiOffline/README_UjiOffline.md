# Uji offline ARCons dari foto iPhone (AprilTag + OpenCV)

Tujuan: mengukur **seberapa teliti posisi titik uji bisa ditaksir dari foto marker**, memakai desain sebagai acuan.
Ini cuma pengganti sementara selagi belum ada perangkat ARCore/Mac. **Bukan** bukti akurasi aplikasi AR penuh
(tidak ada pelacakan gerak/SLAM, tidak ada ARCore). Gunakan di proposal sebagai "uji pendahuluan".

## Pasang
```
pip install opencv-contrib-python numpy pillow
```
(Python 3.9+. Skrip sudah diuji pada OpenCV 5.0; OpenCV 4.7+ juga memiliki API yang dipakai.)

## Langkah
1. `python 1_buat_marker.py` -> `marker_apriltag.pdf` (ID 1-4 = marker offset, ID 11-14 = titik uji).
   Cetak **100% / Actual size**. **Ukur sisi hitam dengan penggaris** (nilai ideal 101,6 mm). Ini angka `--ukuran`.
2. Kalibrasi kamera (sekali): cetak papan catur 9x6 sudut dalam, foto 15-25x dari berbagai sudut dengan kamera
   utama 1x (tanpa zoom, tanpa mode potret). Simpan sebagai JPG (HEIC: ubah ke JPG/ekspor "Paling Kompatibel").
   `python 2_kalibrasi_kamera.py --foto folder_catur --kotak 25`  (25 = sisi kotak hasil ukur penggaris, mm). Target RMS < 1 px.
3. Tata letak skala kecil (saran): bangunan 2 x 1 m, offset 0,5 m. Tempel marker ID 1-4 di titik
   (-0,5;-0,5) (2,5;-0,5) (2,5;1,5) (-0,5;1,5) dan tag titik uji ID 11-14 di sudut (0,0) (2,0) (2,1) (0,1).
   Letakkan **pusat** tag tepat di titik (ukur dengan meteran/laser dari titik referensi 0,0). **Semua tag lurus:** sisi atas tag
   (arah pola tegak, sesuai tulisan "ID" di PDF) menghadap +Y. Lantai/papan harus datar. Catat akurasi alat ukur Anda.
   Mengapa skala kecil: tag 10 cm pada jarak foto > ~5 m terlalu kecil di foto; tata letak 10x5 m asli (rentang marker 13 m)
   tidak bisa difoto sekali jepret dengan tag sekecil itu. Untuk skala asli gunakan tag lebih besar atau pasangan marker per foto.
4. Foto dari ketinggian 2-4 m, tegak sampai agak miring, minimal 10 foto dengan variasi jarak/sudut/cahaya. Setiap foto harus memuat
   >= 2 marker offset dan >= 1 tag titik uji (idealnya semuanya). Simpan JPG di `foto_uji/`.
5. `python 3_ukur_marker.py --foto foto_uji --desain desain_contoh.csv --ukuran 101.6 --kalib kalibrasi.npz --ta 10 --out hasil`
   (ganti `--ukuran` dengan hasil ukur penggaris, `--ta` dengan nilai Ta resmi bila sudah ada; 10 hanya placeholder).

## Keluaran
- `hasil_titik.csv`: per foto per titik: X/Y rencana, X/Y hasil foto, dX, dY, D (mm), jumlah marker fit, RMS sisa fit, jarak kamera.
- `hasil_ringkas.csv`: n, rata-rata, SD (n-1), maks, RMSE, Ta, status PASS/FAIL (PASS bila maks <= Ta, sesuai rumus project).
  Format Excel Indonesia (pemisah `;`, desimal `,`, UTF-8 BOM). Salin ke sheet 01-09 workbook Pengujian_Akurasi_AR_Template.xlsx.
  Pemetaan: X_foto/Y_foto setara kolom "ukur" versi foto; ubah label menjadi "hasil estimasi foto", bukan "ukur lapangan".

## Cara membaca hasil (jujur)
- D = galat peletakan tag oleh Anda + galat deteksi foto + galat kalibrasi/ukuran cetak. Ketiganya tidak bisa dipisahkan dari data ini.
- Bila D membesar saat jarak kamera naik atau sudut miring, itu efek geometri foto, bukan "AI kurang pintar".
- Bila RMS sisa fit besar (> 2-3 mm) padahal kalibrasi bagus: curigai tag tidak lurus/miring, ukuran cetak meleset, atau posisi meteran salah.
- Laporkan angka apa adanya walau di atas Ta. Hasil ini tidak boleh disebut hasil aplikasi ARCons di HP.

## Uji skrip (bukan hasil penelitian)
`python 4_uji_skrip_sintetis.py` merender foto buatan dan menjalankan skrip 3. Titik B sengaja digeser +5 mm;
skrip melaporkan dX sekitar +5 mm di titik B dan sekitar 0,2-0,6 mm di titik lain. Itu hanya membuktikan skrip tidak keliru secara matematis,
bukan akurasi nyata iPhone (foto buatan tidak punya masalah lensa, fokus, cahaya, atau tag yang miring).
