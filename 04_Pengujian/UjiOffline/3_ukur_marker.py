"""3_ukur_marker.py - Uji offline: dari foto marker, taksir posisi titik uji lalu bandingkan dengan rencana.

LOGIKA (meniru ide ARCons, tanpa AR/SLAM):
  1. Deteksi AprilTag 36h11 di tiap foto.
  2. Pose kamera terhadap sistem koordinat DESAIN dihitung dari sudut-sudut semua marker 'fit' (offset)
     yang posisinya diketahui dari desain (solvePnP planar, kuadrat terkecil dari >= 2 marker).
  3. Pusat tiap tag 'check' (titik uji di sudut bangunan) diproyeksikan sinar-kamera ke lantai (Z=0)
     -> koordinat desain hasil foto.
  4. Bandingkan dengan posisi rencana: dX, dY, D = sqrt(dX^2+dY^2).
  CATATAN 1: 'rencana' = posisi desain tempat Anda MELETAKKAN tag dengan meteran. Jadi D mencakup galat
  peletakan tag (meteran/laser) + galat deteksi foto. Ini BUKAN akurasi aplikasi AR penuh.
  CATATAN 2: marker 'fit' harus diletakkan LURUS: sisi atas tag (tulisan/pola tegak) menghadap +Y desain,
  kecuali kolom 'rot' (derajat, searah jarum jam dari atas) diisi. Pusat tag = koordinat X,Y di desain.

Pakai:
  python 3_ukur_marker.py --foto foto_uji --desain desain.csv --ukuran 101.6 --kalib kalibrasi.npz --ta 10
Tanpa --kalib dipakai perkiraan fokus iPhone 1x (kurang akurat; hasil diberi peringatan).

desain.csv (pemisah koma atau titik koma; satuan METER, X ke kanan, Y ke atas; kolom rot opsional):
  id,peran,nama,X,Y,rot
  1,fit,M01,-0.5,-0.5,0
  11,check,A,0,0,0
Hasil: hasil_titik.csv (per foto per titik), hasil_ringkas.csv (n, rata-rata, SD, maks, RMSE, status), format Excel Indonesia.
"""
import argparse, csv, glob, os, sys
import cv2, numpy as np

# ---------- argumen ----------
ap = argparse.ArgumentParser()
ap.add_argument("--foto", required=True, help="folder foto uji (jpg/png/heic tidak didukung -> ekspor JPG)")
ap.add_argument("--desain", required=True)
ap.add_argument("--ukuran", type=float, required=True, help="sisi hitam luar marker TERUKUR (mm)")
ap.add_argument("--kalib", default=None)
ap.add_argument("--ta", type=float, default=10.0, help="toleransi Ta (mm); 10 hanyalah placeholder")
ap.add_argument("--min-fit", type=int, default=2, help="minimal marker fit terdeteksi per foto")
ap.add_argument("--out", default=".")
a = ap.parse_args()

# ---------- baca desain ----------
def read_design(p):
    txt = open(p, encoding="utf-8-sig").read().replace(";", ",").splitlines()
    rows = list(csv.DictReader([l for l in txt if l.strip()]))
    D = {}
    for r in rows:
        D[int(r["id"])] = dict(role=r["peran"].strip(), name=r["nama"].strip(), rot=float((r.get("rot") or "0").replace(",", ".")),
                               xy=np.array([float(r["X"].replace(",", ".")), float(r["Y"].replace(",", "."))]))
    return D
design = read_design(a.desain)

# ---------- kamera ----------
dist = np.zeros(5)
K = None
if a.kalib:
    z = np.load(a.kalib); K0, dist = z["K"], z["dist"]; K = K0
files = sorted(sum([glob.glob(os.path.join(a.foto, e)) for e in ("*.jpg", "*.JPG", "*.jpeg", "*.png", "*.PNG")], []))
if not files: sys.exit("Tidak ada foto di " + a.foto)

dic = cv2.aruco.getPredefinedDictionary(cv2.aruco.DICT_APRILTAG_36h11)
prm = cv2.aruco.DetectorParameters()
prm.cornerRefinementMethod = cv2.aruco.CORNER_REFINE_SUBPIX
det = cv2.aruco.ArucoDetector(dic, prm)
s = a.ukuran / 1000.0


def center_px(c):
    """Pusat tag = perpotongan diagonal (benar secara perspektif). c: (4,2) TL,TR,BR,BL."""
    h = lambda p: np.array([p[0], p[1], 1.0])
    p = np.cross(np.cross(h(c[0]), h(c[2])), np.cross(h(c[1]), h(c[3])))
    return p[:2] / p[2]

def world_corners(xy, rot_deg):
    """Sudut tag (TL,TR,BR,BL) di bidang desain; rot searah jarum jam dilihat dari atas."""
    th = np.deg2rad(-rot_deg); Rz = np.array([[np.cos(th), -np.sin(th)], [np.sin(th), np.cos(th)]])
    loc = np.array([[-s/2, s/2], [s/2, s/2], [s/2, -s/2], [-s/2, -s/2]])
    xy2 = (loc @ Rz.T) + xy
    return np.hstack([xy2, np.zeros((4, 1))]).astype(np.float64)

def ray_to_floor(px, Kc, dist, rv, tv):
    R = cv2.Rodrigues(rv)[0]; cam = (-R.T @ tv).flatten()
    n = cv2.undistortPoints(np.array(px, np.float64).reshape(1, 1, 2), Kc, dist).reshape(2)
    d = R.T @ np.array([n[0], n[1], 1.0])
    lam = -cam[2] / d[2]
    return (cam + lam * d)[:2]

