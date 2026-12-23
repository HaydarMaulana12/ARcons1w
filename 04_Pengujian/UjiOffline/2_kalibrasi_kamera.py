#!/usr/bin/env python3
"""2_kalibrasi_kamera.py - Kalibrasi kamera iPhone dari foto papan catur.

Persiapan: cetak papan catur (mis. 9x6 sudut dalam = 10x7 kotak), tempel rata di papan keras.
Ukur sisi satu kotak dengan penggaris (mm). Foto 15-25 kali dari sudut/jarak berbeda,
dengan pengaturan kamera YANG SAMA dengan foto uji (lensa utama 1x, jangan zoom, jangan HDR/mode potret).
Pakai:  python 2_kalibrasi_kamera.py --foto folder_catur --kolom 9 --baris 6 --kotak 25
Hasil:  kalibrasi.npz (K, distorsi, ukuran gambar) + RMS reproyeksi (piksel).
RMS > ~1 px berarti foto/papan kurang baik; ulangi.
"""
import argparse, glob, os, cv2, numpy as np

ap = argparse.ArgumentParser()
ap.add_argument("--foto", required=True)
ap.add_argument("--kolom", type=int, default=9, help="jumlah sudut dalam horizontal")
ap.add_argument("--baris", type=int, default=6, help="jumlah sudut dalam vertikal")
ap.add_argument("--kotak", type=float, default=25.0, help="sisi satu kotak (mm)")
ap.add_argument("--out", default="kalibrasi.npz")
a = ap.parse_args()

files = sorted(sum([glob.glob(os.path.join(a.foto, e)) for e in ("*.jpg", "*.JPG", "*.jpeg", "*.png", "*.PNG")], []))
obj = np.zeros((a.kolom * a.baris, 3), np.float32)
obj[:, :2] = np.mgrid[0:a.kolom, 0:a.baris].T.reshape(-1, 2) * a.kotak
op, ip, size = [], [], None
crit = (cv2.TERM_CRITERIA_EPS + cv2.TERM_CRITERIA_MAX_ITER, 40, 1e-4)
for f in files:
    g = cv2.imread(f, cv2.IMREAD_GRAYSCALE)
    if g is None: continue
    size = g.shape[::-1]
    ok, c = cv2.findChessboardCornersSB(g, (a.kolom, a.baris))
    if not ok:
        print("  lewati (papan tidak terdeteksi):", os.path.basename(f)); continue
    op.append(obj); ip.append(c.astype(np.float32))
if len(op) < 8:
    raise SystemExit(f"Hanya {len(op)} foto valid. Butuh minimal 8 (disarankan 15-25).")
rms, K, dist, _, _ = cv2.calibrateCamera(op, ip, size, None, None)
np.savez(a.out, K=K, dist=dist, size=np.array(size))
print(f"OK: {len(op)} foto dipakai | RMS reproyeksi = {rms:.3f} px | fx={K[0,0]:.1f} fy={K[1,1]:.1f} cx={K[0,2]:.1f} cy={K[1,2]:.1f}")
print("Disimpan:", a.out)
