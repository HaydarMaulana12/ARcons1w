#!/usr/bin/env python3
"""4_uji_skrip_sintetis.py - Memeriksa bahwa skrip 3 bekerja, memakai foto BUATAN (render sintetis).

INI UJI SKRIP, BUKAN HASIL PENELITIAN. Angkanya tidak boleh dikutip sebagai hasil akurasi.
Dibuat: tata letak kecil 2x1 m (offset 0,5 m), 4 marker fit + 4 tag titik uji,
kamera virtual (f=2900 px, 4032x3024) dari ketinggian ~3,5 m, beberapa posisi.
Satu titik uji (B) sengaja digeser +5 mm di X; skrip 3 harus melaporkan dX ~ +5 mm pada titik B.
"""
import os, subprocess, sys, numpy as np, cv2
out = "sintetis"; os.makedirs(out + "/foto", exist_ok=True)
S = 0.1016                                    # sisi marker (m)
fit = {1: (-0.5, -0.5), 2: (2.5, -0.5), 3: (2.5, 1.5), 4: (-0.5, 1.5)}
chk = {11: ("A", 0, 0), 12: ("B", 2, 0), 13: ("C", 2, 1), 14: ("D", 0, 1)}
with open(out + "/desain.csv", "w") as f:
    f.write("id,peran,nama,X,Y\n")
    for i, (x, y) in fit.items(): f.write(f"{i},fit,M0{i},{x},{y}\n")
    for i, (n, x, y) in chk.items(): f.write(f"{i},check,{n},{x},{y}\n")
shift = {12: (0.005, 0.0)}                    # galat peletakan yang disengaja (m)
Wd, Hd, F = 4032, 3024, 2900.0
K = np.array([[F, 0, Wd/2], [0, F, Hd/2], [0, 0, 1]])
np.savez(out + "/kalibrasi.npz", K=K, dist=np.zeros(5), size=np.array([Wd, Hd]))
dic = cv2.aruco.getPredefinedDictionary(cv2.aruco.DICT_APRILTAG_36h11)
tags = {i: cv2.aruco.generateImageMarker(dic, i, 400) for i in list(fit) + list(chk)}
rng = np.random.default_rng(1)

def pose(pos, tgt):
    fwd = (tgt - pos); fwd /= np.linalg.norm(fwd)
    right = np.cross(fwd, [0, 1, 0]); right /= np.linalg.norm(right)
    down = np.cross(fwd, right)
    R = np.vstack([right, down, fwd]); return R, -R @ pos

cams = [((1.0, 0.3, 3.5), (1.0, 0.5, 0)), ((0.6, 0.2, 3.3), (1.0, 0.5, 0)), ((1.4, 0.8, 3.7), (1.0, 0.5, 0))]
for k, (p, t) in enumerate(cams):
    R, tv = pose(np.array(p), np.array(t))
    img = np.full((Hd, Wd, 3), 235, np.uint8)
    for i, tg in tags.items():
        cx, cy = fit[i] if i in fit else chk[i][1:]
        dx, dy = shift.get(i, (0, 0)); cx += dx; cy += dy
        W3 = np.array([[cx - S/2, cy + S/2, 0], [cx + S/2, cy + S/2, 0], [cx + S/2, cy - S/2, 0], [cx - S/2, cy - S/2, 0]])
        px = (K @ (R @ W3.T + tv[:, None])); px = (px[:2] / px[2]).T.astype(np.float32)
        src = np.float32([[0, 0], [399, 0], [399, 399], [0, 399]])
        Hm = cv2.getPerspectiveTransform(src, px)
        cv2.warpPerspective(cv2.cvtColor(tg, cv2.COLOR_GRAY2BGR), Hm, (Wd, Hd), dst=img, borderMode=cv2.BORDER_TRANSPARENT)
    img = cv2.GaussianBlur(img, (0, 0), 1.2)
    img = np.clip(img.astype(np.float32) + rng.normal(0, 3, img.shape), 0, 255).astype(np.uint8)
    cv2.imwrite(f"{out}/foto/sint_{k+1}.jpg", img, [cv2.IMWRITE_JPEG_QUALITY, 92])
print("Foto sintetis dibuat. Menjalankan skrip 3 ...\n")
subprocess.run([sys.executable, "3_ukur_marker.py", "--foto", out + "/foto", "--desain", out + "/desain.csv",
                "--ukuran", str(S * 1000), "--kalib", out + "/kalibrasi.npz", "--ta", "10", "--out", out + "/hasil"], check=True)
print("\nHarapan: titik B dX ~ +5 mm (digeser sengaja), titik lain mendekati 0. Ini hanya uji skrip.")
