// GenerateSampleBuilding.cs: menu ARCons > Buat Prefab Bangunan 10x5m
// Membuat prefab bangunan 10 x 5 m (1 unit = 1 m, A = (0,0,0), +X = A->B, +Z = A->D, +Y = tinggi)
// dengan hierarki Struktur / Kelistrikan / BangunanJadi persis yang dibaca AppUI.cs, lalu memasangnya ke AppUI.buildingModelPrefab.
// Ini model CONTOH untuk uji alur, bukan gambar kerja.

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GenerateSampleBuilding
{
    const string Dir = "Assets/ARCons/Prefabs";
    const string MatDir = "Assets/ARCons/Materials";
    const float L = 10f, W = 5f, H = 3.2f, Ridge = 4.8f, Over = 0.5f;

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    [MenuItem("ARCons/Buat Prefab Bangunan 10x5m")]
    public static void Build()
    {
        Directory.CreateDirectory(Dir); Directory.CreateDirectory(MatDir); Directory.CreateDirectory(Dir + "/Meshes");
        AssetDatabase.Refresh();
        mats.Clear();

        var root = new GameObject("BangunanARCons_10x5m");
        var st = Child(root, "Struktur");
        var el = Child(root, "Kelistrikan");
        var bj = Child(root, "BangunanJadi");

        BuildStruktur(st);
        BuildListrik(el);
        BuildJadi(bj);

        string path = Dir + "/BangunanARCons_10x5m.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);

        // cek mandiri: jumlah segitiga & ukuran
        int tris = 0; var b = new Bounds(Vector3.zero, Vector3.zero); bool first = true;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
        {
            tris += mf.sharedMesh.triangles.Length / 3;
            var rb = mf.GetComponent<Renderer>().bounds;
            if (first) { b = rb; first = false; } else b.Encapsulate(rb);
        }
        Object.DestroyImmediate(root);
        Debug.Log($"[ARCons] Prefab dibuat: {path} | {tris} segitiga | bounds min {b.min} max {b.max}");
        if (tris > 5000) Debug.LogWarning("[ARCons] Segitiga > 5000, kurangi detail.");

        var ui = Object.FindFirstObjectByType<AppUI>(FindObjectsInactive.Include);
        if (ui != null)
        {
            ui.buildingModelPrefab = prefab;
            EditorUtility.SetDirty(ui);
            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[ARCons] AppUI.buildingModelPrefab terpasang & scene disimpan.");
        }
        else Debug.LogWarning("[ARCons] AppUI tidak ditemukan di scene. Buka SampleScene lalu jalankan ulang menu, atau seret prefab ke field Building Model Prefab.");
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------ STRUKTUR
    static void BuildStruktur(GameObject st)
    {
        var pts = new[] { (0f, 0f), (5f, 0f), (10f, 0f), (10f, 5f), (5f, 5f), (0f, 5f) };

        var g1 = Child(st, "01_Pondasi_Sloof");
        int i = 0;
        foreach (var p in pts) Box(g1, $"Tapak{++i}", "foot", new Vector3(p.Item1, -0.45f, p.Item2), new Vector3(0.8f, 0.3f, 0.8f));
        Beam(g1, "SloofA-B", "sloof", 0, 0, L, 0, -0.15f, 0.2f, 0.3f);
        Beam(g1, "SloofD-C", "sloof", 0, W, L, W, -0.15f, 0.2f, 0.3f);
        Beam(g1, "SloofA-D", "sloof", 0, 0, 0, W, -0.15f, 0.2f, 0.3f);
        Beam(g1, "SloofB-C", "sloof", L, 0, L, W, -0.15f, 0.2f, 0.3f);
        Beam(g1, "SloofTengah", "sloof", 5, 0, 5, W, -0.15f, 0.2f, 0.3f);

        var g2 = Child(st, "02_Pelat_Lantai");
        Box(g2, "Pelat", "slab", new Vector3(L / 2, 0.06f, W / 2), new Vector3(L, 0.12f, W));

        var g3 = Child(st, "03_Kolom_Utama");
        i = 0;
        foreach (var p in pts) Box(g3, $"K{++i}", "kolom", new Vector3(p.Item1, H / 2, p.Item2), new Vector3(0.3f, H, 0.3f));

        var g4 = Child(st, "04_Balok_RingBalk");
        float by = H - 0.15f;
        Beam(g4, "RingA-B", "balok", 0, 0, L, 0, by, 0.2f, 0.3f);
        Beam(g4, "RingD-C", "balok", 0, W, L, W, by, 0.2f, 0.3f);
        Beam(g4, "RingA-D", "balok", 0, 0, 0, W, by, 0.2f, 0.3f);
        Beam(g4, "RingB-C", "balok", L, 0, L, W, by, 0.2f, 0.3f);
        Beam(g4, "BalokMelintang", "balok", 5, 0, 5, W, by, 0.2f, 0.3f);

        var g5 = Child(st, "05_Rangka_Atap");
        foreach (float x in new[] { 0f, 5f, 10f })
        {
            var a = new Vector3(x, H, 0); var m = new Vector3(x, Ridge, W / 2); var d = new Vector3(x, H, W);
            Strut(g5, $"KudaKuda{x}_R1", "rangka", a, m, 0.08f, 0.12f);
            Strut(g5, $"KudaKuda{x}_R2", "rangka", m, d, 0.08f, 0.12f);
            Strut(g5, $"KudaKuda{x}_Tarik", "rangka", a, d, 0.08f, 0.1f);
            Strut(g5, $"KudaKuda{x}_Tiang", "rangka", new Vector3(x, H, W / 2), m, 0.07f, 0.07f);
        }
        Strut(g5, "Bubungan", "rangka", new Vector3(0, Ridge, W / 2), new Vector3(L, Ridge, W / 2), 0.1f, 0.1f);
        float s = (Ridge - H) / (W / 2);
        foreach (float z in new[] { 1.25f, 3.75f })
        {
            float y = H + s * Mathf.Min(z, W - z) + 0.04f;
            Strut(g5, $"Gording{z}", "rangka", new Vector3(0, y, z), new Vector3(L, y, z), 0.08f, 0.08f);
        }
    }

    // ------------------------------------------------------------ KELISTRIKAN
    static void BuildListrik(GameObject el)
    {
        var g1 = Child(el, "01_Panel_MCB");
        Box(g1, "PanelMCB", "panel", new Vector3(0.2f, 1.5f, 4.3f), new Vector3(0.12f, 0.45f, 0.32f));

        var g2 = Child(el, "02_Jalur_Kabel_Utama");
        Strut(g2, "RiserPanel", "kabel", new Vector3(0.2f, 1.72f, 4.3f), new Vector3(0.2f, 3.05f, 4.3f), 0.05f, 0.05f);
        Strut(g2, "CabangZ", "kabel", new Vector3(0.2f, 3.05f, 4.3f), new Vector3(0.2f, 3.05f, 2.5f), 0.05f, 0.05f);
        Strut(g2, "JalurUtama", "kabel", new Vector3(0.2f, 3.05f, 2.5f), new Vector3(9.8f, 3.05f, 2.5f), 0.05f, 0.05f);

        var g3 = Child(el, "03_Titik_Lampu");
        int i = 0;
        foreach (var p in new[] { (2.5f, 1.25f), (2.5f, 3.75f), (7.5f, 1.25f), (7.5f, 3.75f) })
        {
            Box(g3, $"Lampu{++i}", "lampu", new Vector3(p.Item1, 3.0f, p.Item2), new Vector3(0.28f, 0.06f, 0.28f));
            Strut(g3, $"KabelLampu{i}", "kabel", new Vector3(p.Item1, 3.05f, 2.5f), new Vector3(p.Item1, 3.05f, p.Item2), 0.03f, 0.03f);
        }

        var g4 = Child(el, "04_Jalur_Turun_StopKontak");
        // (x, z, y perangkat, saklar?)
        var dev = new[] { (3.4f, 0.12f, 1.2f), (0.12f, 1.5f, 0.4f), (0.12f, 3.5f, 0.4f), (9.88f, 2.5f, 0.4f), (7.0f, 4.88f, 0.4f) };
        i = 0;
        foreach (var d in dev)
        {
            i++;
            Strut(g4, $"Pipa{i}", "kabel", new Vector3(d.Item1, 2.9f, d.Item2), new Vector3(d.Item1, d.Item3, d.Item2), 0.04f, 0.04f);
            Box(g4, (d.Item3 > 1f ? "Saklar" : "StopKontak") + i, "lampu", new Vector3(d.Item1, d.Item3, d.Item2), new Vector3(0.1f, 0.1f, 0.1f));
        }
    }

    // ------------------------------------------------------------ BANGUNAN JADI
    static void BuildJadi(GameObject bj)
    {
        var g1 = Child(bj, "01_Lantai_Finish");
        Box(g1, "LantaiDalam", "lantai", new Vector3(L / 2, 0.135f, W / 2), new Vector3(L, 0.03f, W));
        Box(g1, "Teras", "teras", new Vector3(2.5f, 0.05f, -0.9f), new Vector3(3.5f, 0.1f, 1.8f));

        var g2 = Child(bj, "02_Dinding_Eksterior");
        float t = 0.15f;
        Wall(g2, "DindingDepan", true, 0, 0, L, t, new[] { (2f, 3f, 0.15f, 2.1f), (6f, 8f, 0.9f, 2.1f) });
        Wall(g2, "DindingBelakang", true, W, 0, L, t, new[] { (2f, 3.5f, 0.9f, 2.1f), (6.5f, 8f, 0.9f, 2.1f) });
        Wall(g2, "DindingKiri", false, 0, 0, W, t, new (float, float, float, float)[0]);
        Wall(g2, "DindingKanan", false, L, 0, W, t, new (float, float, float, float)[0]);
        Gable(g2, "TympanonKiri", 0f);
        Gable(g2, "TympanonKanan", L);

        var g3 = Child(bj, "03_Dinding_Partisi");
        Wall(g3, "Partisi", false, 5f, 0, W, 0.1f, new[] { (2f, 3f, 0.15f, 2.1f) });

        var g4 = Child(bj, "04_Kusen_Pintu_Jendela");
        Frame(g4, "PintuDepan", true, 0, 2f, 3f, 0.15f, 2.1f, true, t);
        Frame(g4, "JendelaDepan", true, 0, 6f, 8f, 0.9f, 2.1f, false, t);
        Frame(g4, "JendelaBelakang1", true, W, 2f, 3.5f, 0.9f, 2.1f, false, t);
        Frame(g4, "JendelaBelakang2", true, W, 6.5f, 8f, 0.9f, 2.1f, false, t);
        Frame(g4, "PintuDalam", false, 5f, 2f, 3f, 0.15f, 2.1f, true, 0.1f);

        var g5 = Child(bj, "05_Atap_Penutup");
        float slope = (Ridge - H) / (W / 2);
        float yEave = H - slope * Over;
        float lenX = L + 2 * Over;
        var eaveA = new Vector3(L / 2, yEave + 0.07f, -Over); var rid = new Vector3(L / 2, Ridge + 0.07f, W / 2);
        var eaveD = new Vector3(L / 2, yEave + 0.07f, W + Over);
        Slab(g5, "PenutupAtapDepan", "atap", eaveA, rid, lenX, 0.05f);
        Slab(g5, "PenutupAtapBelakang", "atap", rid, eaveD, lenX, 0.05f);
        Box(g5, "LisplangDepan", "lisplang", new Vector3(L / 2, yEave - 0.04f, -Over), new Vector3(lenX, 0.2f, 0.04f));
        Box(g5, "LisplangBelakang", "lisplang", new Vector3(L / 2, yEave - 0.04f, W + Over), new Vector3(lenX, 0.2f, 0.04f));
        Box(g5, "Bubungan", "lisplang", new Vector3(L / 2, Ridge + 0.1f, W / 2), new Vector3(lenX, 0.1f, 0.2f));
    }

    // dinding sepanjang X (alongX) atau Z, pusat di garis 'fixed', dengan bukaan (a, b, y0, y1)
    static void Wall(GameObject parent, string name, bool alongX, float fixedC, float from, float to, float thick, (float a, float b, float y0, float y1)[] ops)
    {
        var g = Child(parent, name);
        float y0w = 0.15f, y1w = H;
        float cur = from; int n = 0;
        var sorted = new List<(float a, float b, float y0, float y1)>(ops);
        sorted.Sort((p, q) => p.a.CompareTo(q.a));
        foreach (var o in sorted)
        {
            if (o.a > cur) Seg(g, name + "_" + ++n, alongX, fixedC, cur, o.a, y0w, y1w, thick);
            if (o.y0 > y0w) Seg(g, name + "_" + ++n, alongX, fixedC, o.a, o.b, y0w, o.y0, thick);
            if (o.y1 < y1w) Seg(g, name + "_" + ++n, alongX, fixedC, o.a, o.b, o.y1, y1w, thick);
            cur = o.b;
        }
        if (cur < to) Seg(g, name + "_" + ++n, alongX, fixedC, cur, to, y0w, y1w, thick);
    }

    static void Seg(GameObject g, string name, bool alongX, float fixedC, float a, float b, float y0, float y1, float thick)
    {
        var c = alongX ? new Vector3((a + b) / 2, (y0 + y1) / 2, fixedC) : new Vector3(fixedC, (y0 + y1) / 2, (a + b) / 2);
        var s = alongX ? new Vector3(b - a, y1 - y0, thick) : new Vector3(thick, y1 - y0, b - a);
        Box(g, name, "dinding", c, s);
    }

    static void Frame(GameObject parent, string name, bool alongX, float fixedC, float a, float b, float y0, float y1, bool door, float wallT)
    {
        var g = Child(parent, name);
        float f = 0.05f, d = wallT + 0.04f;
        void P(string n, float pa, float pb, float py0, float py1)
        {
            var c = alongX ? new Vector3((pa + pb) / 2, (py0 + py1) / 2, fixedC) : new Vector3(fixedC, (py0 + py1) / 2, (pa + pb) / 2);
            var s = alongX ? new Vector3(pb - pa, py1 - py0, d) : new Vector3(d, py1 - py0, pb - pa);
            Box(g, n, "kusen", c, s);
        }
        P("Kiri", a, a + f, y0, y1); P("Kanan", b - f, b, y0, y1); P("Atas", a, b, y1 - f, y1);
        if (!door) P("Bawah", a, b, y0, y0 + f);
        float ia = a + f, ib = b - f, iy0 = door ? y0 : y0 + f, iy1 = y1 - f;
        var cc = alongX ? new Vector3((ia + ib) / 2, (iy0 + iy1) / 2, fixedC) : new Vector3(fixedC, (iy0 + iy1) / 2, (ia + ib) / 2);
        var ss = alongX ? new Vector3(ib - ia, iy1 - iy0, 0.04f) : new Vector3(0.04f, iy1 - iy0, ib - ia);
        Box(g, door ? "DaunPintu" : "Kaca", door ? "pintu" : "kaca", cc, ss);
    }

    static void Gable(GameObject parent, string name, float x)
    {
        var mesh = new Mesh { name = name };
        var v = new[] { new Vector3(x, H, 0), new Vector3(x, H, W), new Vector3(x, Ridge, W / 2) };
        mesh.vertices = new[] { v[0], v[1], v[2], v[0], v[1], v[2] };
        mesh.triangles = new[] { 0, 2, 1, 3, 4, 5 };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, $"{Dir}/Meshes/{name}.asset");
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = Mat("dinding");
    }

    // ------------------------------------------------------------ helper geometri
    static GameObject Child(GameObject parent, string name)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent.transform, false);
        return g;
    }

    static GameObject Box(GameObject parent, string name, string mat, Vector3 center, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>()); // tanpa collider (ringan untuk AR)
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = center;
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = Mat(mat);
        return go;
    }

    // balok horizontal sepanjang garis (x0,z0)->(x1,z1); top = pusat y
    static void Beam(GameObject parent, string name, string mat, float x0, float z0, float x1, float z1, float yc, float w, float h)
    {
        bool alongX = Mathf.Approximately(z0, z1);
        var c = new Vector3((x0 + x1) / 2, yc, (z0 + z1) / 2);
        var s = alongX ? new Vector3(Mathf.Abs(x1 - x0) + w, h, w) : new Vector3(w, h, Mathf.Abs(z1 - z0) + w);
        Box(parent, name, mat, c, s);
    }

    // batang miring/lurus antara dua titik
    static void Strut(GameObject parent, string name, string mat, Vector3 p0, Vector3 p1, float w, float h)
    {
        var go = Box(parent, name, mat, (p0 + p1) / 2, new Vector3(w, h, Vector3.Distance(p0, p1)));
        go.transform.localRotation = Quaternion.LookRotation((p1 - p0).normalized, Mathf.Abs(Vector3.Dot((p1 - p0).normalized, Vector3.up)) > 0.99f ? Vector3.right : Vector3.up);
    }

    // pelat miring dengan lebar sepanjang X
    static void Slab(GameObject parent, string name, string mat, Vector3 p0, Vector3 p1, float widthX, float thick)
    {
        var go = Box(parent, name, mat, (p0 + p1) / 2, new Vector3(widthX, thick, Vector3.Distance(p0, p1)));
        go.transform.localRotation = Quaternion.LookRotation((p1 - p0).normalized, Vector3.up);
    }

    // ------------------------------------------------------------ material URP Lit
    static Material Mat(string key)
    {
        if (mats.TryGetValue(key, out var m)) return m;
        string hex; bool glass = false;
        switch (key)
        {
            case "foot": hex = "#3F6FC4"; break;
            case "sloof": hex = "#4A80DA"; break;
            case "slab": hex = "#7FAEFF"; break;
            case "kolom": hex = "#5B9BFF"; break;
            case "balok": hex = "#8CB9FF"; break;
            case "rangka": hex = "#A9CBFF"; break;
            case "panel": hex = "#F05A30"; break;
            case "kabel": case "lampu": hex = "#F5D042"; break;
            case "lantai": hex = "#D8D2C6"; break;
            case "teras": hex = "#C9C3B8"; break;
            case "dinding": hex = "#E8DFD1"; break;
            case "kusen": hex = "#8A6A4D"; break;
            case "pintu": hex = "#5C4330"; break;
            case "kaca": hex = "#9CCBFF"; glass = true; break;
            case "atap": hex = "#A8442A"; break;
            case "lisplang": hex = "#7E3320"; break;
            default: hex = "#FFFFFF"; break;
        }
        ColorUtility.TryParseHtmlString(hex, out var col);
        string path = $"{MatDir}/Bld_{key}.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        if (glass) { col.a = 0.35f; SetTransparent(m); }
        m.SetColor("_BaseColor", col);
        m.SetFloat("_Smoothness", glass ? 0.8f : 0.15f);
        EditorUtility.SetDirty(m);
        mats[key] = m;
        return m;
    }

    static void SetTransparent(Material m)
    {
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }
}
