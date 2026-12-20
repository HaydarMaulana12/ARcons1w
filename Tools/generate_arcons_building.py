"""generate_arcons_building.py
Jalankan: blender --background --python generate_arcons_building.py -- <output.fbx>
Koordinat dalam skrip = koordinat Unity (X panjang A->B, Y tinggi, Z lebar A->D), 1 unit = 1 m.
Dipetakan ke Blender (x, z, y) agar Z-up Blender = Y-up Unity.
"""
import sys, bpy, bmesh
from mathutils import Vector, Matrix

out = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "BangunanARCons_10x5m.fbx"
L, W, H, RIDGE, OVER = 10.0, 5.0, 3.2, 4.8, 0.5

bpy.ops.wm.read_factory_settings(use_empty=True)

def hexc(h, a=1.0):
    h = h.lstrip("#"); return tuple(int(h[i:i+2], 16) / 255 for i in (0, 2, 4)) + (a,)

COL = dict(foot="#3F6FC4", sloof="#4A80DA", slab="#7FAEFF", kolom="#5B9BFF", balok="#8CB9FF", rangka="#A9CBFF",
           panel="#F05A30", kabel="#F5D042", lampu="#F5D042", lantai="#D8D2C6", teras="#C9C3B8", dinding="#E8DFD1",
           kusen="#8A6A4D", pintu="#5C4330", kaca="#9CCBFF", atap="#A8442A", lisplang="#7E3320")
_m = {}
def mat(k):
    if k not in _m:
        m = bpy.data.materials.new("Bld_" + k); m.use_nodes = True
        b = m.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = hexc(COL[k])
        b.inputs["Roughness"].default_value = 0.6
        if k == "kaca":
            b.inputs["Alpha"].default_value = 0.35; m.blend_method = "BLEND"
        _m[k] = m
    return _m[k]

def U(v):  # unity -> blender
    return Vector((v[0], v[2], v[1]))

def empty(name, parent=None):
    e = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(e)
    if parent: e.parent = parent
    return e

def mesh_obj(name, bm, parent, mk):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); me.materials.append(mat(mk))
    bpy.context.scene.collection.objects.link(o); o.parent = parent
    return o

def strut(parent, name, mk, p0, p1, w, h, extra=0.0):
    a, b = U(p0), U(p1); d = b - a; ln = d.length + extra; z = d.normalized()
    ref = Vector((0, 0, 1)) if abs(z.z) < 0.99 else Vector((1, 0, 0))
    x = ref.cross(z).normalized(); y = z.cross(x)
    R = Matrix(((x.x, y.x, z.x, 0), (x.y, y.y, z.y, 0), (x.z, y.z, z.z, 0), (0, 0, 0, 1)))
    M = Matrix.Translation((a + b) / 2) @ R @ Matrix.Diagonal((w, h, ln, 1))
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bmesh.ops.transform(bm, matrix=M, verts=bm.verts)
    return mesh_obj(name, bm, parent, mk)

def box(parent, name, mk, c, s):
    a = Vector(c); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.transform(bm, matrix=Matrix.Translation(U(c)) @ Matrix.Diagonal((s[0], s[2], s[1], 1)), verts=bm.verts)
    return mesh_obj(name, bm, parent, mk)

def beam(parent, name, mk, x0, z0, x1, z1, yc, w, h):
    if abs(z0 - z1) < 1e-6: box(parent, name, mk, ((x0 + x1) / 2, yc, z0), (abs(x1 - x0) + w, h, w))
    else: box(parent, name, mk, (x0, yc, (z0 + z1) / 2), (w, h, abs(z1 - z0) + w))

root = empty("BangunanARCons_10x5m")
st, el, bj = empty("Struktur", root), empty("Kelistrikan", root), empty("BangunanJadi", root)

# ---------------- STRUKTUR
pts = [(0, 0), (5, 0), (10, 0), (10, 5), (5, 5), (0, 5)]
g = empty("01_Pondasi_Sloof", st)
for i, (x, z) in enumerate(pts, 1): box(g, f"Tapak{i}", "foot", (x, -0.45, z), (0.8, 0.3, 0.8))
for n, a in dict(A_B=(0, 0, L, 0), D_C=(0, W, L, W), A_D=(0, 0, 0, W), B_C=(L, 0, L, W), Tengah=(5, 0, 5, W)).items():
    beam(g, "Sloof" + n, "sloof", *a, -0.15, 0.2, 0.3)
