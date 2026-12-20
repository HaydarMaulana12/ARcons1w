// ArConsData.cs  —  ARCons: model data project, penyimpanan lokal, dan rumus (kalibrasi, akurasi, ekspor)
// Tujuan file : Assets/Scripts/ArConsData.cs
// Unity 6 (6000.0.x). Tidak butuh package tambahan.
//
// Catatan:
// - Untuk sekarang data project disimpan sebagai JSON di HP (Application.persistentDataPath/projects).
//   Sinkron ke server (Firebase/Supabase) menyusul; cukup ganti isi ProjectStore tanpa mengubah UI.
// - Semua koordinat dalam METER, sistem koordinat lokasi: titik A = (0,0), X arah A->B, Y arah A->D.
// - Semua galat dalam MILIMETER. Rumus sama dengan workbook Pengujian_Akurasi_AR:
//   dX = X ukur - X rencana; D = sqrt(dX^2 + dY^2); n, rata-rata, SD, maks, RMSE; PASS bila maks <= Ta.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

[Serializable]
public class PointDef
{
    public string id = "A";
    public float x, y, h;      // meter
}

[Serializable]
public class MarkerDef
{
    public string id = "M01";  // harus sama dengan nama gambar di Reference Image Library
    public float x, y, h;      // koordinat PUSAT marker, meter
}

[Serializable]
public class PairCheck
{
    public string a, b;        // id marker
    public bool measured;      // sudah diukur dengan meteran?
    public float measuredM;    // jarak horizontal hasil ukur, meter
}

[Serializable]
public class AsBuiltRow
{
    public string pointId;
    public bool filled;        // sudah diisi hasil ukur?
    public float xM, yM;       // posisi hasil ukur, meter
}

[Serializable]
public class ArConsProject
{
    public string id;
    public string name = "Project baru";
    public string createdAt;
    public string updatedAt;

    public float toleranceMm = 10f;        // Ta. CONTOH awal, wajib diganti sesuai standar yang dipakai
    public string toleranceSource = "";    // dasar standar Ta, wajib diisi sebelum publish
    public float offsetM = 1.5f;           // jarak marker di luar sudut bangunan (1-2 m)
    public bool isExample;                 // true jika diisi lewat tombol "Isi CONTOH"

    public List<PointDef> points = new List<PointDef>();
    public List<MarkerDef> markers = new List<MarkerDef>();
    public List<PairCheck> pairs = new List<PairCheck>();
    public bool calibrated;
    public bool published;
    public List<AsBuiltRow> asBuilt = new List<AsBuiltRow>();

    // Tahap workflow saat ini (tidak disimpan; dihitung dari isi data)
    public string StageLabel
    {
        get
        {
            if (points.Count < 3) return "1 Desain";
            if (markers.Count < 2) return "2 Titik";
            if (!calibrated) return "3 Kalibrasi";
            if (!published) return "3 Kalibrasi: kunci & publish";
            return "4–5 Viewer & Verifikasi";
        }
    }

    public void Touch() => updatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}

// ============================================================================ penyimpanan
public static class ProjectStore
{
    static string Dir => Path.Combine(Application.persistentDataPath, "projects");

    public static List<ArConsProject> LoadAll()
    {
        var list = new List<ArConsProject>();
        if (!Directory.Exists(Dir)) return list;
        foreach (var f in Directory.GetFiles(Dir, "*.json"))
        {
            try
            {
                var p = JsonUtility.FromJson<ArConsProject>(File.ReadAllText(f));
                if (p != null && !string.IsNullOrEmpty(p.id)) list.Add(p);
            }
            catch (Exception e) { Debug.LogWarning($"[ARCons] Gagal membaca {f}: {e.Message}"); }
        }
        return list.OrderByDescending(p => p.updatedAt).ToList();
    }

    public static ArConsProject CreateNew()
    {
        var p = new ArConsProject
        {
            id = Guid.NewGuid().ToString("N").Substring(0, 10),
            createdAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
        };
        p.Touch();
        return p;
    }

    public static void Save(ArConsProject p)
    {
        if (p == null) return;
        Directory.CreateDirectory(Dir);
        p.Touch();
        File.WriteAllText(Path.Combine(Dir, p.id + ".json"), JsonUtility.ToJson(p, true));
    }

    public static void Delete(ArConsProject p)
    {
        if (p == null) return;
        string f = Path.Combine(Dir, p.id + ".json");
        if (File.Exists(f)) File.Delete(f);
    }
}

// ============================================================================ geometri & rumus
public static class ArConsGeo
{
    // Contoh data uji lapangan Tahap B: persegi panjang 10 x 5 m (A-B = 10 m, A-D = 5 m). Ini CONTOH, bukan hasil.
    public static List<PointDef> ExampleRectangle() => new List<PointDef>
    {
        new PointDef { id = "A", x = 0f,  y = 0f },
        new PointDef { id = "B", x = 10f, y = 0f },
        new PointDef { id = "C", x = 10f, y = 5f },
        new PointDef { id = "D", x = 0f,  y = 5f },
    };

