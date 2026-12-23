#!/usr/bin/env python3
"""1_buat_marker.py - Buat PDF marker AprilTag 36h11 siap cetak (ukuran PASTI).

Pakai:  python 1_buat_marker.py                 -> marker id 1-4 (offset) dan 11-14 (titik uji)
        python 1_buat_marker.py --ids 1 2 3 4   -> id sendiri
Hasil:  marker_apriltag.pdf  (cetak 100% / 'Actual size', JANGAN 'Fit to page')

Ukuran sisi hitam luar = cell*8 piksel pada 300 dpi. cell=150 -> 1200 px = 4 inci = 101,6 mm.
Setelah cetak, UKUR sisi marker dengan penggaris dan masukkan nilainya (mm) ke
3_ukur_marker.py lewat --ukuran. Skala printer yang meleset langsung merusak hasil.
Butuh: pip install opencv-contrib-python pillow numpy
"""
import argparse, cv2, numpy as np
from PIL import Image, ImageDraw, ImageFont

ap = argparse.ArgumentParser()
ap.add_argument("--ids", type=int, nargs="+", default=[1, 2, 3, 4, 11, 12, 13, 14])
ap.add_argument("--cell", type=int, default=150, help="piksel per kotak @300dpi (150 = 101,6 mm)")
ap.add_argument("--out", default="marker_apriltag.pdf")
a = ap.parse_args()

DPI = 300
side_px = a.cell * 8                      # 6x6 data + 1 kotak border tiap sisi
side_mm = side_px / DPI * 25.4
A4 = (int(8.27 * DPI), int(11.69 * DPI))  # 2481 x 3507
d = cv2.aruco.getPredefinedDictionary(cv2.aruco.DICT_APRILTAG_36h11)
try:
    font = ImageFont.truetype("DejaVuSans.ttf", 48)
except Exception:
    font = ImageFont.load_default()

pages = []
for k in range(0, len(a.ids), 2):
    pg = Image.new("L", A4, 255)
    dr = ImageDraw.Draw(pg)
    for slot, mid in enumerate(a.ids[k:k + 2]):
        tag = cv2.aruco.generateImageMarker(d, mid, side_px)        # hitam-putih, border sudah ada
        im = Image.fromarray(tag)
        # area putih (quiet zone) di sekeliling tag sudah putih; geser ke tengah slot
        x0 = (A4[0] - side_px) // 2
        y0 = 250 + slot * (A4[1] // 2) if slot == 0 else A4[1] // 2 + 120
        pg.paste(im, (x0, y0))
        dr.text((x0, y0 - 90), f"ID {mid}   sisi hitam = {side_mm:.1f} mm", fill=0, font=font)
        # garis ukur 50 mm untuk cek skala cetak
        bx = x0; by = y0 + side_px + 70
        L = int(50 / 25.4 * DPI)
        dr.line([(bx, by), (bx + L, by)], fill=0, width=6)
        dr.line([(bx, by - 20), (bx, by + 20)], fill=0, width=6)
        dr.line([(bx + L, by - 20), (bx + L, by + 20)], fill=0, width=6)
        dr.text((bx + L + 30, by - 28), "= 50 mm (cek dengan penggaris)", fill=0, font=font)
    pages.append(pg.convert("RGB"))
pages[0].save(a.out, save_all=True, append_images=pages[1:], resolution=DPI)
print(f"OK: {a.out} | {len(a.ids)} marker | sisi hitam {side_mm:.2f} mm | cetak 100%, ukur ulang pakai penggaris")
