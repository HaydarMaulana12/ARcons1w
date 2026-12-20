// SiteLocalizer.cs  —  ARCons, Milestone 1: AR presisi yang terkunci (tidak ikut goyang)
// Tujuan file : Assets/Scripts/SiteLocalizer.cs
// Unity 6 (6000.0.x) + AR Foundation 6.x + ARCore XR Plugin 6.x
//
// Perubahan v2 (integrasi dengan AppUI.cs):
// - Configure(markers, points): ganti data project saat aplikasi berjalan (dipanggil layar Viewer AR).
// - drawIMGUI: matikan UI debug bawaan bila UI dipegang AppUI.
// - Properti status publik (IsLocked, LockNote, MarkerSummary, dst.) untuk ditampilkan AppUI.
// - Garis desain dibuat di bawah objek "DesignGeometry" agar bisa dibangun ulang.
// Logika penguncian dan rumus TIDAK berubah dari versi sebelumnya.
//
// Prinsip kerja:
// 1. Marker (image target) HANYA dipakai untuk menemukan posisi lokasi. Konten tidak ditempel ke marker,
//    karena pose marker per frame selalu bergetar beberapa mm.
// 2. Selama marker terlihat stabil, posisi pusatnya dikumpulkan (puluhan sampel), sampel buruk dibuang
//    (terlalu jauh, sudut terlalu miring), lalu dirata-rata.
// 3. Dari >= 2 marker yang koordinat desainnya diketahui, dihitung transformasi lokasi -> dunia
//    (least squares 2D, rotasi hanya terhadap sumbu vertikal karena arah gravitasi sudah diketahui ARCore).
// 4. Hasilnya dipasang ke ARAnchor. Anchor dijaga oleh SLAM ARCore, jadi konten tetap diam saat kamera
//    digerakkan kanan-kiri, walaupun marker sudah tidak terlihat.
// 5. Setelah terkunci, setiap marker yang terlihat lagi dipakai untuk MENGUKUR drift (posisi seharusnya vs
//    posisi terukur), ditampilkan sebagai indikator akurasi. Konten tidak digeser diam-diam; kunci ulang manual.
//
// Konvensi koordinat lokasi (sama dengan rencana titik di aplikasi):
//   X lokasi = arah A -> B (meter), Y lokasi = arah A -> D (meter), H = tinggi (meter, 0 = permukaan marker).
//   Di Unity (lokal terhadap SiteContent): x = X, y = H, z = Y.