    // Posisi marker di luar setiap sudut, berjarak 'offset' tegak lurus dari kedua sisi yang bertemu di sudut itu
    // (seperti bouwplank). Untuk persegi panjang hasilnya sudut digeser (-offset, -offset) dst.
    public static List<MarkerDef> OffsetMarkers(List<PointDef> poly, float offset)
    {
        var res = new List<MarkerDef>();
        int n = poly.Count;
        if (n < 3) return res;

        // arah putaran poligon (luas bertanda): > 0 berarti berlawanan jarum jam
        float area2 = 0f;
        for (int i = 0; i < n; i++)
        {
            var p = poly[i]; var q = poly[(i + 1) % n];
            area2 += p.x * q.y - q.x * p.y;
        }
        bool ccw = area2 > 0f;

        for (int i = 0; i < n; i++)
        {
            Vector2 prev = V(poly[(i - 1 + n) % n]), cur = V(poly[i]), next = V(poly[(i + 1) % n]);
            Vector2 e1 = cur - prev, e2 = next - cur;
            if (e1.sqrMagnitude < 1e-8f || e2.sqrMagnitude < 1e-8f) continue; // titik dobel, lewati
            Vector2 n1 = Out(e1.normalized, ccw), n2 = Out(e2.normalized, ccw);
            float denom = Mathf.Max(0.1f, 1f + Vector2.Dot(n1, n2)); // batasi sudut sangat lancip
            Vector2 m = cur + offset * (n1 + n2) / denom;
            res.Add(new MarkerDef { id = $"M{res.Count + 1:00}", x = Round(m.x), y = Round(m.y), h = poly[i].h });
        }
        return res;
    }

    static Vector2 V(PointDef p) => new Vector2(p.x, p.y);
    static Vector2 Out(Vector2 d, bool ccw) => ccw ? new Vector2(d.y, -d.x) : new Vector2(-d.y, d.x);
    static float Round(float v) => Mathf.Round(v * 1000f) / 1000f;  // pembulatan ke mm

    // Semua pasangan marker (4 marker = 6 pasangan: 4 sisi + 2 diagonal). Hasil ukur lama dipertahankan.
    public static List<PairCheck> BuildPairs(List<MarkerDef> m, List<PairCheck> old)
    {
        var res = new List<PairCheck>();
        for (int i = 0; i < m.Count; i++)
            for (int j = i + 1; j < m.Count; j++)
            {
                var prev = old?.FirstOrDefault(o => (o.a == m[i].id && o.b == m[j].id) || (o.a == m[j].id && o.b == m[i].id));
                res.Add(prev != null
                    ? new PairCheck { a = m[i].id, b = m[j].id, measured = prev.measured, measuredM = prev.measuredM }
                    : new PairCheck { a = m[i].id, b = m[j].id });
            }
        return res;
    }

    // Jarak horizontal desain antar-marker (meter), dihitung dalam double
    public static double DesignDistanceD(ArConsProject p, PairCheck c)
    {
        var a = p.markers.FirstOrDefault(m => m.id == c.a);
        var b = p.markers.FirstOrDefault(m => m.id == c.b);
        if (a == null || b == null) return double.NaN;
        double dx = (double)b.x - (double)a.x, dy = (double)b.y - (double)a.y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    public static float DesignDistance(ArConsProject p, PairCheck c) => (float)DesignDistanceD(p, c);

    // Selisih ukur - desain (mm); NaN bila belum diukur. UI menampilkan Desain 4 desimal (0,1 mm) agar cocok dengan selisih ini
    public static float PairErrorMm(ArConsProject p, PairCheck c)
        => c.measured ? (float)(((double)c.measuredM - DesignDistanceD(p, c)) * 1000.0) : float.NaN;
}

// ============================================================================ statistik akurasi (verifikasi / uji)
public class AccuracyRow
{
    public PointDef design;
    public AsBuiltRow meas;
    public float dxMm, dyMm, dMm;  // NaN bila belum diukur
}

public class AccuracyStats
{
    public List<AccuracyRow> rows = new List<AccuracyRow>();
    public int n;
    public float meanMm = float.NaN, sdMm = float.NaN, maxMm = float.NaN, rmseMm = float.NaN;
    public float taMm;
    public bool Pass => n > 0 && maxMm <= taMm;