rows, per_photo = [], []
warn_nokalib = False
for f in files:
    img = cv2.imread(f)
    if img is None: continue
    h, w = img.shape[:2]
    if K is None:
        fx = 0.722 * max(w, h)        # perkiraan iPhone 1x (setara 26 mm); GANTI dengan kalibrasi
        Kc = np.array([[fx, 0, w/2], [0, fx, h/2], [0, 0, 1]]); warn_nokalib = True
    else:
        Kc = K
        if abs(Kc[0, 2] - w/2) > 0.1*w:
            print(f"  PERINGATAN {os.path.basename(f)}: ukuran foto tidak cocok dengan kalibrasi")
    corners, ids, _ = det.detectMarkers(img)
    if ids is None: print("  tanpa marker:", os.path.basename(f)); continue
    found = {int(i): c.reshape(4, 2).astype(np.float64) for c, i in zip(corners, ids.flatten()) if int(i) in design}
    fit_ids = [i for i in found if design[i]["role"] == "fit"]
    chk_ids = [i for i in found if design[i]["role"] == "check"]
    if len(fit_ids) < a.min_fit or not chk_ids:
        print(f"  lewati {os.path.basename(f)}: fit={len(fit_ids)} check={len(chk_ids)}"); continue
    OBJ = np.vstack([world_corners(design[i]["xy"], design[i]["rot"]) for i in fit_ids])
    IMG = np.vstack([found[i] for i in fit_ids])
    ok, rv, tv = cv2.solvePnP(OBJ, IMG, Kc, dist, flags=cv2.SOLVEPNP_IPPE)
    if not ok: print("  solvePnP gagal:", os.path.basename(f)); continue
    rv, tv = cv2.solvePnPRefineLM(OBJ, IMG, Kc, dist, rv, tv)
    proj = cv2.projectPoints(OBJ, rv, tv, Kc, dist)[0].reshape(-1, 2)
    rms_px = float(np.sqrt(((proj - IMG) ** 2).sum(1).mean()))
    back = np.array([ray_to_floor(p, Kc, dist, rv, tv) for p in IMG])
    rms_mm = float(np.sqrt(((back - OBJ[:, :2]) ** 2).sum(1).mean()) * 1000)
    per_photo.append((os.path.basename(f), len(fit_ids), rms_px, rms_mm))
    for i in chk_ids:
        est = ray_to_floor(center_px(found[i]), Kc, dist, rv, tv); pl = design[i]["xy"]
        dx, dy = (est - pl) * 1000
        cam = (-cv2.Rodrigues(rv)[0].T @ tv).flatten()
        rows.append(dict(foto=os.path.basename(f), titik=design[i]["name"], Xr=pl[0], Yr=pl[1], Xf=est[0], Yf=est[1],
                         dx=dx, dy=dy, D=float(np.hypot(dx, dy)), nfit=len(fit_ids), fitrms=rms_mm,
                         jarak=float(np.linalg.norm(cam - np.array([pl[0], pl[1], 0])))))

if not rows: sys.exit("Tidak ada titik uji yang bisa dihitung. Periksa foto/ID/desain.")
fmt = lambda v, d=3: f"{v:.{d}f}".replace(".", ",")
os.makedirs(a.out, exist_ok=True)
with open(os.path.join(a.out, "hasil_titik.csv"), "w", encoding="utf-8-sig", newline="") as fh:
    w_ = csv.writer(fh, delimiter=";")
    w_.writerow(["Foto", "Titik", "X_rencana_m", "Y_rencana_m", "X_foto_m", "Y_foto_m", "dX_mm", "dY_mm", "D_mm",
                 "n_marker_fit", "RMS_sisa_fit_mm", "jarak_kamera_m"])
    for r in rows:
        w_.writerow([r["foto"], r["titik"], fmt(r["Xr"], 4), fmt(r["Yr"], 4), fmt(r["Xf"], 4), fmt(r["Yf"], 4),
                     fmt(r["dx"], 1), fmt(r["dy"], 1), fmt(r["D"], 1), r["nfit"], fmt(r["fitrms"], 1), fmt(r["jarak"], 2)])
Dv = np.array([r["D"] for r in rows]); n = len(Dv)
mean, sd, mx, rmse = Dv.mean(), (Dv.std(ddof=1) if n > 1 else float("nan")), Dv.max(), float(np.sqrt((Dv ** 2).mean()))
status = "PASS" if mx <= a.ta else "FAIL"
with open(os.path.join(a.out, "hasil_ringkas.csv"), "w", encoding="utf-8-sig", newline="") as fh:
    w_ = csv.writer(fh, delimiter=";")
    w_.writerow(["n", "rata2_mm", "SD_mm", "maks_mm", "RMSE_mm", "Ta_mm", "status", "catatan"])
    w_.writerow([n, fmt(mean, 1), fmt(sd, 1), fmt(mx, 1), fmt(rmse, 1), fmt(a.ta, 1), status,
                 "uji offline foto; Ta placeholder; bukan hasil aplikasi AR penuh"])
print(f"\n{len(per_photo)} foto dipakai, {n} pengamatan titik uji")
print(f"D (mm): rata-rata {mean:.1f} | SD {sd:.1f} | maks {mx:.1f} | RMSE {rmse:.1f} | Ta {a.ta:.1f} -> {status}")
print("Per foto (nama, n marker fit, RMS reproyeksi px, RMS sisa fit di lantai mm):")
for p in per_photo: print(f"  {p[0]:30s} fit={p[1]}  {p[2]:.2f} px  {p[3]:.1f} mm")
if warn_nokalib: print("\nPERINGATAN: tanpa --kalib. Fokus kamera diperkirakan; angka hanya kasar.")
print("Tulis: hasil_titik.csv, hasil_ringkas.csv di", os.path.abspath(a.out))