g = empty("02_Pelat_Lantai", st); box(g, "Pelat", "slab", (L / 2, 0.06, W / 2), (L, 0.12, W))
g = empty("03_Kolom_Utama", st)
for i, (x, z) in enumerate(pts, 1): box(g, f"K{i}", "kolom", (x, H / 2, z), (0.3, H, 0.3))
g = empty("04_Balok_RingBalk", st)
for n, a in dict(A_B=(0, 0, L, 0), D_C=(0, W, L, W), A_D=(0, 0, 0, W), B_C=(L, 0, L, W), Melintang=(5, 0, 5, W)).items():
    beam(g, "Ring" + n, "balok", *a, H - 0.15, 0.2, 0.3)
g = empty("05_Rangka_Atap", st)
for x in (0, 5, 10):
    A, M, D = (x, H, 0), (x, RIDGE, W / 2), (x, H, W)
    strut(g, f"KK{x}_R1", "rangka", A, M, 0.08, 0.12); strut(g, f"KK{x}_R2", "rangka", M, D, 0.08, 0.12)
    strut(g, f"KK{x}_Tarik", "rangka", A, D, 0.08, 0.10); strut(g, f"KK{x}_Tiang", "rangka", (x, H, W / 2), M, 0.07, 0.07)
strut(g, "Bubungan", "rangka", (0, RIDGE, W / 2), (L, RIDGE, W / 2), 0.1, 0.1)
sl = (RIDGE - H) / (W / 2)
for z in (1.25, 3.75):
    y = H + sl * min(z, W - z) + 0.04; strut(g, f"Gording{z}", "rangka", (0, y, z), (L, y, z), 0.08, 0.08)

# ---------------- KELISTRIKAN
g = empty("01_Panel_MCB", el); box(g, "PanelMCB", "panel", (0.2, 1.5, 4.3), (0.12, 0.45, 0.32))
g = empty("02_Jalur_Kabel_Utama", el)
strut(g, "Riser", "kabel", (0.2, 1.72, 4.3), (0.2, 3.05, 4.3), 0.05, 0.05)
strut(g, "CabangZ", "kabel", (0.2, 3.05, 4.3), (0.2, 3.05, 2.5), 0.05, 0.05)
strut(g, "JalurUtama", "kabel", (0.2, 3.05, 2.5), (9.8, 3.05, 2.5), 0.05, 0.05)
g = empty("03_Titik_Lampu", el)
for i, (x, z) in enumerate([(2.5, 1.25), (2.5, 3.75), (7.5, 1.25), (7.5, 3.75)], 1):
    box(g, f"Lampu{i}", "lampu", (x, 3.0, z), (0.28, 0.06, 0.28))
    strut(g, f"KabelLampu{i}", "kabel", (x, 3.05, 2.5), (x, 3.05, z), 0.03, 0.03)
g = empty("04_Jalur_Turun_StopKontak", el)
for i, (x, z, y) in enumerate([(3.4, 0.12, 1.2), (0.12, 1.5, 0.4), (0.12, 3.5, 0.4), (9.88, 2.5, 0.4), (7.0, 4.88, 0.4)], 1):
    strut(g, f"Pipa{i}", "kabel", (x, 2.9, z), (x, y, z), 0.04, 0.04)
    box(g, ("Saklar" if y > 1 else "StopKontak") + str(i), "lampu", (x, y, z), (0.1, 0.1, 0.1))

# ---------------- BANGUNAN JADI
def seg(g, n, alongx, fc, a, b, y0, y1, t):
    if b - a < 1e-4 or y1 - y0 < 1e-4: return
    c = ((a + b) / 2, (y0 + y1) / 2, fc) if alongx else (fc, (y0 + y1) / 2, (a + b) / 2)
    s = (b - a, y1 - y0, t) if alongx else (t, y1 - y0, b - a)
    box(g, n, "dinding", c, s)
def wall(parent, name, alongx, fc, f, t, th, ops):
    g = empty(name, parent); cur = f; n = 0
    for (a, b, y0, y1) in sorted(ops):
        seg(g, f"{name}_{n}", alongx, fc, cur, a, 0.15, H, th); n += 1
        seg(g, f"{name}_{n}", alongx, fc, a, b, 0.15, y0, th); n += 1
        seg(g, f"{name}_{n}", alongx, fc, a, b, y1, H, th); n += 1
        cur = b
    seg(g, f"{name}_{n}", alongx, fc, cur, t, 0.15, H, th)