    public static AccuracyStats Compute(ArConsProject p)
    {
        var s = new AccuracyStats { taMm = p.toleranceMm };
        var ds = new List<float>();
        foreach (var pt in p.points)
        {
            var m = p.asBuilt.FirstOrDefault(r => r.pointId == pt.id);
            var row = new AccuracyRow { design = pt, meas = m, dxMm = float.NaN, dyMm = float.NaN, dMm = float.NaN };
            if (m != null && m.filled)
            {
                row.dxMm = (m.xM - pt.x) * 1000f;
                row.dyMm = (m.yM - pt.y) * 1000f;
                row.dMm = Mathf.Sqrt(row.dxMm * row.dxMm + row.dyMm * row.dyMm);
                ds.Add(row.dMm);
            }
            s.rows.Add(row);
        }

        s.n = ds.Count;
        if (s.n > 0)
        {
            s.meanMm = ds.Average();
            s.maxMm = ds.Max();
            s.rmseMm = Mathf.Sqrt(ds.Sum(d => d * d) / s.n);
            if (s.n > 1)
            {
                float mean = s.meanMm;
                s.sdMm = Mathf.Sqrt(ds.Sum(d => (d - mean) * (d - mean)) / (s.n - 1)); // SD sampel (n-1)
            }
        }
        return s;
    }
}

// ============================================================================ ekspor CSV
public static class CsvExport
{
    // true  = format Excel Indonesia (pemisah ';', desimal ',')
    // false = format internasional (pemisah ',', desimal '.')
    public static bool IndonesianExcel = true;

    // Folder tujuan CSV:
    //  - Di Unity Editor : <folder project Unity>/04_Pengujian  (sesuai struktur folder project)
    //  - Windows build   : folder Downloads
    //  - HP (Android/iOS): Application.persistentDataPath/exports (nanti diganti tombol Bagikan/Share)
    public static string ExportDir
    {
        get
        {
#if UNITY_EDITOR
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "04_Pengujian"));
#elif UNITY_STANDALONE_WIN
            return Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE") ?? "", "Downloads");
#else
            return Path.Combine(Application.persistentDataPath, "exports");
#endif
        }
    }

    // Bangun isi CSV verifikasi (dipakai baik untuk simpan file maupun salin ke clipboard di HP)
    public static string BuildVerificationCsv(ArConsProject p, AccuracyStats s)
    {
        string sep = IndonesianExcel ? ";" : ",";
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(sep, "titik", "X_rencana_m", "Y_rencana_m", "X_ukur_m", "Y_ukur_m", "dX_mm", "dY_mm", "D_mm", "status", "data_contoh"));
        foreach (var r in s.rows)
        {
            bool has = r.meas != null && r.meas.filled;
            sb.AppendLine(string.Join(sep,
                r.design.id, N(r.design.x, 3), N(r.design.y, 3),
                has ? N(r.meas.xM, 3) : "", has ? N(r.meas.yM, 3) : "",
                has ? N(r.dxMm, 1) : "", has ? N(r.dyMm, 1) : "", has ? N(r.dMm, 1) : "",
                has ? (r.dMm <= s.taMm ? "OK" : "LEWAT Ta") : "belum diukur", p.isExample ? "ya" : "tidak"));
        }
        sb.AppendLine();
        sb.AppendLine(string.Join(sep, "n", s.n.ToString(CultureInfo.InvariantCulture)));
        sb.AppendLine(string.Join(sep, "rata_rata_mm", N(s.meanMm, 1)));
        sb.AppendLine(string.Join(sep, "SD_mm", N(s.sdMm, 1)));
        sb.AppendLine(string.Join(sep, "maks_mm", N(s.maxMm, 1)));
        sb.AppendLine(string.Join(sep, "RMSE_mm", N(s.rmseMm, 1)));
        sb.AppendLine(string.Join(sep, "Ta_mm", N(s.taMm, 1)));
        sb.AppendLine(string.Join(sep, "sumber_Ta", Quote(p.toleranceSource)));
        sb.AppendLine(string.Join(sep, "status", s.n == 0 ? "belum ada data" : s.Pass ? "PASS" : "FAIL"));
        sb.AppendLine(string.Join(sep, "data_contoh", p.isExample ? "ya" : "tidak"));
        return sb.ToString();
    }

    // Nama file mengikuti format project: [Tahap]_[Isi]_v[nomor]_[YYYYMMDD].csv
    public static string ExportVerification(ArConsProject p, AccuracyStats s)
    {
        string dir = ExportDir;
        Directory.CreateDirectory(dir);
        string date = DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        string safe = new string(p.name.Where(char.IsLetterOrDigit).ToArray());
        if (string.IsNullOrEmpty(safe)) safe = "Project";

        string path; int v = 1;
        do { path = Path.Combine(dir, $"04_Verifikasi{safe}_v{v}_{date}.csv"); v++; } while (File.Exists(path));

        File.WriteAllText(path, BuildVerificationCsv(p, s), new UTF8Encoding(true)); // BOM agar Excel membaca UTF-8
        return path;
    }

    static string N(float v, int dec)
    {
        if (float.IsNaN(v) || float.IsInfinity(v)) return "";
        string s = v.ToString("F" + dec, CultureInfo.InvariantCulture);
        return IndonesianExcel ? s.Replace('.', ',') : s;
    }

    static string Quote(string s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
}