using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class SiteLocalizer : MonoBehaviour
{
    [Serializable]
    public class SiteMarker
    {
        [Tooltip("Nama gambar persis seperti di Reference Image Library, mis. M01")]
        public string imageName = "M01";
        [Tooltip("Koordinat PUSAT marker di lokasi (meter): x = arah A->B, y = arah A->D")]
        public Vector2 sitePosition;
        [Tooltip("Tinggi pusat marker terhadap titik nol (meter). Marker di tanah = 0")]
        public float height = 0f;
        [Tooltip("Hanya dipakai bila cuma 1 marker: arah sisi ATAS gambar marker, derajat dari sumbu +Y lokasi (searah jarum jam)")]
        public float topYawDeg = 0f;
    }

    [Serializable]
    public class SitePoint
    {
        public string id = "A";
        public Vector2 sitePosition;
        public float height = 0f;
    }

    // ---------------------------------------------------------------- referensi scene
    [Header("Referensi (drag dari XR Origin)")]
    public ARTrackedImageManager imageManager;
    public ARAnchorManager anchorManager;
    public ARCameraManager cameraManager;
    [Tooltip("Kosongkan: dibuat otomatis. Semua konten bangunan taruh sebagai child objek ini")]
    public Transform siteContent;

    // ---------------------------------------------------------------- data desain
    [Header("Data desain (contoh: bangunan 5 x 10 m, marker offset 1,5 m)")]
    public List<SiteMarker> markers = new List<SiteMarker>
    {
        new SiteMarker { imageName = "M01", sitePosition = new Vector2(-1.5f, -1.5f) },
        new SiteMarker { imageName = "M02", sitePosition = new Vector2(11.5f, -1.5f) },
        new SiteMarker { imageName = "M03", sitePosition = new Vector2(11.5f,  6.5f) },
        new SiteMarker { imageName = "M04", sitePosition = new Vector2(-1.5f,  6.5f) },
    };
    public List<SitePoint> points = new List<SitePoint>
    {
        new SitePoint { id = "A", sitePosition = new Vector2(0f, 0f) },
        new SitePoint { id = "B", sitePosition = new Vector2(10f, 0f) },
        new SitePoint { id = "C", sitePosition = new Vector2(10f, 5f) },
        new SitePoint { id = "D", sitePosition = new Vector2(0f, 5f) },
    };

    // ---------------------------------------------------------------- parameter penguncian
    [Header("Penguncian")]
    [Tooltip("Kunci otomatis begitu syarat terpenuhi")]
    public bool autoLock = true;
    [Tooltip("Jumlah marker siap minimum untuk mengunci otomatis (1 = boleh satu marker, kurang akurat)")]
    [Min(1)] public int minMarkersToLock = 2;
    [Tooltip("Jumlah sampel yang disimpan per marker")]
    [Range(10, 300)] public int sampleWindow = 60;
    [Tooltip("Sampel minimum sebelum marker dianggap siap")]
    [Range(5, 300)] public int minSamples = 30;
    [Tooltip("Sebaran (SD) posisi maksimum agar marker dianggap stabil, mm")]
    public float maxSpreadMm = 4f;
    [Tooltip("Sampel hanya diambil bila kamera sedekat ini ke marker, m")]
    public float maxCameraDistance = 3f;
    [Tooltip("Sampel ditolak bila kamera terlalu miring terhadap bidang marker, derajat (0 = tegak lurus)")]
    public float maxViewAngleDeg = 55f;
    [Tooltip("Sampel yang menyimpang lebih dari k x SD dari median dibuang saat merata-rata")]
    public float outlierK = 2.5f;

    [Header("Indikator akurasi (mm)")]
    public float goodMm = 10f;   // hijau: layak patokan
    public float warnMm = 25f;   // kuning: hanya visualisasi; lebih dari ini merah

    [Header("Tampilan")]
    public bool showDesignGeometry = true;
    public bool showDebugPanel = true;
    [Tooltip("Matikan bila UI ditangani AppUI (AppUI mematikannya otomatis)")]
    public bool drawIMGUI = true;
    [Tooltip("Material acuan URP Unlit (diisi otomatis oleh ARCons > Setup Scene agar shader tidak terbuang saat build Android)")]
    public Material designMaterialTemplate;
    public Color outlineColor = new Color(1f, 0.55f, 0.15f, 1f);
    public Color pointColor = new Color(1f, 0.9f, 0.1f, 1f);
    public Color markerColor = new Color(0.2f, 0.8f, 1f, 1f);

    // ---------------------------------------------------------------- status internal
    class MarkerState
    {
        public SiteMarker cfg;
        public ARTrackedImage image;
        public readonly List<Vector3> pos = new List<Vector3>();
        public readonly List<Vector3> fwd = new List<Vector3>();
        public Vector3 mean;
        public Vector3 meanFwd;
        public float spreadMm = float.PositiveInfinity;
        public int used;                 // sampel yang lolos outlier
        public bool Ready;
        public string reject = "";
        public float driftMm = float.NaN; // setelah terkunci
        public float lastSeen = -999f;
    }

    readonly Dictionary<string, MarkerState> states = new Dictionary<string, MarkerState>();
    ARAnchor anchor;
    bool locked, lockPending;
    float lockRmsMm = float.NaN, lockMaxMm = float.NaN;
    int lockMarkerCount;
    string lockNote = "";
    string toast = ""; float toastUntil;
    Material lineMat;
    Transform designRoot;
    bool initialized;

    // ---------------------------------------------------------------- status publik (dibaca AppUI)
    public bool IsLocked => locked;
    public bool IsLockPending => lockPending;
    public float LockRmsMm => lockRmsMm;
    public float LockMaxMm => lockMaxMm;
    public string LockNote => lockNote;
    public string CurrentToast => Time.time < toastUntil ? toast : null;
    public int MarkerCount => states.Count;
    public int ReadyMarkerCount
    {
        get { int r = 0; foreach (var s in states.Values) if (s.Ready) r++; return r; }
    }

    // Ringkasan per marker (teks dengan rich text, dipakai panel detail AppUI)
    public string MarkerSummary()
    {
        var sb = new StringBuilder();
        foreach (var s in states.Values)
        {
            string st = s.Ready ? "<color=#6BD48A>siap</color>" : string.IsNullOrEmpty(s.reject) ? "mengumpulkan" : s.reject;
            sb.Append($"<b>{s.cfg.imageName}</b>  n {s.used}/{s.pos.Count}  SD {Fmt(s.spreadMm)} mm  {st}");
            if (locked) sb.Append($"  drift {Fmt(s.driftMm)} mm");
            sb.AppendLine();
        }
        return sb.ToString().TrimEnd();
    }

    // ================================================================= siklus hidup
    void Awake()
    {
        if (imageManager == null) imageManager = FindFirstObjectByType<ARTrackedImageManager>();
        if (anchorManager == null) anchorManager = FindFirstObjectByType<ARAnchorManager>();
        if (cameraManager == null) cameraManager = FindFirstObjectByType<ARCameraManager>();

        if (siteContent == null)
            siteContent = new GameObject("SiteContent").transform;
        siteContent.gameObject.SetActive(false); // disembunyikan sampai terkunci

#if UNITY_EDITOR
        // Editor tidak punya image tracking sungguhan: provider simulasi memicu error "Could not find reference image" tiap frame.
        // Manager dimatikan di Editor saja; build HP tidak terpengaruh.
        if (imageManager != null) imageManager.enabled = false;
#endif
        if (imageManager != null)
            imageManager.trackedImagePrefab = null;                       // konten TIDAK menempel ke marker
        if (cameraManager != null) cameraManager.autoFocusRequested = true; // fokus tajam = sudut marker lebih presisi

        RebuildStates();
        if (showDesignGeometry) BuildDesignGeometry();
        initialized = true;
    }

    void OnEnable()  { if (imageManager != null) imageManager.trackablesChanged.AddListener(OnImagesChanged); }
    void OnDisable() { if (imageManager != null) imageManager.trackablesChanged.RemoveListener(OnImagesChanged); }

    // Ganti data project (marker + titik desain). Kunci lama dilepas; perlu mengunci ulang.
    public void Configure(List<SiteMarker> newMarkers, List<SitePoint> newPoints)
    {
        markers = newMarkers ?? new List<SiteMarker>();
        points = newPoints ?? new List<SitePoint>();
        if (!initialized) return;           // Awake belum jalan: data dipakai saat Awake

        ResetLock();
        RebuildStates();
        if (designRoot != null) { Destroy(designRoot.gameObject); designRoot = null; }
        if (showDesignGeometry) BuildDesignGeometry();
    }

    void RebuildStates()
    {
        states.Clear();
        foreach (var m in markers)
            if (!string.IsNullOrEmpty(m.imageName) && !states.ContainsKey(m.imageName))
                states[m.imageName] = new MarkerState { cfg = m };

        if (imageManager != null)
        {
            imageManager.requestedMaxNumberOfMovingImages = Mathf.Max(1, markers.Count);
            // ikat ulang gambar yang sudah terlacak
            foreach (var img in imageManager.trackables) Bind(img);
        }
    }

    void OnImagesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        foreach (var img in args.added) Bind(img);
        foreach (var img in args.updated) Bind(img);
        foreach (var kv in args.removed)
            foreach (var s in states.Values)
                if (s.image != null && s.image.trackableId == kv.Key) s.image = null;
    }

    void Bind(ARTrackedImage img)
    {
        if (img == null) return;
        string n = img.referenceImage.name;
        if (string.IsNullOrEmpty(n)) return;   // gambar tanpa nama (mis. dari XR Simulation / library lain): abaikan
        if (states.TryGetValue(n, out var s)) s.image = img;
    }

    void Update()
    {
        Camera cam = Camera.main;
        foreach (var s in states.Values)
        {
            Sample(s, cam);
            ComputeStats(s);
            if (locked) UpdateDrift(s);
        }

        if (!locked && !lockPending && autoLock)
        {
            int ready = 0;
            foreach (var s in states.Values) if (s.Ready) ready++;
            int need = Mathf.Min(minMarkersToLock, Mathf.Max(1, states.Count));
            if (ready >= need) TryLock();
        }
    }

    // ================================================================= pengambilan sampel
    void Sample(MarkerState s, Camera cam)
    {
        var img = s.image;
        if (img == null) { s.reject = "tidak terlihat"; return; }
        if (img.trackingState != TrackingState.Tracking) { s.reject = "tracking " + img.trackingState; return; }

        Vector3 p = img.transform.position;
        Vector3 normal = img.transform.up;      // sumbu Y gambar = normal bidang marker
        if (cam != null)
        {
            Vector3 toCam = cam.transform.position - p;
            float dist = toCam.magnitude;
            if (dist > maxCameraDistance) { s.reject = $"terlalu jauh ({dist:F1} m)"; return; }
            float ang = Vector3.Angle(normal, toCam);
            if (ang > maxViewAngleDeg) { s.reject = $"terlalu miring ({ang:F0}°)"; return; }
        }

        s.reject = "";
        s.lastSeen = Time.time;
        s.pos.Add(p);
        s.fwd.Add(img.transform.forward);       // sumbu Z gambar = arah sisi atas gambar
        while (s.pos.Count > sampleWindow) { s.pos.RemoveAt(0); s.fwd.RemoveAt(0); }
    }

    void ComputeStats(MarkerState s)
    {
        int n = s.pos.Count;
        if (n < 3) { s.Ready = false; s.spreadMm = float.PositiveInfinity; s.used = n; return; }

        // median per sumbu (tahan outlier) -> jarak tiap sampel ke median
        Vector3 med = new Vector3(Median(s.pos, 0), Median(s.pos, 1), Median(s.pos, 2));
        var d = new float[n];
        for (int i = 0; i < n; i++) d[i] = Vector3.Distance(s.pos[i], med);
        float mad = MedianOf(d) * 1.4826f + 1e-5f;   // perkiraan SD yang robust

        Vector3 sum = Vector3.zero, fsum = Vector3.zero; int used = 0;
        for (int i = 0; i < n; i++)
            if (d[i] <= outlierK * mad) { sum += s.pos[i]; fsum += s.fwd[i]; used++; }
        if (used < 3) { s.Ready = false; return; }

        s.mean = sum / used;
        s.meanFwd = fsum.normalized;
        float sq = 0f;
        for (int i = 0; i < n; i++)
            if (d[i] <= outlierK * mad) sq += (s.pos[i] - s.mean).sqrMagnitude;
        s.spreadMm = Mathf.Sqrt(sq / Mathf.Max(1, used - 1)) * 1000f;
        s.used = used;
        bool fresh = Time.time - s.lastSeen < 0.5f;
        s.Ready = fresh && used >= minSamples && s.spreadMm <= maxSpreadMm;
    }

    // ================================================================= penguncian
    public void TryLock()
    {
        var use = new List<MarkerState>();
        foreach (var s in states.Values) if (s.Ready) use.Add(s);
        if (use.Count == 0) { ShowToast("Belum ada marker yang stabil"); return; }

        if (!Solve(use, out Pose pose, out float rms, out float max, out string note))
        { ShowToast(note); return; }

        lockRmsMm = rms; lockMaxMm = max; lockMarkerCount = use.Count; lockNote = note;
        PlaceAnchor(pose);
    }

    public void Relock()
    {
        ResetLock();
        ShowToast("Kunci dilepas. Arahkan kamera ke marker.");
    }

    void ResetLock()
    {
        locked = false; lockPending = false;
        if (siteContent != null)
        {
            siteContent.SetParent(null, false);
            siteContent.gameObject.SetActive(false);
        }
        if (anchor != null) { Destroy(anchor.gameObject); anchor = null; }
        foreach (var s in states.Values) { s.pos.Clear(); s.fwd.Clear(); s.Ready = false; s.driftMm = float.NaN; }
        lockRmsMm = lockMaxMm = float.NaN; lockNote = "";
    }

    // Hitung pose SiteContent (titik nol lokasi) di dunia dari marker yang siap.
    bool Solve(List<MarkerState> use, out Pose pose, out float rmsMm, out float maxMm, out string note)
    {
        pose = default; rmsMm = maxMm = float.NaN; note = "";
        float yawDeg;
        int n = use.Count;

        if (n >= 2)
        {
            // Least squares 2D (rotasi + translasi, tanpa skala) pada bidang horizontal.
            Vector2 pc = Vector2.zero, qc = Vector2.zero;
            foreach (var s in use) { pc += s.cfg.sitePosition; qc += new Vector2(s.mean.x, s.mean.z); }
            pc /= n; qc /= n;
            double a = 0, b = 0;
            foreach (var s in use)
            {
                Vector2 dp = s.cfg.sitePosition - pc;
                Vector2 dq = new Vector2(s.mean.x, s.mean.z) - qc;
                a += dp.x * dq.x + dp.y * dq.y;
                b += dp.x * dq.y - dp.y * dq.x;
            }
            if (Math.Abs(a) + Math.Abs(b) < 1e-6) { note = "Marker terlalu berdekatan"; return false; }
            float theta = (float)Math.Atan2(b, a);   // rotasi matematis x->z
            yawDeg = -theta * Mathf.Rad2Deg;         // Euler Unity di sumbu Y berlawanan arah
            note = $"{n} marker, least squares";
        }
        else
        {
            // Satu marker: arah dari orientasi gambar (lebih sensitif terhadap error sudut).
            var s = use[0];
            Vector3 f = Vector3.ProjectOnPlane(s.meanFwd, Vector3.up);
            if (f.sqrMagnitude < 1e-6f) { note = "Orientasi marker tidak terbaca"; return false; }
            float worldTopYaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            yawDeg = worldTopYaw - s.cfg.topYawDeg;
            note = "1 marker, akurasi arah terbatas";
        }

        Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);

        // translasi: rata-rata dari semua marker (termasuk tinggi)
        Vector3 origin = Vector3.zero;
        foreach (var s in use) origin += s.mean - rot * Local(s.cfg);
        origin /= n;

        // residu: posisi marker menurut solusi vs terukur
        float sq = 0f, mx = 0f;
        foreach (var s in use)
        {
            float e = Vector3.Distance(origin + rot * Local(s.cfg), s.mean) * 1000f;
            sq += e * e; mx = Mathf.Max(mx, e);
        }
        rmsMm = n >= 2 ? Mathf.Sqrt(sq / n) : float.NaN;
        maxMm = n >= 2 ? mx : float.NaN;
        pose = new Pose(origin, rot);
        return true;
    }

    static Vector3 Local(SiteMarker m) => new Vector3(m.sitePosition.x, m.height, m.sitePosition.y);

    async void PlaceAnchor(Pose pose)
    {
        lockPending = true;
        ARAnchor a = null;

        if (anchorManager != null)
        {
            var result = await anchorManager.TryAddAnchorAsync(pose);
            if (result.status.IsSuccess()) a = result.value;
        }
        if (a == null)
        {
            // cadangan: anchor lewat komponen (tetap dikelola ARAnchorManager bila ada)
            var go = new GameObject("SiteAnchor");
            go.transform.SetPositionAndRotation(pose.position, pose.rotation);
            a = go.AddComponent<ARAnchor>();
        }
        if (this == null) return;
        if (!lockPending) { Destroy(a.gameObject); return; }   // kunci dibatalkan (Configure/Relock) saat menunggu

        if (anchor != null) Destroy(anchor.gameObject);
        anchor = a;
        anchor.gameObject.name = "SiteAnchor";
        siteContent.SetParent(anchor.transform, false);
        siteContent.localPosition = Vector3.zero;
        siteContent.localRotation = Quaternion.identity;
        siteContent.gameObject.SetActive(true);
        locked = true; lockPending = false;
        ShowToast(lockMarkerCount >= 2 ? $"Terkunci · residu RMS {lockRmsMm:F1} mm" : "Terkunci (1 marker)");
    }

    // ================================================================= pemantauan drift
    void UpdateDrift(MarkerState s)
    {
        if (Time.time - s.lastSeen > 0.5f || s.used < 10) { s.driftMm = float.NaN; return; }
        Vector3 expected = siteContent.TransformPoint(Local(s.cfg));
        s.driftMm = Vector3.Distance(expected, s.mean) * 1000f;
    }

    // Estimasi akurasi saat ini: drift terbesar dari marker yang sedang terlihat,
    // atau residu saat mengunci bila tidak ada marker yang terlihat.
    public float CurrentAccuracyMm(out bool fromLive)
    {
        float worst = float.NaN; fromLive = false;
        foreach (var s in states.Values)
            if (!float.IsNaN(s.driftMm)) { worst = float.IsNaN(worst) ? s.driftMm : Mathf.Max(worst, s.driftMm); fromLive = true; }
        if (float.IsNaN(worst)) worst = lockMaxMm;
        return worst;
    }

    // ================================================================= geometri desain (garis bantu)
    void BuildDesignGeometry()
    {
        if (lineMat == null) lineMat = MakeMaterial(outlineColor);
        designRoot = new GameObject("DesignGeometry").transform;
        designRoot.SetParent(siteContent, false);

        if (points.Count >= 2)
        {
            var go = new GameObject("Outline");
            go.transform.SetParent(designRoot, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false; lr.loop = true;
            lr.widthMultiplier = 0.015f;
            if (lineMat != null) lr.material = lineMat;
            lr.startColor = lr.endColor = outlineColor;
            lr.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++)
                lr.SetPosition(i, new Vector3(points[i].sitePosition.x, points[i].height + 0.002f, points[i].sitePosition.y));
        }
        foreach (var p in points)
            Disc(p.id, new Vector3(p.sitePosition.x, p.height, p.sitePosition.y), 0.04f, pointColor);
        foreach (var m in markers)
            Disc("marker " + m.imageName, Local(m), 0.03f, markerColor);
    }

    void Disc(string name, Vector3 local, float radius, Color c)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(designRoot, false);
        go.transform.localPosition = local + Vector3.up * 0.001f;
        go.transform.localScale = new Vector3(radius * 2f, 0.001f, radius * 2f);
        var m = MakeMaterial(c);
        if (m != null) go.GetComponent<Renderer>().material = m;
    }

    Material MakeMaterial(Color c)
    {
        Material m;
        if (designMaterialTemplate != null)
        {
            m = new Material(designMaterialTemplate);
        }
        else
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Color");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh == null)
            {
                Debug.LogWarning("[ARCons] Shader Unlit tidak ditemukan di build; jalankan ARCons > 1. Setup Scene agar Design Material terpasang.");
                return null;
            }
            m = new Material(sh);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        return m;
    }

    // ================================================================= UI debug (IMGUI, tanpa setup Canvas)
    void ShowToast(string t) { toast = t; toastUntil = Time.time + 3f; }

    void OnGUI()
    {
        if (!drawIMGUI) return;   // UI dipegang AppUI

        float k = Mathf.Max(1f, Screen.dpi > 0 ? Screen.dpi / 160f : Screen.width / 400f);
        var box = new GUIStyle(GUI.skin.box) { fontSize = Mathf.RoundToInt(13 * k), alignment = TextAnchor.UpperLeft, wordWrap = true, richText = true };
        var btn = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(15 * k) };
        float pad = 12 * k, w = Screen.width - 2 * pad;
        float top = pad + (Screen.height - Screen.safeArea.yMax);   // inset atas (notch)

        // badge akurasi
        string badge;
        if (lockPending) badge = "Membuat anchor…";
        else if (!locked) badge = "<b>Belum terkunci</b> · arahkan kamera ke marker";
        else
        {
            float acc = CurrentAccuracyMm(out bool live);
            string col = float.IsNaN(acc) ? "#CCCCCC" : acc <= goodMm ? "#6BD48A" : acc <= warnMm ? "#F5C542" : "#FF6B5B";
            string lab = float.IsNaN(acc) ? "akurasi belum terukur" : acc <= goodMm ? "layak patokan" : acc <= warnMm ? "hanya visualisasi" : "kunci ulang";
            string val = float.IsNaN(acc) ? "–" : $"±{acc:F0} mm";
            badge = $"<b><color={col}>● {val}</color></b>  {lab}  <size={Mathf.RoundToInt(11 * k)}>({(live ? "drift marker terlihat" : "residu saat kunci")})</size>";
        }
        GUI.Box(new Rect(pad, top, w, 34 * k), badge, box);

        if (showDebugPanel)
        {
            var sb = new StringBuilder();
            if (locked) sb.AppendLine($"Terkunci: {lockNote}. RMS {Fmt(lockRmsMm)} · maks {Fmt(lockMaxMm)} mm");
            sb.Append(MarkerSummary());
            GUI.Box(new Rect(pad, top + 40 * k, w, (24 + 18 * (states.Count + 1)) * k), sb.ToString(), box);
        }

        float bh = 52 * k;
        float by = Screen.height - Screen.safeArea.yMin - bh - pad;   // inset bawah (gesture bar)
        float bw = (w - 2 * 8 * k) / 3f;
        if (GUI.Button(new Rect(pad, by, bw, bh), locked ? "Kunci ulang" : "Reset", btn)) Relock();
        GUI.enabled = !locked && !lockPending;
        if (GUI.Button(new Rect(pad + bw + 8 * k, by, bw, bh), "Kunci sekarang", btn)) TryLock();
        GUI.enabled = true;
        if (GUI.Button(new Rect(pad + 2 * (bw + 8 * k), by, bw, bh), showDebugPanel ? "Sembunyikan" : "Detail", btn)) showDebugPanel = !showDebugPanel;

        if (Time.time < toastUntil)
            GUI.Box(new Rect(pad, by - 44 * k, w, 36 * k), toast, box);
    }

    static string Fmt(float v) => float.IsNaN(v) || float.IsInfinity(v) ? "–" : v.ToString("F1");

    // ================================================================= util
    static float Median(List<Vector3> v, int axis)
    {
        var a = new float[v.Count];
        for (int i = 0; i < a.Length; i++) a[i] = v[i][axis];
        return MedianOf(a);
    }
    static float MedianOf(float[] src)
    {
        var a = (float[])src.Clone();
        Array.Sort(a);
        int n = a.Length;
        return n % 2 == 1 ? a[n / 2] : 0.5f * (a[n / 2 - 1] + a[n / 2]);
    }
}