def frame(parent, name, alongx, fc, a, b, y0, y1, door, wt):
    g = empty(name, parent); f = 0.05; d = wt + 0.04
    def P(n, pa, pb, py0, py1):
        c = ((pa + pb) / 2, (py0 + py1) / 2, fc) if alongx else (fc, (py0 + py1) / 2, (pa + pb) / 2)
        s = (pb - pa, py1 - py0, d) if alongx else (d, py1 - py0, pb - pa)
        box(g, n, "kusen", c, s)
    P("Kiri", a, a + f, y0, y1); P("Kanan", b - f, b, y0, y1); P("Atas", a, b, y1 - f, y1)
    if not door: P("Bawah", a, b, y0, y0 + f)
    ia, ib, iy0, iy1 = a + f, b - f, (y0 if door else y0 + f), y1 - f
    c = ((ia + ib) / 2, (iy0 + iy1) / 2, fc) if alongx else (fc, (iy0 + iy1) / 2, (ia + ib) / 2)
    s = (ib - ia, iy1 - iy0, 0.04) if alongx else (0.04, iy1 - iy0, ib - ia)
    box(g, "DaunPintu" if door else "Kaca", "pintu" if door else "kaca", c, s)
def gable(parent, name, x):
    bm = bmesh.new()
    P = ((x, H, 0), (x, H, W), (x, RIDGE, W / 2))
    bm.faces.new([bm.verts.new(U(q)) for q in P]); bm.faces.new([bm.verts.new(U(q)) for q in P[::-1]]); mesh_obj(name, bm, parent, "dinding")

g = empty("01_Lantai_Finish", bj)
box(g, "LantaiDalam", "lantai", (L / 2, 0.135, W / 2), (L, 0.03, W)); box(g, "Teras", "teras", (2.5, 0.05, -0.9), (3.5, 0.1, 1.8))
g = empty("02_Dinding_Eksterior", bj); t = 0.15
wall(g, "DindingDepan", True, 0, 0, L, t, [(2, 3, 0.15, 2.1), (6, 8, 0.9, 2.1)])
wall(g, "DindingBelakang", True, W, 0, L, t, [(2, 3.5, 0.9, 2.1), (6.5, 8, 0.9, 2.1)])
wall(g, "DindingKiri", False, 0, 0, W, t, []); wall(g, "DindingKanan", False, L, 0, W, t, [])
gable(g, "TympanonKiri", 0); gable(g, "TympanonKanan", L)
g = empty("03_Dinding_Partisi", bj); wall(g, "Partisi", False, 5, 0, W, 0.1, [(2, 3, 0.15, 2.1)])
g = empty("04_Kusen_Pintu_Jendela", bj)
frame(g, "PintuDepan", True, 0, 2, 3, 0.15, 2.1, True, t); frame(g, "JendelaDepan", True, 0, 6, 8, 0.9, 2.1, False, t)
frame(g, "JendelaBelakang1", True, W, 2, 3.5, 0.9, 2.1, False, t); frame(g, "JendelaBelakang2", True, W, 6.5, 8, 0.9, 2.1, False, t)
frame(g, "PintuDalam", False, 5, 2, 3, 0.15, 2.1, True, 0.1)
g = empty("05_Atap_Penutup", bj)
yE = H - sl * OVER; lx = L + 2 * OVER
eA, rd, eD = (L / 2, yE + 0.07, -OVER), (L / 2, RIDGE + 0.07, W / 2), (L / 2, yE + 0.07, W + OVER)
strut(g, "AtapDepan", "atap", eA, rd, lx, 0.05); strut(g, "AtapBelakang", "atap", rd, eD, lx, 0.05)
box(g, "LisplangDepan", "lisplang", (L / 2, yE - 0.04, -OVER), (lx, 0.2, 0.04))
box(g, "LisplangBelakang", "lisplang", (L / 2, yE - 0.04, W + OVER), (lx, 0.2, 0.04))
box(g, "Bubungan", "lisplang", (L / 2, RIDGE + 0.1, W / 2), (lx, 0.1, 0.2))

# ---------------- cek mandiri
meshes = [o for o in bpy.data.objects if o.type == "MESH"]
tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
xs = [v.co.x for o in meshes for v in o.data.vertices]; ys = [v.co.y for o in meshes for v in o.data.vertices]
zs = [v.co.z for o in meshes for v in o.data.vertices]
print(f"CEK mesh={len(meshes)} tris~{tris} X[{min(xs):.2f},{max(xs):.2f}] Zunity[{min(ys):.2f},{max(ys):.2f}] Yunity[{min(zs):.2f},{max(zs):.2f}]")
assert tris < 5000 and abs(min(xs) - -0.4) < 0.5 and max(xs) > 10

bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={"EMPTY", "MESH"},
                         apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                         bake_space_transform=False, global_scale=1.0, path_mode="COPY", embed_textures=False)
print("EXPORT", out)
