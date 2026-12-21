// AppUI.cs  —  ARCons: frontend 6 layar (UI Toolkit, tema Dark Navy Glass Landscape, sudut kotak membulat rapi)
// Tujuan file : Assets/ARCons/Scripts/AppUI.cs
// Unity 6 (6000.x) + AR Foundation 6.x. Butuh: ArConsData.cs dan SiteLocalizer.cs (v2).
//
// Alur layar (sama persis dengan workflow 7 tahap asli):
//   Beranda          : daftar project, buat / buka / hapus
//   1 Desain         : nama, toleransi Ta + dasar standarnya, titik desain, info model 3D
//   2 Titik          : offset marker 1-2 m di luar sudut, denah 2D blueprint gelap, koordinat pusat marker
//   3-4 Kalibrasi    : isi jarak antar-marker hasil meteran, cek terhadap Ta, kunci & publish
//   6 Viewer AR      : kartu akurasi (lime/kuning/oranye), mode Struktur/Kelistrikan/Bangunan jadi, slider Progres, detail marker
//   7 Verifikasi     : isi posisi hasil ukur, hitung dX, dY, D, n, rata-rata, SD, maks, RMSE, PASS/FAIL, Ekspor & Salin CSV

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.XR.ARFoundation;

[RequireComponent(typeof(UIDocument))]
public class AppUI : MonoBehaviour
{
    [Header("Referensi")]
    [Tooltip("Objek yang memuat SiteLocalizer. Kosong: dicari otomatis")]
    public SiteLocalizer localizer;
    [Tooltip("Opsional: AR Session di scene. Hanya dinyalakan di layar Viewer AR agar hemat baterai tanpa mematikan kamera UI")]
    public ARSession arSession;
    [Tooltip("Opsional: objek induk tambahan yang hanya aktif di layar Viewer AR")]
    public GameObject arRoot;
    [Tooltip("Opsional: prefab model bangunan. Titik (0,0,0) prefab = titik A. Child bernama Struktur, Kelistrikan, BangunanJadi")]
    public GameObject buildingModelPrefab;

    [Header("Indikator akurasi Viewer")]
    [Tooltip("Lime/hijau bila akurasi <= Ta. Kuning bila <= faktor x Ta (2,5 = sama dengan 10/25 mm versi awal). Lebih dari itu oranye/merah")]
    public float warnFactor = 2.5f;

    enum Page { Home, Design, Plan, Calib, Viewer, Verify }
    enum IconKind { Logo, Home, Design, Plan, Calib, Viewer, Verify, ArrowUpRight, ChevronLeft, Check, Alert, Lock, Layers, Trash, Close, Plus, Expand }

    // ---------------------------------------------------------------- palet Dark Navy Glass
    // Palet dibuat non-readonly supaya bisa ditukar tema gelap/terang (SetTheme). Nilai awal = tema gelap.
    static Color cNavyDeep    = Hex("#050914");
    static Color cGlass       = Hex("#131B2E", 0.82f);
    static Color cGlassStrong = Hex("#151F35", 0.92f);
    static Color cGlassInput  = Hex("#0A1020", 0.85f);
    static Color cGlassRow    = Hex("#19233A", 0.78f);
    static Color cRailBg      = Hex("#101729", 0.82f);
    static Color cBorder      = new Color(1f, 1f, 1f, 0.13f);
    static Color cBorderHi    = new Color(1f, 1f, 1f, 0.24f);
    static Color cWhite       = Hex("#F5F8FF");
    static Color cInk         = Hex("#080E1E");
    static Color cMuted       = Hex("#A9B6CE");   // kontras >= 4,5:1 di atas panel gelap
    static Color cDim         = Hex("#8F9DB8");   // dulu #5E6C87 (3,3:1) -> naik
    static Color cBlue        = Hex("#2F73FF");
    static Color cBlueSoft    = Hex("#8EB4FF");
    static Color cBlueChip    = Hex("#223A6E", 0.88f);
    static Color cLime        = Hex("#C7F25A");
    static Color cOrange      = Hex("#F05A30");
    static Color cYellow      = Hex("#F5D042");
    static Color cTrack       = new Color(1f, 1f, 1f, 0.16f);
    // warna turunan tema
    static Color cActiveBg = Color.white, cActiveFg = Hex("#080E1E"), cOnAcc = Hex("#080E1E");
    static Color cHover = Hex("#243357", 0.85f), cWarnBg = Hex("#3A1B16", 0.9f), cRmBg = Hex("#381C1C", 0.9f);
    static Color cScrim = new Color(0f, 0.02f, 0.06f, 0.62f);
    static bool light;   // tema terang / kontras tinggi (untuk di luar ruangan)

    // ponytail: dua palet tetap; tema lain = tambah cabang di sini
    static void SetTheme(bool l)
    {
        light = l;
        if (!l)
        {
            cNavyDeep = Hex("#050914"); cGlass = Hex("#131B2E", 0.82f); cGlassStrong = Hex("#151F35", 0.92f);
            cGlassInput = Hex("#0A1020", 0.85f); cGlassRow = Hex("#19233A", 0.78f); cRailBg = Hex("#101729", 0.82f);
            cBorder = new Color(1f, 1f, 1f, 0.13f); cBorderHi = new Color(1f, 1f, 1f, 0.24f);
            cWhite = Hex("#F5F8FF"); cInk = Hex("#080E1E"); cMuted = Hex("#A9B6CE"); cDim = Hex("#8F9DB8");
            cBlue = Hex("#2F73FF"); cBlueSoft = Hex("#8EB4FF"); cBlueChip = Hex("#223A6E", 0.88f);
            cLime = Hex("#C7F25A"); cOrange = Hex("#F05A30"); cYellow = Hex("#F5D042"); cTrack = new Color(1f, 1f, 1f, 0.16f);
            cActiveBg = Color.white; cActiveFg = cInk; cOnAcc = cInk;
            cHover = Hex("#243357", 0.85f); cWarnBg = Hex("#3A1B16", 0.9f); cRmBg = Hex("#381C1C", 0.9f);
            cScrim = new Color(0f, 0.02f, 0.06f, 0.62f);
        }
        else
        {
            // terang: teks gelap di atas panel putih, warna status digelapkan supaya terbaca di bawah matahari
            cNavyDeep = Hex("#EEF2FA"); cGlass = Hex("#FFFFFF", 0.95f); cGlassStrong = Hex("#FFFFFF", 0.98f);
            cGlassInput = Hex("#E3E9F4", 0.95f); cGlassRow = Hex("#EAEFF8", 0.95f); cRailBg = Hex("#FFFFFF", 0.95f);
            cBorder = new Color(0.04f, 0.07f, 0.15f, 0.35f); cBorderHi = new Color(0.04f, 0.07f, 0.15f, 0.55f);
            cWhite = Hex("#0B1224"); cInk = Hex("#080E1E"); cMuted = Hex("#3F4C66"); cDim = Hex("#55627C");
            cBlue = Hex("#1F5FE0"); cBlueSoft = Hex("#1F4FB5"); cBlueChip = Hex("#D6E2FF", 0.95f);
            cLime = Hex("#1E8A44"); cOrange = Hex("#C23A12"); cYellow = Hex("#8A5A00"); cTrack = new Color(0.04f, 0.07f, 0.15f, 0.22f);
            cActiveBg = Hex("#1F5FE0"); cActiveFg = Color.white; cOnAcc = Color.white;
            cHover = Hex("#DCE4F5", 0.95f); cWarnBg = Hex("#FDE8E1", 0.95f); cRmBg = Hex("#FBE3DC", 0.95f);
            cScrim = new Color(0.05f, 0.08f, 0.15f, 0.5f);
        }
    }

    void ToggleTheme()
    {
        SetTheme(!light);
        PlayerPrefs.SetInt("arcons_light", light ? 1 : 0); PlayerPrefs.Save();
        Show(page);   // bangun ulang halaman dengan warna baru
    }

    // ---------------------------------------------------------------- status
    UIDocument doc;
    VisualElement bgLayer, app;
    Texture2D bgMainTex;
    ArConsProject cur;
    Page page = Page.Home;
    Page lastPage = Page.Calib;
    string pendingDeleteId;
    GameObject modelInstance;
    string viewMode = "Struktur";
    float progressPct = 100f;
    bool isPortrait;
    float appliedLeft = -1f, appliedRight = -1f, appliedTop = -1f, appliedBottom = -1f;

    // elemen layar Viewer (diperbarui tiap 0,2 detik)
    Label vSubTitle, vAccVal, vAccLabel, vAccHint, vDetail, vToast;
    VisualElement vAccBadge;   // lencana status akurasi (kata + warna, bukan warna saja)
    VisualElement vAccFill, vDetailBox, vToastBox;
    Button vLockNow;   // satu-satunya tombol utama viewer: "Kunci" lalu "Verifikasi"
    readonly List<Button> vModeButtons = new List<Button>();
    float nextViewerTick;

    // ================================================================= siklus hidup
    // Sentuhan HP: project memakai Input System saja, EventSystem di scene nonaktif (modul lama).
    // Tanpa EventSystem aktif + InputSystemUIInputModule, UI Toolkit tidak menerima tap di Android.
    static void EnsureEventSystem()
    {
        var es = UnityEngine.EventSystems.EventSystem.current ?? FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
        if (es == null) es = new GameObject("EventSystem").AddComponent<UnityEngine.EventSystems.EventSystem>();
        es.gameObject.SetActive(true);
        foreach (var m in es.GetComponents<UnityEngine.EventSystems.BaseInputModule>())
            if (!(m is UnityEngine.InputSystem.UI.InputSystemUIInputModule)) Destroy(m);
        var mod = es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        if (mod == null) { mod = es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(); mod.AssignDefaultActions(); }
    }

    void Start()
    {
        doc = GetComponent<UIDocument>();
        EnsureEventSystem();
        // Sisa template XRI: tap layar memunculkan kubus. ARCons tidak butuh; matikan spawner + pemicu tap.
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string tn = mb.GetType().Name;
            if (tn == "ObjectSpawner" || tn == "ARInteractorSpawnTrigger" || tn == "ARTemplateMenuManager") mb.enabled = false;
        }

        isPortrait = Screen.height > Screen.width;
        ApplyPanelResolution();

        if (localizer == null) localizer = FindFirstObjectByType<SiteLocalizer>(FindObjectsInactive.Include);
        if (arSession == null) arSession = FindFirstObjectByType<ARSession>(FindObjectsInactive.Include);
        if (localizer != null) localizer.drawIMGUI = false;
        if (arSession != null) arSession.enabled = false;
        if (arRoot != null) arRoot.SetActive(false);

        bgMainTex = CreateAmbientBg();
        SetTheme(PlayerPrefs.GetInt("arcons_light", 0) == 1);

        var root = doc.rootVisualElement;
        root.style.overflow = Overflow.Hidden;
        fReg = Resources.Load<Font>("Fonts/Jost-Regular"); fBold = Resources.Load<Font>("Fonts/Jost-Bold"); fLight = Resources.Load<Font>("Fonts/Jost-Light");
        if (fReg != null) root.style.unityFont = fReg;

        bgLayer = new VisualElement { pickingMode = PickingMode.Ignore };
        bgLayer.style.position = Position.Absolute;
        bgLayer.style.left = 0; bgLayer.style.right = 0; bgLayer.style.top = 0; bgLayer.style.bottom = 0;
        bgLayer.style.backgroundImage = new StyleBackground(bgMainTex);
        root.Add(bgLayer);

        app = new VisualElement();
        app.style.position = Position.Absolute;
        app.style.left = 0; app.style.right = 0; app.style.top = 0; app.style.bottom = 0;
        root.Add(app);

        root.RegisterCallback<GeometryChangedEvent>(_ => OnScreenChanged());

        Show(Page.Home);
    }

    void ApplyPanelResolution()
    {
        var ps = doc != null ? doc.panelSettings : null;
        if (ps == null) { Debug.LogError("[ARCons] UIDocument belum diberi Panel Settings."); return; }
        ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        if (isPortrait)
        {
            ps.referenceResolution = new Vector2Int(400, 800);
            ps.match = 0f; // lebar tetap 400 unit di Portrait
        }
        else
        {
            ps.referenceResolution = new Vector2Int(852, 393);
            ps.match = 1f; // tinggi tetap 393 unit di Landscape
        }
    }

    void OnDestroy()
    {
        if (bgMainTex != null) Destroy(bgMainTex);
    }

    void Update()
    {
        bool nowPortrait = Screen.height > Screen.width;
        if (nowPortrait != isPortrait)
        {
            isPortrait = nowPortrait;
            ApplyPanelResolution();
            appliedLeft = appliedRight = appliedTop = appliedBottom = -1f;
            ApplySafeArea();
            Show(page);
            return;
        }
        if (page == Page.Viewer && Time.unscaledTime >= nextViewerTick)
        {
            nextViewerTick = Time.unscaledTime + 0.2f;
            UpdateViewer();
            SyncMini();
        }
    }

    void OnScreenChanged()
    {
        bool nowPortrait = Screen.height > Screen.width;
        if (nowPortrait != isPortrait)
        {
            isPortrait = nowPortrait;
            ApplyPanelResolution();
            appliedLeft = appliedRight = appliedTop = appliedBottom = -1f;
            ApplySafeArea();
            Show(page);
            return;
        }
        ApplySafeArea();
    }

    void OnApplicationPause(bool paused) { if (paused) ProjectStore.Save(cur); }
    void OnApplicationQuit() { ProjectStore.Save(cur); }

    // Jauhkan konten dari notch & gesture bar
    void ApplySafeArea()
    {
        var root = doc.rootVisualElement;
        float w = root.layout.width, h = root.layout.height;
        if (float.IsNaN(w) || w <= 0f || h <= 0f || Screen.width <= 0 || Screen.height <= 0) return;
        float kx = w / Screen.width, ky = h / Screen.height;
        Rect sa = Screen.safeArea;
        float left = sa.xMin * kx;
        float right = (Screen.width - sa.xMax) * kx;
        float top = (Screen.height - sa.yMax) * ky;
        float bottom = sa.yMin * ky;
        if (Mathf.Approximately(left, appliedLeft) && Mathf.Approximately(right, appliedRight)
            && Mathf.Approximately(top, appliedTop) && Mathf.Approximately(bottom, appliedBottom)) return;
        appliedLeft = left; appliedRight = right; appliedTop = top; appliedBottom = bottom;
        app.style.left = left; app.style.right = right; app.style.top = top; app.style.bottom = bottom;
    }

    // ================================================================= navigasi (flow asli 6 layar)
    void Show(Page p)
    {
        if (cur != null) ProjectStore.Save(cur);
        if (page == Page.Viewer && p != Page.Viewer) { LeaveViewer(); vFull = false; SetImmersive(false); }
        if (p != Page.Viewer && p != Page.Home) lastPage = p;
        page = p;

        app.Clear();
        vAccVal = null; vDetailBox = null; vToastBox = null; menuBtn = null; menuPanel = null;
        bool viewer = p == Page.Viewer;

        doc.rootVisualElement.style.backgroundColor = viewer ? Color.clear : cNavyDeep;
        bgLayer.style.display = viewer || light ? DisplayStyle.None : DisplayStyle.Flex;
        app.style.backgroundColor = Color.clear;
        app.pickingMode = viewer ? PickingMode.Ignore : PickingMode.Position;

        switch (p)
        {
            case Page.Home:   BuildHome(); break;
            case Page.Design: BuildDesign(); break;
            case Page.Plan:   BuildPlan(); break;
            case Page.Calib:  BuildCalib(); break;
            case Page.Viewer: BuildViewer(); break;
            case Page.Verify: BuildVerify(); break;
        }

        // Transisi halaman: konten masuk dari kanan sambil fade (menu tidak ikut karena ditambahkan setelahnya)
        if (!viewer)
            foreach (var ch in app.Children().ToList())
            {
                ch.style.opacity = 0f; ch.style.translate = new Translate(22, 0);
                AnimMs(ch, 0.36f, EasingMode.EaseOutCubic, "opacity", "translate");
                ch.schedule.Execute(() => { ch.style.opacity = 1f; ch.style.translate = new Translate(0, 0); }).StartingIn(30);
            }
    }

    void Open(ArConsProject p)
    {
        cur = p;
        if (p.points.Count < 3) Show(Page.Design);
        else if (p.markers.Count < 2) Show(Page.Plan);
        else if (!p.published) Show(Page.Calib);
        else Show(Page.Viewer);
    }

    // Kerangka layar project = kolom flex: (1) top bar tinggi pasti, (2) konten yang mengisi sisa ruang, tanpa position:absolute.
    // Skala spasi 4/8/12/16/24. Portrait: [ruang hamburger][judul][logo] lalu stepper; Landscape: [logo][judul][stepper] satu baris.
    ScrollView pageScroll;   // scroll halaman portrait (dipakai Sticky)

    static void Ell(Label l)
    {
        l.style.whiteSpace = WhiteSpace.NoWrap; l.style.overflow = Overflow.Hidden;
        l.style.textOverflow = TextOverflow.Ellipsis; l.style.minWidth = 0;
    }

    VisualElement Frame(string kicker, string title)
    {
        pageScroll = null;
        var titleCol = new VisualElement();
        titleCol.style.flexGrow = 1; titleCol.style.flexShrink = 1; titleCol.style.minWidth = 0;
        var kk = L(isPortrait ? kicker : kicker.ToUpperInvariant(), 10, false, cBlueSoft);
        kk.style.marginBottom = 0; Ell(kk);
        if (!isPortrait) kk.style.letterSpacing = 1.2f;
        var tl = L(title, isPortrait ? 18 : 20, true, cWhite);
        tl.style.marginBottom = 0; Ell(tl);
        titleCol.Add(kk); titleCol.Add(tl);

        if (isPortrait)
        {
            var col = new VisualElement();
            col.style.flexGrow = 1; col.style.overflow = Overflow.Hidden;
            Pad(col, 12, 8);

            var bar = Row();
            bar.style.height = 48; bar.style.flexShrink = 0;
            var gap = new VisualElement(); gap.style.width = 52; gap.style.flexShrink = 0;   // ruang tombol hamburger
            bar.Add(gap); bar.Add(titleCol);
            var br = BrandBadge("ARCons", () => Show(Page.Home)); br.style.flexShrink = 0; br.style.marginLeft = 8;
            bar.Add(br);
            col.Add(bar);
            var stp = Stepper(); stp.style.marginTop = 4; stp.style.marginBottom = 8;
            col.Add(stp);

            var sc = VScroll();
            sc.style.flexGrow = 1; sc.style.flexShrink = 1; sc.style.minHeight = 0;
            col.Add(sc);
            pageScroll = sc;
            app.Add(col);
            return sc.contentContainer;
        }

        var wrap = Row();
        wrap.style.flexGrow = 1;
        wrap.style.alignItems = Align.Stretch;
        Pad(wrap, 12, 8);
        wrap.Add(BuildLeftRail());

        var main = new VisualElement();
        main.style.flexGrow = 1; main.style.flexShrink = 1; main.style.minWidth = 0; main.style.minHeight = 0;
        main.style.marginLeft = 12; main.style.overflow = Overflow.Hidden;
        main.style.flexDirection = FlexDirection.Column;

        var top = Row();
        top.style.height = 48; top.style.flexShrink = 0; top.style.marginBottom = 8;
        var brand = BrandBadge("ARCons", () => Show(Page.Home)); brand.style.flexShrink = 0; brand.style.marginRight = 12;
        top.Add(brand); top.Add(titleCol);
        var stp2 = Stepper(); stp2.style.marginLeft = 8;
        top.Add(stp2);

        main.Add(top);
        wrap.Add(main);
        app.Add(wrap);
        return main;
    }

    // Header tabel menempel (portrait): header absolut di atas baris, ikut translasi saat halaman di-scroll, latar solid.
    // Landscape: header memang sudah di luar scroll baris, jadi tidak perlu.
    void Sticky(VisualElement pane, VisualElement hdr, VisualElement rows)
    {
        if (!isPortrait || pageScroll == null) return;
        var sv = pageScroll; const float H = 26f;
        hdr.style.position = Position.Absolute;
        hdr.style.left = 0; hdr.style.right = 0; hdr.style.top = 0; hdr.style.height = H; hdr.style.marginBottom = 0;
        hdr.style.backgroundColor = cNavyDeep;
        rows.style.marginTop = H + 8;
        pane.Add(hdr);   // dipindah ke paling akhir = tergambar di atas baris
        sv.verticalScroller.valueChanged += v =>
        {
            float y0 = pane.worldBound.y - sv.contentContainer.worldBound.y;
            float t = Mathf.Clamp(v - y0, 0f, Mathf.Max(0f, pane.layout.height - H * 2f));
            hdr.style.translate = new Translate(0, t);
        };
    }

    // Stepper: titik + label teks ("1 Desain" ... "5 Verifikasi"), langkah aktif disorot, bisa diklik.
    // Selalu ringkas (aktif = nama, lainnya = nomor) supaya muat satu baris di 16:9, 18:9, portrait, landscape.
    VisualElement Stepper()
    {
        int idx = page == Page.Design ? 1 : page == Page.Plan ? 2 : page == Page.Calib ? 3 : page == Page.Viewer ? 4 : 5;
        var pages = new[] { Page.Design, Page.Plan, Page.Calib, Page.Viewer, Page.Verify };
        var names = new[] { "Desain", "Titik", "Kalibrasi", "Viewer", "Verifikasi" };
        var r = Row();
        // Satu baris, tidak boleh membungkus. Ringkas: hanya langkah aktif yang memakai nama, lainnya nomor.
        r.style.flexWrap = Wrap.NoWrap; r.style.flexShrink = 0;
        r.style.justifyContent = isPortrait ? Justify.SpaceBetween : Justify.FlexEnd;
        if (isPortrait) r.style.alignSelf = Align.Stretch; else r.style.alignSelf = Align.Center;
        for (int i = 0; i < 5; i++)
        {
            int n = i + 1; var target = pages[i];
            bool on = n == idx;
            var item = Row();
            item.style.height = 36; item.style.flexShrink = 0; Radius(item, 8); Pad(item, 8, 0);
            item.style.backgroundColor = on ? cBlueChip : Color.clear;
            if (on) Border(item, 1, cBlueSoft);
            Tactile(item);
            item.RegisterCallback<ClickEvent>(_ => Show(target));

            var dot = new VisualElement { pickingMode = PickingMode.Ignore };
            float sz = on ? 10 : 8;
            dot.style.width = sz; dot.style.height = sz; Radius(dot, sz / 2f);
            dot.style.backgroundColor = n < idx ? cBlueSoft : on ? cWhite : cTrack;
            if (on)
            {
                bool big = false;
                AnimMs(dot, 0.9f, EasingMode.EaseInOutSine, "scale");
                dot.schedule.Execute(() => { big = !big; dot.style.scale = new Scale(big ? new Vector3(1.3f, 1.3f, 1f) : Vector3.one); }).Every(900);
            }
            dot.style.translate = new Translate(0, 1.5f);   // kotak teks Jost lebih rendah dari tengah glyph
            item.Add(dot);

            string txt = !on ? n.ToString() : $"{n} {names[i]}";
            var lb = L(txt, 12f, on, on ? cWhite : cMuted);
            lb.style.marginBottom = 0; lb.style.marginLeft = 6; lb.style.letterSpacing = on ? 0.3f : 0f; lb.pickingMode = PickingMode.Ignore; lb.style.whiteSpace = WhiteSpace.NoWrap;
            item.Add(lb);
            r.Add(item);
        }
        return r;
    }

    // Wadah 2 panel: sejajar (Row) saat Landscape, bertumpuk (Column) saat Portrait
    VisualElement SplitBox()
    {
        var box = new VisualElement();
        box.style.flexDirection = isPortrait ? FlexDirection.Column : FlexDirection.Row;
        if (!isPortrait)
        {
            box.style.flexGrow = 1;
            box.style.alignItems = Align.Stretch;
        }
        return box;
    }

    void SetPane(VisualElement pane, float landscapeGrow, float rightPadLandscape = 0f)
    {
        if (isPortrait)
        {
            pane.style.flexGrow = 0;
            pane.style.paddingRight = 0;
            pane.style.marginBottom = 8;
        }
        else
        {
            pane.style.flexGrow = landscapeGrow;
            pane.style.flexBasis = 0;
            pane.style.paddingRight = rightPadLandscape;
        }
    }

    // Menu: tombol 3 garis di kiri atas; klik = buka/tutup panel melayang di atas latar redup (konten tidak tertimpa/tergeser)
    VisualElement menuBtn, menuPanel;
    bool vFull;                    // mode layar penuh Viewer (HUD disembunyikan, chip akurasi mini tetap tampil)
    VisualElement vMini; Label vMiniTxt;

    // Android: mode imersif (status bar + navigation bar disembunyikan). Di Editor/platform lain: tidak melakukan apa-apa.
    static void SetImmersive(bool on)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                // 0x1000 immersive sticky | 0x4 fullscreen | 0x2 hide nav | 0x400/0x200/0x100 layout stabil
                int flags = on ? (0x1000 | 0x4 | 0x2 | 0x400 | 0x200 | 0x100) : 0;
                act.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    using (var w = act.Call<AndroidJavaObject>("getWindow"))
                    using (var dv = w.Call<AndroidJavaObject>("getDecorView"))
                        dv.Call("setSystemUiVisibility", flags);
                }));
            }
        }
        catch (Exception e) { Debug.LogWarning("[ARCons] immersive gagal: " + e.Message); }
#endif
    }

    bool menuOpen;   // tetap terbuka antar halaman sampai tombol 3 garis ditekan lagi
    void AddMenu(Action<bool> onToggle = null)
    {
        List<VisualElement> bars = null;   // dideklarasikan paling atas: dipakai local function SetMenu (hindari CS0165/CS0841)
        // latar redup: tap di luar panel = tutup menu
        var scrim = new VisualElement();
        scrim.style.position = Position.Absolute;
        scrim.style.left = 0; scrim.style.right = 0; scrim.style.top = 0; scrim.style.bottom = 0;
        scrim.style.backgroundColor = cScrim;
        AnimMs(scrim, 0.2f, EasingMode.EaseOut, "opacity");

        var panel = new VisualElement();
        panel.style.position = Position.Absolute;
        panel.style.left = 12; panel.style.top = 66;
        panel.style.backgroundColor = cGlassStrong; Radius(panel, 14); Pad(panel, 4, 4); Border(panel, 1, cBorder);
        panel.style.flexDirection = isPortrait ? FlexDirection.Column : FlexDirection.Row;

        // kolom 1: navigasi (nama sama dengan stepper & judul layar)
        var navCol = new VisualElement();
        // pindah halaman = menu menutup (latar redup tidak boleh menutupi halaman baru)
        void Go(Action a) { menuOpen = false; a(); }
        AddRailItem(navCol, IconKind.Home,   "Beranda",    page == Page.Home,   () => Go(() => Show(Page.Home)));
        AddRailItem(navCol, IconKind.Design, "Desain",     page == Page.Design, () => Go(() => NavProject(Page.Design)));
        AddRailItem(navCol, IconKind.Plan,   "Titik",      page == Page.Plan,   () => Go(() => NavProject(Page.Plan)));
        AddRailItem(navCol, IconKind.Calib,  "Kalibrasi",  page == Page.Calib,  () => Go(() => NavProject(Page.Calib)));
        AddRailItem(navCol, IconKind.Viewer, "Viewer",     page == Page.Viewer, () => Go(() => NavProject(Page.Viewer)));
        AddRailItem(navCol, IconKind.Verify, "Verifikasi", page == Page.Verify, () => Go(() => NavProject(Page.Verify)));
        panel.Add(navCol);

        var sep = new VisualElement();
        sep.style.backgroundColor = cBorder;
        if (isPortrait) { sep.style.height = 1; sep.style.marginTop = 4; sep.style.marginBottom = 4; }
        else { sep.style.width = 1; sep.style.marginLeft = 4; sep.style.marginRight = 4; }
        panel.Add(sep);

        // kolom 2: tampilan & aksi sekunder (Reset/Keluar viewer dipindah ke sini dari bar bawah)
        var setCol = new VisualElement();
        var hd = L(page == Page.Viewer ? "VIEWER" : "TAMPILAN", 11, true, cMuted);
        hd.style.letterSpacing = 1.2f; hd.style.marginLeft = 12; hd.style.marginTop = 6; hd.style.marginBottom = 4;
        setCol.Add(hd);
        AddRailItem(setCol, IconKind.Layers, light ? "Tema gelap" : "Tema terang", false, ToggleTheme);
        if (page == Page.Viewer)
        {
            AddRailItem(setCol, IconKind.Lock, "Kunci ulang", false, () => { SetOpen(false); localizer?.Relock(); });
            AddRailItem(setCol, IconKind.ChevronLeft, "Keluar viewer", false, () => Go(() => Show(lastPage)));
        }
        panel.Add(setCol);

        var btn = new Button(() => SetOpen(!menuOpen));
        btn.text = "";
        btn.style.position = Position.Absolute;
        btn.style.left = 12; btn.style.top = 12; btn.style.width = 48; btn.style.height = 48;   // target sentuh 48
        btn.style.backgroundColor = cGlass; Radius(btn, 12); Border(btn, 1, cBorder); Tactile(btn);
        btn.style.marginLeft = 0; btn.style.marginTop = 0; btn.style.marginRight = 0; btn.style.marginBottom = 0;
        btn.style.alignItems = Align.Center; btn.style.justifyContent = Justify.Center;
        for (int i = 0; i < 3; i++)
        {
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.style.width = 20; bar.style.height = 2; Radius(bar, 1);
            bar.style.backgroundColor = cWhite;
            bar.style.marginTop = i == 0 ? 0 : 5;
            btn.Add(bar);
        }
        scrim.RegisterCallback<ClickEvent>(_ => SetOpen(false));
        panel.style.transformOrigin = new TransformOrigin(0, 0);
        AnimMs(panel, 0.26f, EasingMode.EaseOutBack, "opacity", "scale", "translate");
        bars = btn.Children().ToList();
        foreach (var b in bars) AnimMs(b, 0.26f, EasingMode.EaseOutCubic, "rotate", "translate", "opacity");

        void SetOpen(bool open)
        {
            menuOpen = open;
            SetMenu(open, true);
            onToggle?.Invoke(open);
        }
        void SetMenu(bool open, bool animate)
        {
            if (open) { panel.style.display = DisplayStyle.Flex; scrim.style.display = DisplayStyle.Flex; }
            Action apply = () =>
            {
                scrim.style.opacity = open ? 1f : 0f;
                panel.style.opacity = open ? 1f : 0f;
                panel.style.scale = new Scale(open ? Vector3.one : new Vector3(0.88f, 0.88f, 1f));
                panel.style.translate = new Translate(0, open ? 0 : -8);
                bars[0].style.rotate = new Rotate(open ? 45 : 0);  bars[0].style.translate = new Translate(0, open ? 7 : 0);
                bars[1].style.opacity = open ? 0f : 1f;
                bars[2].style.rotate = new Rotate(open ? -45 : 0); bars[2].style.translate = new Translate(0, open ? -7 : 0);
            };
            if (!animate)
            {
                apply();
                panel.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
                scrim.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
                return;
            }
            if (open) { scrim.style.opacity = 0f; panel.style.opacity = 0f; panel.style.scale = new Scale(new Vector3(0.88f, 0.88f, 1f)); }
            panel.schedule.Execute(apply).StartingIn(20);
            if (!open) panel.schedule.Execute(() =>
            {
                if (menuOpen) return;
                panel.style.display = DisplayStyle.None; scrim.style.display = DisplayStyle.None;
            }).StartingIn(280);
        }
        SetMenu(menuOpen, false);
        menuBtn = btn; menuPanel = panel;
        // ditambah setelah halaman supaya selalu di atas: latar redup -> panel -> tombol
        app.schedule.Execute(() => { if (menuBtn != btn) return; app.Add(scrim); app.Add(panel); app.Add(btn); });   // menuBtn != btn = halaman sudah diganti
    }

    // Ruang kosong di kiri header untuk tombol menu (48 + celah)
    VisualElement BuildLeftRail()
    {
        AddMenu();
        var sp = new VisualElement();
        sp.style.width = 48; sp.style.flexShrink = 0;
        return sp;
    }

    void NavProject(Page target)
    {
        if (cur == null)
        {
            var all = ProjectStore.LoadAll();
            if (all.Count == 0) { Toast("Buat atau buka project dulu di Beranda."); return; }
            cur = all[0];
        }
        Show(target);
    }

    // Item menu: ikon + label 13 px, tinggi 44 (label ikon >= 12 px)
    void AddRailItem(VisualElement col, IconKind icon, string label, bool active, Action onClick)
    {
        var b = new Button(onClick) { text = "" };
        b.style.width = 150; b.style.height = 44;
        Radius(b, 10);
        Tactile(b);
        NoBorder(b);
        Color idle = active ? cActiveBg : Color.clear;
        b.style.backgroundColor = idle;
        if (!active)
        {
            b.RegisterCallback<PointerEnterEvent>(_ => b.style.backgroundColor = cHover);
            b.RegisterCallback<PointerLeaveEvent>(_ => b.style.backgroundColor = idle);
        }
        b.style.marginLeft = 0; b.style.marginRight = 0; b.style.marginTop = 0; b.style.marginBottom = 2;
        b.style.paddingLeft = 12; b.style.paddingRight = 8; b.style.paddingTop = 0; b.style.paddingBottom = 0;
        b.style.flexDirection = FlexDirection.Row;
        b.style.alignItems = Align.Center;
        b.style.justifyContent = Justify.FlexStart;

        b.Add(new ArIcon(icon, 18, active ? cActiveFg : cWhite));
        var l = L(label, 13, true, active ? cActiveFg : cWhite);
        l.style.marginLeft = 10; l.style.marginBottom = 0;
        l.style.unityTextAlign = TextAnchor.MiddleLeft;
        b.Add(l);
        col.Add(b);
    }

    // ================================================================= BERANDA (adaptif Portrait & Landscape)
    void BuildHome()
    {
        cur = null;

        // ---------- Panel Hero ARCons
        var left = new VisualElement();
        if (isPortrait)
        {
            left.style.marginBottom = 12;
        }
        else
        {
            left.style.flexGrow = 1f; left.style.flexBasis = 0; left.style.minWidth = 0;
            left.style.justifyContent = Justify.Center;
            left.style.paddingRight = 16;
        }

        Enter(left, 0);
        left.Add(BrandBadge("ARCons"));
        left.Add(Space(isPortrait ? 8 : 10));

        float heroSize = isPortrait ? 28 : 26;   // 34 membungkus jadi 2 baris di 16:9
        var h1 = L("BANGUN TEPAT", heroSize, true, cWhite);
        h1.style.marginBottom = -6;
        var h2 = L("PADA TITIKNYA", heroSize, true, cBlueSoft);
        h2.style.marginBottom = 6;
        left.Add(h1); left.Add(h2);

        var sub = L("AR presisi untuk stakeout dan verifikasi as-built konstruksi sipil.", 11.5f, false, cMuted);
        sub.style.marginBottom = 12;
        if (!isPortrait) sub.style.maxWidth = 290;
        left.Add(sub);

        left.Add(PrimaryCta("+ Project baru", () =>
        {
            cur = ProjectStore.CreateNew();
            ProjectStore.Save(cur);
            Show(Page.Design);
        }, isPortrait ? 200 : 160));
        if (!isPortrait)
        {
            left.Add(Space(14));
            left.Add(L("Data tersimpan lokal di perangkat ini. Sinkron ke server menyusul.", 10, false, cDim));
        }

        // ---------- Panel Daftar Project
        var listContainer = isPortrait ? new VisualElement() : (VisualElement)VScroll();
        if (!isPortrait)
        {
            listContainer.style.flexGrow = 1.25f; listContainer.style.flexBasis = 0;
            listContainer.style.paddingTop = 2; listContainer.style.paddingBottom = 2;
        }

        var list = ProjectStore.LoadAll();
        if (list.Count == 0)
        {
            var empty = GlassCard(14);
            if (!isPortrait) empty.style.marginTop = 32;
            empty.Add(L("Belum ada project", 15, true, cWhite));
            empty.Add(Space(4));
            empty.Add(L("Buat project baru, masukkan titik desain, lalu ikuti tahapnya: rencana titik, stakeout & kalibrasi, viewer, verifikasi.", 11.5f, false, cMuted));
            listContainer.Add(empty);
        }
        else
        {
            foreach (var p in list)
            {
                var c = GlassCard(8); Pad(c, 14, 8);
                c.style.marginBottom = 6;
                Lift(c, cGlass);
                Enter(c, 70 * list.IndexOf(p));

                var top = Row();
                top.style.justifyContent = Justify.SpaceBetween;
                top.style.alignItems = Align.FlexStart;

                var info = new VisualElement();
                info.style.flexShrink = 1;
                var nameRow = Row();
                nameRow.Add(L(p.name, 14, true, cWhite));
                if (p.isExample) { var ch = Chip("CONTOH"); ch.style.marginLeft = 8; nameRow.Add(ch); }   // data contoh, bukan hasil uji
                foreach (var il in new VisualElement[] {
                    nameRow,
                    L($"{p.StageLabel}  ·  Ta {Fmt(p.toleranceMm, 1)} mm", 10, false, p.published ? cLime : cBlueSoft),
                    L($"{p.points.Count} titik, {p.markers.Count} marker  ·  diubah {p.updatedAt}", 9.5f, false, cDim) })
                { il.style.marginBottom = 0; il.style.marginTop = 1; info.Add(il); }
                top.Add(info);

                var st = new VisualElement();
                st.style.backgroundColor = p.published ? cLime : (p.markers.Count >= 2 ? cOrange : cBlueChip);
                Radius(st, 7); Pad(st, 8, 3);
                var stl = L(p.published ? "Siap AR" : (p.markers.Count >= 2 ? "Kalibrasi" : "Desain"), 10, true, p.published ? cOnAcc : (p.markers.Count >= 2 ? Color.white : cWhite));
                stl.style.marginBottom = 0;
                st.Add(stl);
                top.Add(st);
                c.Add(top);

                int pct = StagePercent(p);
                var r = Row();
                r.style.marginTop = 8;
                var track = new VisualElement();
                track.style.height = 3; track.style.flexGrow = 1; track.style.marginRight = 12;
                track.style.backgroundColor = cTrack; Radius(track, 2);
                var fill = new VisualElement();
                fill.style.height = 3; fill.style.width = Length.Percent(0); Radius(fill, 2);
                AnimMs(fill, 0.8f, EasingMode.EaseOutCubic, "width");
                fill.schedule.Execute(() => fill.style.width = Length.Percent(pct)).StartingIn(250 + 70 * list.IndexOf(p));
                fill.style.backgroundColor = p.published ? cLime : cBlue;
                track.Add(fill);
                r.Add(track);
                var open = RectBtn("Buka", () => Open(p), Color.white, cInk, cBorderHi, 76, 44);   // sekunder: putih + outline
                var del = RectBtn("Hapus", () => Popup("Hapus project?", $"\"{p.name}\" dan datanya dihapus permanen.", "Hapus", () => { ProjectStore.Delete(p); Show(Page.Home); }),
                    Color.clear, cMuted, Color.clear, 64, 44);   // tersier: teks abu
                del.style.marginLeft = 4;
                r.Add(open); r.Add(del);
                c.Add(r);
                listContainer.Add(c);
            }
        }

        if (isPortrait)
        {
            var sc = VScroll();
            sc.style.flexGrow = 1;
            Pad(sc.contentContainer, 14, 14);
            sc.Add(left);
            sc.Add(listContainer);
            sc.Add(L("Data tersimpan lokal di perangkat ini. Sinkron ke server menyusul.", 10, false, cDim));
            // Portrait tidak punya menu samping: tema diganti dari sini (tersier = teks abu)
            var themeBtn = RectBtn(light ? "Tema gelap" : "Tema terang / kontras tinggi", ToggleTheme, Color.clear, cMuted, cBorder, -1, 44);
            themeBtn.style.alignSelf = Align.FlexStart; themeBtn.style.marginTop = 6;
            sc.Add(themeBtn);
            app.Add(sc);
        }
        else
        {
            var wrap = Row();
            wrap.style.flexGrow = 1;
            wrap.style.alignItems = Align.Stretch;
            Pad(wrap, 12, 10);
            wrap.Add(BuildLeftRail());

            var cols = Row();
            cols.style.flexGrow = 1;
            cols.style.marginLeft = 14;
            cols.style.alignItems = Align.Stretch;
            cols.Add(left);
            cols.Add(listContainer);
            wrap.Add(cols);
            app.Add(wrap);
        }
    }

    // ================================================================= 1. INPUT DESAIN (flow asli 100%)
    void BuildDesign()
    {
        var main = Frame(cur.name, "DESAIN: INPUT TITIK & TOLERANSI");

        var cols = SplitBox();

        // ---------- Panel 1: Identitas project + Model 3D
        // satu-satunya scroll di layar ini dipasang di luar kolom (tanpa scroll dalam scroll)
        var left = new VisualElement();
        SetPane(left, 0.92f, 10f);

        var idCard = GlassCard(14);
        idCard.style.marginBottom = 8;
        idCard.Add(Hd("Identitas project"));
        idCard.Add(Space(4));
        idCard.Add(FieldBox("Nama project", TextIn(cur.name, v => cur.name = v)));

        var taBox = FieldBox("Toleransi Ta (mm)", NumField(cur.toleranceMm, v => { cur.toleranceMm = Mathf.Max(0.1f, v); cur.published = false; }, -1, 1));
        taBox.style.width = 150;
        idCard.Add(taBox);
        // dasar standar: kolom penuh + multibaris supaya teks panjang tidak terpotong
        var srcBox = FieldBox("Dasar standar Ta (wajib): nama standar, pasal/tabel", TextInMulti(cur.toleranceSource, v => cur.toleranceSource = v, 64));
        srcBox.style.marginBottom = 0;
        idCard.Add(srcBox);
        left.Add(idCard);

        var modelCard = GlassCard(14);
        modelCard.style.marginBottom = isPortrait ? 0 : 8;
        modelCard.Add(Hd("Model 3D"));
        if (buildingModelPrefab == null)
            modelCard.Add(L("Belum ada prefab model. Viewer menampilkan garis desain dan titik saja. Pasang prefab (hasil impor IFC/glTF) di field Building Model Prefab pada AppUI.", 10.5f, false, cMuted));
        else
        {
            var t = buildingModelPrefab.transform;
            string layers = string.Join(", ", new[] { "Struktur", "Kelistrikan", "BangunanJadi" }.Select(n => n + (t.Find(n) != null ? " (ada)" : " (tidak ada)")));
            modelCard.Add(L("Prefab: " + buildingModelPrefab.name, 11.5f, true, cBlueSoft));
            modelCard.Add(L("Lapisan: " + layers, 10.5f, false, cMuted));
        }
        left.Add(modelCard);

        cols.Add(left);

        // ---------- Panel 2: Tabel titik desain + tombol + Titik / Isi CONTOH + Lanjut
        var right = new VisualElement();
        SetPane(right, 1.15f);
        right.style.justifyContent = Justify.SpaceBetween;

        var ptsCard = GlassCard(14);
        if (!isPortrait) ptsCard.style.flexGrow = 1;
        ptsCard.style.marginBottom = 8;
        ptsCard.Add(Hd("Titik desain (meter)"));
        ptsCard.Add(L("Urutkan mengelilingi bangunan: A → B → C → D. A = (0,0), X searah A→B, Y searah A→D, H = tinggi.", 10, false, cMuted));
        ptsCard.Add(Space(4));

        // banner CONTOH (hanya tampil bila data berasal dari tombol "Isi CONTOH")
        var exBanner = Row();
        exBanner.style.marginBottom = 6;
        exBanner.Add(Chip("CONTOH"));
        var exTxt = L("Titik ini data contoh, bukan hasil proyek.", 12, false, cMuted);
        exTxt.style.marginLeft = 8; exTxt.style.marginBottom = 0; exTxt.style.flexShrink = 1;
        exBanner.Add(exTxt);
        var exOff = RectBtn("Ini data asli", () => Popup("Tandai data asli?", "Lencana CONTOH dihapus dari project ini. Lakukan hanya bila titik sudah diganti data proyek sungguhan.", "Ya, data asli", () => { cur.isExample = false; Show(Page.Design); }),
            Color.clear, cBlueSoft, Color.clear, -1, 44);
        exOff.style.marginLeft = 4;
        exBanner.Add(exOff);
        exBanner.style.display = cur.isExample ? DisplayStyle.Flex : DisplayStyle.None;
        ptsCard.Add(exBanner);

        float wId = isPortrait ? 38 : 42, wXY = isPortrait ? 64 : 72, wH = isPortrait ? 52 : 58;
        var h = Row();
        h.Add(Cell("Titik", wId, true)); h.Add(Cell("X", wXY, true)); h.Add(Cell("Y", wXY, true)); h.Add(Cell("H", wH, true));
        ptsCard.Add(h);

        var tableHost = new VisualElement();
        ptsCard.Add(tableHost);

        Action Render = null;
        Render = () =>
        {
            tableHost.Clear();
            foreach (var p in cur.points)
            {
                var pt = p;
                var r = Row();
                Pad(r, 0, 3);

                var idf = MakeNumField(wId);
                idf.keyboardType = TouchScreenKeyboardType.Default;
                idf.value = pt.id ?? "";
                idf.RegisterValueChangedCallback(e => { pt.id = e.newValue.Trim(); cur.published = false; });
                r.Add(idf);
                r.Add(NumField(pt.x, v => { pt.x = v; cur.published = false; }, wXY));
                r.Add(NumField(pt.y, v => { pt.y = v; cur.published = false; }, wXY));
                r.Add(NumField(pt.h, v => { pt.h = v; cur.published = false; }, wH));

                var rm = SquareIconBtn(IconKind.Close, 44, cRmBg, cOrange, Color.clear, () =>
                    Popup("Hapus titik?", $"Titik {pt.id} dihapus dari desain.", "Hapus", () =>
                    {
                        cur.points.Remove(pt); cur.published = false; Render();
                    }));
                rm.style.marginLeft = 4;
                r.Add(rm);
                tableHost.Add(r);
            }
            if (cur.points.Count == 0) tableHost.Add(L("Belum ada titik.", 11, false, cDim));
        };
        Render();

        var br = Row();
        br.style.marginTop = 6;
        var add = RectBtn("+ Titik", () =>
        {
            var last = cur.points.LastOrDefault();
            cur.points.Add(new PointDef { id = NextPointId(), x = last?.x ?? 0f, y = last?.y ?? 0f });
            cur.published = false;
            Render();
        }, cGlassRow, cWhite, cBorder, -1, 44);
        var ex = RectBtn("Isi CONTOH 10 x 5 m", () =>
        {
            cur.points = ArConsGeo.ExampleRectangle();
            cur.isExample = true;   // ditandai CONTOH: tampil di Beranda, Verifikasi, dan CSV
            cur.published = false;
            Render();
            Toast("Diisi data CONTOH (uji lapangan 10 x 5 m), bukan data proyek.");
        }, cBlueChip, cWhite, cBorder, -1, 44);
        add.style.flexGrow = 1; ex.style.flexGrow = 1.3f; ex.style.marginLeft = 8;
        br.Add(add); br.Add(ex);
        ptsCard.Add(br);
        right.Add(ptsCard);

        var cta = Row();
        cta.style.justifyContent = isPortrait ? Justify.FlexStart : Justify.FlexEnd;
        var ctaEl = PrimaryCta("Simpan & lanjut: Titik", () => Show(Page.Plan), isPortrait ? -1 : 215);
        if (isPortrait) ctaEl.style.flexGrow = 1;
        cta.Add(ctaEl);
        right.Add(cta);

        cols.Add(right);
        if (isPortrait) main.Add(cols);
        else { var pg = VScroll(); pg.style.flexGrow = 1; pg.Add(cols); main.Add(pg); }
    }

    string NextPointId()
    {
        for (char c = 'A'; c <= 'Z'; c++)
            if (!cur.points.Any(p => p.id == c.ToString())) return c.ToString();
        return "P" + (cur.points.Count + 1);
    }

    // ================================================================= 2. RENCANA TITIK (flow asli 100%)
    void BuildPlan()
    {
        var main = Frame(cur.name, "TITIK: RENCANA & OFFSET MARKER");

        if (cur.points.Count < 3)
        {
            var w = GlassCard(14);
            w.Add(L("Titik desain belum lengkap", 14, true, cWhite));
            w.Add(L("Isi minimal 3 titik desain dulu.", 11.5f, false, cMuted));
            w.Add(Space(8));
            w.Add(PrimaryCta("Ke Desain", () => Show(Page.Design), 160));
            main.Add(w);
            return;
        }

        var cols = SplitBox();

        // ---------- Panel 1: Denah blueprint gelap + kontrol offset
        var left = new VisualElement();
        SetPane(left, 1.15f, 10f);

        var planCard = GlassCard(14);
        if (isPortrait) planCard.style.height = 230; else planCard.style.flexGrow = 1;
        planCard.style.marginBottom = 8;
        Pad(planCard, 6, 6);
        // kanvas denah tetap gelap di kedua tema, jadi warnanya tidak ikut tema
        var plan = new ArConsPlanView(Hex("#8EB4FF"), Hex("#C7F25A"), Color.white);
        plan.SetData(cur);
        planCard.Add(plan);
        var cap = L("Poligon biru = bangunan · titik lime = sudut · kotak putih = marker", 9.5f, false, cMuted);
        cap.style.marginTop = 4; cap.style.marginLeft = 4; cap.style.marginBottom = 0;
        planCard.Add(cap);
        left.Add(planCard);

        var offCard = GlassCard(12);
        offCard.style.marginBottom = 0;
        Pad(offCard, 14, 10);
        var offRow = Row();
        offRow.style.justifyContent = Justify.SpaceBetween;
        var offLeft = Row();
        var offLbl = L("OFFSET (M)", 9.5f, true, cBlueSoft); offLbl.style.letterSpacing = 1.4f; offLbl.style.marginBottom = 0;
        offLeft.Add(offLbl);
        var off = NumField(cur.offsetM, v => cur.offsetM = Mathf.Clamp(v, 0.03f, 5f), 66, 3);
        off.style.marginLeft = 10; off.style.height = 30;
        offLeft.Add(off);
        offRow.Add(offLeft);

        var calc = RectBtn("Hitung posisi marker", () =>
        {
            cur.markers = ArConsGeo.OffsetMarkers(cur.points, cur.offsetM);
            cur.pairs = ArConsGeo.BuildPairs(cur.markers, null);
            cur.calibrated = false; cur.published = false;
            Show(Page.Plan);
            Toast($"{cur.markers.Count} marker dihitung. Kalibrasi perlu diulang.");
        }, cBlue, Color.white, Color.clear, 148, 30);
        offRow.Add(calc);
        offCard.Add(offRow);
        if (cur.offsetM < 1f || cur.offsetM > 2f)
            offCard.Add(WarnBox("Offset di luar rentang 1–2 m (wajar bila sedang uji meja skala kecil)."));
        left.Add(offCard);

        cols.Add(left);

        // ---------- Panel 2: Koordinat pusat marker + tombol lanjut
        var right = new VisualElement();
        SetPane(right, 1f);
        right.style.justifyContent = Justify.SpaceBetween;

        var mkCard = GlassCard(14);
        if (!isPortrait) mkCard.style.flexGrow = 1;
        mkCard.style.marginBottom = 8;
        mkCard.Add(Hd("Koordinat pusat marker (meter)"));

        var sc = isPortrait ? new VisualElement() : (VisualElement)VScroll();
        if (!isPortrait) sc.style.flexGrow = 1;
        if (cur.markers.Count == 0)
            sc.Add(L("Tekan \"Hitung posisi marker\" di atas/kiri.", 11, false, cMuted));
        else
        {
            float wXY = isPortrait ? 68 : 72, wH = isPortrait ? 54 : 58;
            var h = Row();
            h.Add(Cell("ID", 36, true)); h.Add(Cell("X", wXY, true)); h.Add(Cell("Y", wXY, true)); h.Add(Cell("H", wH, true));
            sc.Add(h);
            foreach (var m in cur.markers)
            {
                var mk = m;
                var row = Row();
                Pad(row, 0, 3);
                row.Add(Cell(mk.id, 36, false, cLime, true));
                row.Add(NumField(mk.x, v => { mk.x = v; MarkersEdited(); plan.SetData(cur); }, wXY));
                row.Add(NumField(mk.y, v => { mk.y = v; MarkersEdited(); plan.SetData(cur); }, wXY));
                row.Add(NumField(mk.h, v => { mk.h = v; MarkersEdited(); }, wH));
                sc.Add(row);
            }
            var missing = MissingInLibrary();
            if (missing == null)
                sc.Add(L("Reference Image Library belum terbaca; pastikan nama gambar sama dengan ID marker.", 10, false, cMuted));
            else if (missing.Count > 0)
                sc.Add(WarnBox("Belum ada di Reference Image Library: " + string.Join(", ", missing) + "."));
            sc.Add(L("Cetak marker nama sama persis (M01, M02, ...). Koordinat adalah posisi PUSAT marker.", 10, false, cDim));
        }
        mkCard.Add(sc);
        right.Add(mkCard);

        var cta = Row();
        cta.style.justifyContent = isPortrait ? Justify.FlexStart : Justify.FlexEnd;
        var ctaEl = PrimaryCta("Lanjut: Stakeout & kalibrasi", () => Show(Page.Calib), isPortrait ? -1 : 205);
        if (isPortrait) ctaEl.style.flexGrow = 1;
        cta.Add(ctaEl);
        right.Add(cta);

        cols.Add(right);
        main.Add(cols);
    }

    void MarkersEdited()
    {
        cur.pairs = ArConsGeo.BuildPairs(cur.markers, cur.pairs);
        cur.calibrated = false; cur.published = false;
    }

    List<string> MissingInLibrary()
    {
        var im = localizer != null ? localizer.imageManager : null;
        var lib = im != null ? im.referenceLibrary : null;
        if (lib == null) return null;
        var names = new HashSet<string>();
        for (int i = 0; i < lib.count; i++) names.Add(lib[i].name);
        return cur.markers.Where(m => !names.Contains(m.id)).Select(m => m.id).ToList();
    }

    // ================================================================= 3-4. STAKEOUT & KALIBRASI (flow asli 100%)
    void BuildCalib()
    {
        var main = Frame(cur.name, "KALIBRASI: STAKEOUT MARKER");

        if (cur.markers.Count < 2)
        {
            var w = GlassCard(14);
            w.Add(L("Marker belum ada", 14, true, cWhite));
            w.Add(L("Hitung posisi marker di layar Titik dulu (minimal 2 marker).", 11.5f, false, cMuted));
            w.Add(Space(8));
            w.Add(PrimaryCta("Ke Titik", () => Show(Page.Plan), 160));
            main.Add(w);
            return;
        }
        int expected = cur.markers.Count * (cur.markers.Count - 1) / 2;
        if (cur.pairs.Count != expected) cur.pairs = ArConsGeo.BuildPairs(cur.markers, cur.pairs);

        var cols = SplitBox();

        // ---------- Panel 1: Langkah di lapangan + Hasil kalibrasi + Kunci & publish
        var left = new VisualElement();
        SetPane(left, 0.88f, 10f);
        left.style.justifyContent = Justify.SpaceBetween;

        var c0 = GlassCard(14);
        if (!isPortrait) c0.style.flexGrow = 1;
        c0.style.marginBottom = 8;
        c0.Add(Hd("Stakeout"));
        var hint = L("Selisih antar-marker wajib ≤ Ta (" + Fmt(cur.toleranceMm, 1) + " mm)", 11.5f, false, cMuted);
        c0.Add(hint);
        c0.Add(Space(10));

        var summary = L("", 15, true, cWhite);
        var reason = L("", 12, true, cOrange); reason.style.marginTop = 4;
        var toDesign = RectBtn("Isi Ta di Desain", () => Show(Page.Design), Color.clear, cWhite, cBorderHi, -1, 44); toDesign.style.marginTop = 8; toDesign.style.alignSelf = Align.FlexStart;
        var track = new VisualElement();
        track.style.height = 3; track.style.backgroundColor = cTrack; Radius(track, 2);
        track.style.marginTop = 8; track.style.marginBottom = 8;
        var fill = new VisualElement();
        fill.style.height = 3; fill.style.width = Length.Percent(0); Radius(fill, 3);
        track.Add(fill);

        c0.Add(summary); c0.Add(track); c0.Add(reason); c0.Add(toDesign);
        if (cur.published)
        {
            var pubInfo = L("Dipublish " + cur.updatedAt, 10, false, cDim);
            pubInfo.style.marginTop = 4;
            c0.Add(pubInfo);
        }
        left.Add(c0);

        Action doPublish = () =>
        {
            cur.calibrated = true; cur.published = true;
            ProjectStore.Save(cur);
            Show(Page.Viewer);
            Toast("Project dikunci & dipublish (tersimpan di perangkat; sinkron server menyusul).");
        };
        var publish = RectBtn("Kunci & publish", doPublish, cBlue, Color.white, Color.clear, -1, 48);   // aksi utama = biru
        publish.style.flexGrow = 1;
        var pubRow = Row(); pubRow.Add(publish);
        if (!isPortrait) left.Add(pubRow);

        cols.Add(left);

        // ---------- Panel 2: Tabel jarak antar-marker (baris kotak membulat)
        var right = new VisualElement();
        SetPane(right, 1.22f);
        if (!isPortrait) right.style.marginBottom = 0;

        float wPair = isPortrait ? 50 : 62, wDes = isPortrait ? 62 : 70, wUkr = isPortrait ? 66 : 76, wDiff = isPortrait ? 52 : 62, wStat = isPortrait ? 52 : 54;
        var h = Row();
        h.style.marginBottom = 8; Pad(h, 9, 0);
        h.Add(Cell("Pasang", wPair, true));
        h.Add(Cell("Desain (m)", wDes, true));
        h.Add(Cell("Ukur (m)", wUkr, true));
        var hs = Cell("Selisih mm", wDiff, true); hs.style.unityTextAlign = TextAnchor.MiddleRight; h.Add(hs);
        var ht = Cell("Status", wStat, true); ht.style.unityTextAlign = TextAnchor.MiddleCenter; h.Add(ht);
        right.Add(h);

        var sc = isPortrait ? new VisualElement() : (VisualElement)VScroll();
        if (!isPortrait) sc.style.flexGrow = 1;
        var diffs = new List<Label>();
        var stats = new List<Label>();
        Action RefreshCalib = null;

        foreach (var pc in cur.pairs)
        {
            var pair = pc;
            var r = Row();
            r.style.backgroundColor = cGlassRow;
            Radius(r, 14); Pad(r, 9, 6);
            r.style.marginBottom = 6;
            Lift(r, cGlassRow, false);

            r.Add(Cell($"{pc.a}-{pc.b}", wPair, false, cWhite, true));
            // 4 desimal = 0,1 mm: selisih mm = (Ukur - Desain) x 1000 cocok dengan angka yang tampil
            r.Add(Cell(Fmt((float)ArConsGeo.DesignDistanceD(cur, pc), 4), wDes, false, cMuted));
            r.Add(OptNumField(pc.measured, pc.measuredM, (has, v) =>
            {
                pair.measured = has; pair.measuredM = v;
                cur.calibrated = false; cur.published = false;
                RefreshCalib();
            }, wUkr));
            var d = Cell("–", wDiff, false, cWhite);
            d.style.unityTextAlign = TextAnchor.MiddleRight;
            var s = Cell("–", wStat, false, cMuted, true);
            s.style.unityTextAlign = TextAnchor.MiddleCenter;
            Radius(s, 6); Pad(s, 3, 2);
            diffs.Add(d); stats.Add(s);
            r.Add(d); r.Add(s);
            sc.Add(r);
        }
        right.Add(sc);
        Sticky(right, h, sc);
        cols.Add(right);
        if (isPortrait) cols.Add(pubRow);
        main.Add(cols);

        RefreshCalib = () =>
        {
            int measured = 0, fail = 0;
            var failCount = new Dictionary<string, int>();
            for (int i = 0; i < cur.pairs.Count; i++)
            {
                var pc = cur.pairs[i];
                float e = ArConsGeo.PairErrorMm(cur, pc);
                if (!pc.measured || float.IsNaN(e))
                {
                    diffs[i].text = "–"; diffs[i].style.color = cDim;
                    stats[i].text = "–"; stats[i].style.color = cDim; stats[i].style.backgroundColor = Color.clear;
                    continue;
                }
                measured++;
                diffs[i].text = Fmt(e, 1);
                bool ok = Mathf.Abs(e) <= cur.toleranceMm;
                diffs[i].style.color = ok ? cLime : cOrange;
                stats[i].text = ok ? "OK" : "ULANG";
                stats[i].style.color = ok ? cOnAcc : Color.white;
                stats[i].style.backgroundColor = ok ? cLime : cOrange;
                if (!ok)
                {
                    fail++;
                    failCount[pc.a] = failCount.TryGetValue(pc.a, out int x) ? x + 1 : 1;
                    failCount[pc.b] = failCount.TryGetValue(pc.b, out int y) ? y + 1 : 1;
                }
            }

            float pct = cur.pairs.Count > 0 ? (float)measured / cur.pairs.Count * 100f : 0f;
            fill.style.width = Length.Percent(pct);
            fill.style.backgroundColor = fail > 0 ? cOrange : (measured == cur.pairs.Count ? cLime : cBlue);

            var reasons = new List<string>();
            if (measured < cur.pairs.Count)
            {
                summary.text = $"{measured}/{cur.pairs.Count} pasangan sudah diukur";
                summary.style.color = cWhite;
                reasons.Add("Ukur semua pasangan.");
            }
            else if (fail > 0)
            {
                string worst = failCount.OrderByDescending(kv => kv.Value).First().Key;
                summary.text = $"{fail} pasangan melewati Ta";
                summary.style.color = cOrange;
                reasons.Add($"Periksa / pasang ulang marker {worst} (tahap 3), lalu ukur lagi.");
            }
            else
            {
                summary.text = "Semua pasangan dalam toleransi";
                summary.style.color = cLime;
            }
            if (string.IsNullOrWhiteSpace(cur.toleranceSource))
                reasons.Add("Isi dasar standar Ta di layar Desain.");

            reason.text = string.Join("\n", reasons);
            reason.style.display = reasons.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            toDesign.style.display = string.IsNullOrWhiteSpace(cur.toleranceSource) ? DisplayStyle.Flex : DisplayStyle.None;
            SetEnabled(publish, reasons.Count == 0);
        };
        RefreshCalib();
    }

    // ================================================================= 6. VIEWER AR (adaptif Portrait & Landscape)
    void BuildViewer()
    {
        EnterViewer();

        // Tombol menu (kiri atas, 48 px) selalu ada; Reset/Keluar ada di dalam menu
        // Kiri atas: Nama project + status (bergeser ke kanan tombol menu; di portrait turun di bawah kartu akurasi)
        var topLeft = GlassCard(12);
        topLeft.style.position = Position.Absolute;
        if (isPortrait) { topLeft.style.left = 12; topLeft.style.right = 12; topLeft.style.top = 96; }
        else { topLeft.style.left = 68; topLeft.style.top = 12; topLeft.style.maxWidth = 320; }
        Pad(topLeft, 14, 10);
        var nameRow = Row();
        nameRow.Add(L(cur.name, 16, true, cWhite));
        if (cur.isExample) { var ch = Chip("CONTOH"); ch.style.marginLeft = 8; nameRow.Add(ch); }
        topLeft.Add(nameRow);
        vSubTitle = L("Menyiapkan kamera AR...", 12, false, cBlueSoft); vSubTitle.style.marginTop = 2;
        topLeft.Add(vSubTitle);
        if (!cur.published)
            { var w0 = L("Belum dikalibrasi & publish: hanya untuk uji.", 12, false, cYellow); w0.style.marginTop = 6; w0.style.marginBottom = 0; topLeft.Add(w0); }
        if (localizer == null)
            topLeft.Add(L("SiteLocalizer tidak ditemukan di scene.", 11, true, cOrange));
        app.Add(topLeft);

        // Kanan atas: indikator akurasi = elemen paling menonjol. Angka mm besar + KATA status + warna.
        var accCard = GlassCard(14);
        accCard.style.position = Position.Absolute;
        accCard.style.right = 12; accCard.style.top = 12;
        if (isPortrait) accCard.style.left = 68; else accCard.style.width = 290;
        Pad(accCard, 14, 10);
        var accHead = Row(); accHead.style.justifyContent = Justify.SpaceBetween; accHead.style.marginBottom = 4;
        accHead.Add(Cap("Akurasi saat ini")); accHead.Add(L("Ta " + Fmt(cur.toleranceMm, 1) + " mm", 12, true, cMuted));
        accHead.ElementAt(1).style.marginBottom = 0;
        accCard.Add(accHead);
        var valRow = Row();
        valRow.style.alignItems = Align.FlexEnd;
        valRow.style.justifyContent = Justify.SpaceBetween; valRow.style.flexWrap = Wrap.Wrap;
        var numRow = Row(); numRow.style.alignItems = Align.FlexEnd;
        vAccVal = Num("–", isPortrait ? 40 : 48, cWhite);
        var unit = L(" mm", 16, true, cMuted);
        unit.style.marginBottom = 9; unit.style.marginLeft = 2;
        numRow.Add(vAccVal); numRow.Add(unit);
        valRow.Add(numRow);

        // lencana status: kata + warna latar (tetap terbaca bila buta warna)
        vAccBadge = new VisualElement();
        vAccBadge.style.backgroundColor = cTrack; Radius(vAccBadge, 8); Pad(vAccBadge, 10, 5);
        vAccBadge.style.marginBottom = 6;
        vAccLabel = L("Belum terkunci", 13, true, cWhite); vAccLabel.style.letterSpacing = 0.4f;
        vAccLabel.style.marginBottom = 0;
        vAccBadge.Add(vAccLabel);
        valRow.Add(vAccBadge);
        accCard.Add(valRow);

        var accTrack = new VisualElement();
        accTrack.style.height = 6; accTrack.style.backgroundColor = cTrack; Radius(accTrack, 3);
        accTrack.style.marginTop = 4; accTrack.style.marginBottom = 4;
        vAccFill = new VisualElement();
        vAccFill.style.height = 6; vAccFill.style.width = Length.Percent(15); Radius(vAccFill, 3);
        vAccFill.style.backgroundColor = cMuted;
        accTrack.Add(vAccFill);
        accCard.Add(accTrack);

        vAccHint = L("", 12, false, cMuted);
        vAccHint.style.marginBottom = 0; vAccHint.style.marginTop = 4;
        accCard.Add(vAccHint);
        app.Add(accCard);

        // Panel detail marker (toggle lewat tombol Detail)
        vDetailBox = GlassCard(12);
        vDetailBox.style.position = Position.Absolute;
        vDetailBox.style.left = 12; vDetailBox.style.top = isPortrait ? 190 : 96;
        if (isPortrait) vDetailBox.style.right = 12; else vDetailBox.style.width = 290;
        vDetailBox.Add(L("Detail marker", 12, true, cBlueSoft));
        vDetail = L("–", 12, false, cWhite);
        vDetailBox.Add(vDetail);
        vDetailBox.style.display = DisplayStyle.None;
        app.Add(vDetailBox);

        // Toast AR
        vToastBox = GlassCard(10);
        vToastBox.style.position = Position.Absolute;
        Radius(vToastBox, 12);
        vToastBox.style.bottom = isPortrait ? 200 : 150;
        vToastBox.style.alignSelf = Align.Center;
        Pad(vToastBox, 12, 6);
        vToast = L("", 12, false, cWhite);
        vToast.style.marginBottom = 0;
        vToastBox.Add(vToast);
        vToastBox.style.display = DisplayStyle.None;
        app.Add(vToastBox);

        // Panel kontrol bawah (adaptif 1 baris di Landscape, bertumpuk di Portrait)
        var bottom = GlassCard(14);
        bottom.style.position = Position.Absolute;
        bottom.style.left = 12; bottom.style.right = 12; bottom.style.bottom = 12;
        Pad(bottom, 10, 8);

        var row1 = new VisualElement();
        row1.style.flexDirection = isPortrait ? FlexDirection.Column : FlexDirection.Row;
        if (!isPortrait) { row1.style.justifyContent = Justify.SpaceBetween; row1.style.alignItems = Align.Center; }
        row1.style.marginBottom = 6;

        // Mode tampilan (persis 3 mode asli)
        var modes = Row();
        modes.style.flexShrink = 1; modes.style.minWidth = 0; if (!isPortrait) modes.style.width = 372;
        modes.style.backgroundColor = cGlassRow; Radius(modes, 10); Pad(modes, 3, 3);
        if (isPortrait) modes.style.marginBottom = 6;
        vModeButtons.Clear();
        foreach (var m in new[] { "Struktur", "Kelistrikan", "Bangunan jadi" })
        {
            var mode = m;
            var b = RectBtn(mode, () => { viewMode = mode; ApplyMode(); RefreshModeButtons(); }, cGlassRow, cWhite, cBorder, -1, 28);
            b.userData = mode;
            b.style.fontSize = 12;
            b.style.flexGrow = 1; b.style.flexBasis = 0;
            b.style.marginRight = mode == "Bangunan jadi" ? 0 : 2; b.style.whiteSpace = WhiteSpace.NoWrap; b.style.flexShrink = 1; b.style.minWidth = 0; b.style.paddingLeft = 6; b.style.paddingRight = 6;
            vModeButtons.Add(b);
            modes.Add(b);
        }
        RefreshModeButtons();
        row1.Add(modes);

        // Slider progres
        var progWrap = Row();
        progWrap.style.flexGrow = 1; progWrap.style.flexShrink = 1; progWrap.style.minWidth = 120;
        if (!isPortrait) progWrap.style.marginLeft = 10;
        var progLabel = L($"Progres {progressPct:0}%", 12, false, cMuted);
        progLabel.style.width = 96; progLabel.style.marginBottom = 0; progLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
        var slider = new Slider(0f, 100f) { value = progressPct };
        slider.style.flexGrow = 1;
        var sliderFill = StyleSlider(slider, progressPct);
        slider.RegisterValueChangedCallback(e =>
        {
            progressPct = e.newValue;
            progLabel.text = $"Progres {progressPct:0}%";
            if (sliderFill != null) sliderFill.style.width = Length.Percent(progressPct);
            ApplyMode();
        });
        // ponytail: drag manual; Slider bawaan sering tidak menerima klik di panel ini
        bool dragging = false;
        void SetFromPointer(Vector2 lp)
        {
            float w = slider.contentRect.width; if (w <= 0) return;
            slider.value = Mathf.Clamp01((lp.x - 6f) / (w - 12f)) * 100f;
        }
        slider.style.height = 24;
        slider.RegisterCallback<PointerDownEvent>(e => { dragging = true; slider.CapturePointer(e.pointerId); SetFromPointer(e.localPosition); e.StopPropagation(); }, TrickleDown.TrickleDown);
        slider.RegisterCallback<PointerMoveEvent>(e => { if (dragging) { SetFromPointer(e.localPosition); e.StopPropagation(); } }, TrickleDown.TrickleDown);
        slider.RegisterCallback<PointerUpEvent>(e => { dragging = false; slider.ReleasePointer(e.pointerId); e.StopPropagation(); }, TrickleDown.TrickleDown);
        progWrap.Add(progLabel); progWrap.Add(slider);
        row1.Add(progWrap);
        bottom.Add(row1);

        if (buildingModelPrefab == null)
            bottom.Add(L("Model 3D belum dipasang: mode & progres belum berpengaruh.", 11, false, cMuted));

        Action<bool> applyFull = null;
        // Baris 2 = aksi. Satu tombol utama (biru): "Kunci" saat belum terkunci, "Verifikasi" setelah terkunci.
        // Reset / Kunci ulang / Keluar ada di menu (ikon 3 garis). Detail = tersier (teks abu).
        vLockNow = RectBtn("Kunci", () =>
        {
            if (localizer != null && localizer.IsLocked) Show(Page.Verify);
            else localizer?.TryLock();
        }, cBlue, Color.white, Color.clear, isPortrait ? -1 : 240, 48);
        var detail = RectBtn("Detail marker", () =>
        {
            bool show = vDetailBox.style.display.value == DisplayStyle.None;
            vDetailBox.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (show && localizer != null) vDetail.text = localizer.MarkerSummary();
        }, Color.clear, cMuted, cBorder, isPortrait ? -1 : 150, 48);

        var actRow = Row(); actRow.style.marginTop = 4;
        if (isPortrait) { detail.style.flexGrow = 1; detail.style.flexBasis = 0; vLockNow.style.flexGrow = 2; vLockNow.style.flexBasis = 0; vLockNow.style.marginLeft = 6; }
        else actRow.style.justifyContent = Justify.SpaceBetween;
        var fsBtn = RectBtn("", () => { vFull = true; applyFull?.Invoke(menuOpen); }, Color.clear, cMuted, cBorder, isPortrait ? -1 : 150, 48);
        fsBtn.tooltip = "Sembunyikan semua panel";
        fsBtn.style.flexDirection = FlexDirection.Row; fsBtn.style.alignItems = Align.Center; fsBtn.style.justifyContent = Justify.Center;
        // ikon + label sebagai anak terpisah (teks bawaan Button digambar di tengah dan menimpa ikon)
        var fsIc = new ArIcon(IconKind.Expand, 16, cMuted); fsIc.style.marginRight = 8;
        var fsTx = L("Layar penuh", 13, true, cMuted); fsTx.style.marginBottom = 0; fsTx.pickingMode = PickingMode.Ignore;
        fsBtn.Add(fsIc); fsBtn.Add(fsTx);
        if (isPortrait) { fsBtn.style.flexGrow = 1; fsBtn.style.flexBasis = 0; fsBtn.style.marginRight = 6; }
        actRow.Add(fsBtn); actRow.Add(detail); actRow.Add(vLockNow);
        bottom.Add(actRow);
        app.Add(bottom);

        // Menu terbuka ATAU layar penuh = HUD disembunyikan. Layar penuh menyisakan chip akurasi mini + tombol keluar.
        AddMenu(full => applyFull?.Invoke(full));
        Enter(topLeft, 0); Enter(accCard, 80); Enter(bottom, 160);

        // Chip akurasi mini (layar penuh): angka mm + KATA status + warna. Selalu tampil, jadi peringatan tidak hilang.
        vMini = new VisualElement();
        vMini.style.position = Position.Absolute; vMini.style.left = 12; vMini.style.top = 12;
        vMini.style.height = 44; vMini.style.justifyContent = Justify.Center;
        Radius(vMini, 10); Pad(vMini, 12, 0);
        vMiniTxt = L("–", 14, true, cWhite); vMiniTxt.style.marginBottom = 0;
        vMini.Add(vMiniTxt);
        app.Add(vMini);

        var exitFs = RectBtn("Keluar layar penuh", () => { vFull = false; applyFull?.Invoke(menuOpen); }, cGlass, cWhite, cBorder, -1, 44);
        exitFs.style.position = Position.Absolute; exitFs.style.right = 12; exitFs.style.top = 12;
        app.Add(exitFs);

        // Ketuk area kamera = tampil/sembunyi HUD. Ditambah paling awal supaya semua HUD ada di atasnya.
        var tap = new VisualElement();
        tap.style.position = Position.Absolute;
        tap.style.left = 0; tap.style.right = 0; tap.style.top = 0; tap.style.bottom = 0;
        tap.RegisterCallback<ClickEvent>(_ => { if (menuOpen) return; vFull = !vFull; applyFull?.Invoke(menuOpen); });
        app.Insert(0, tap);

        var hud = new VisualElement[] { topLeft, accCard, bottom, vToastBox };
        applyFull = menu =>
        {
            bool hide = menu || vFull;
            foreach (var h in hud) h.style.display = hide ? DisplayStyle.None : DisplayStyle.Flex;
            vMini.style.display = vFull && !menu ? DisplayStyle.Flex : DisplayStyle.None;
            exitFs.style.display = vFull && !menu ? DisplayStyle.Flex : DisplayStyle.None;
            if (menuBtn != null) menuBtn.style.display = vFull ? DisplayStyle.None : DisplayStyle.Flex;
            if (hide) vDetailBox.style.display = DisplayStyle.None;
            SetImmersive(vFull);
            SyncMini();
        };
        applyFull(menuOpen);

        nextViewerTick = 0f;
        UpdateViewer();
    }

    void EnterViewer()
    {
        if (arRoot != null && !arRoot.activeSelf) arRoot.SetActive(true);
        if (arSession != null && !arSession.enabled) arSession.enabled = true;
        if (localizer == null) return;

        MarkerPreview.Ensure(buildingModelPrefab);
        localizer.drawIMGUI = false;
        localizer.goodMm = cur.toleranceMm;
        localizer.warnMm = cur.toleranceMm * warnFactor;
        localizer.Configure(
            cur.markers.Select(m => new SiteLocalizer.SiteMarker { imageName = m.id, sitePosition = new Vector2(m.x, m.y), height = m.h }).ToList(),
            cur.points.Select(p => new SiteLocalizer.SitePoint { id = p.id, sitePosition = new Vector2(p.x, p.y), height = p.h }).ToList());

        if (buildingModelPrefab != null && modelInstance == null && localizer.siteContent != null)
            modelInstance = Instantiate(buildingModelPrefab, localizer.siteContent, false);
#if UNITY_EDITOR
        // Preview Editor saja (tanpa marker/HP): tampilkan model 10 m di depan kamera. Tidak ikut build.
        if (!localizer.IsLocked && localizer.siteContent != null && Camera.main != null)
        {
            var c = Camera.main.transform;
            var rot = Quaternion.Euler(0, c.eulerAngles.y, 0);
            localizer.siteContent.SetPositionAndRotation(c.position + rot * new Vector3(0, -1.6f, 12f) - rot * new Vector3(5f, 0, 2.5f), rot);
            localizer.siteContent.gameObject.SetActive(true);
        }
#endif
        ApplyMode();
    }

    void LeaveViewer()
    {
        vMini = null; vMiniTxt = null;
        if (arSession != null) arSession.enabled = false;
        if (arRoot != null) arRoot.SetActive(false);
    }

    // Ekspor semua layar ke PNG (dipanggil menu ARCons > 5. Ekspor semua UI ke PNG, saat Play).
    // Ukuran/orientasi = ukuran Game view saat ini. Jalankan sekali per orientasi (portrait / landscape).
    public void ExportAllPng() { StartCoroutine(ExportAllRoutine()); }

    System.Collections.IEnumerator ExportAllRoutine()
    {
        var proj = cur;
        if (proj == null)
        {
            var all = ProjectStore.LoadAll();
            if (all.Count == 0) { Toast("Buat satu project dulu (Beranda), lalu ekspor."); yield break; }
            proj = all[0];
        }
        string dir = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "UI_Export");
        System.IO.Directory.CreateDirectory(dir);
        string tag = (isPortrait ? "portrait" : "landscape") + $"_{Screen.width}x{Screen.height}";
        var keepPage = page; bool keepFull = vFull; bool keepMenu = menuOpen;
        menuOpen = false;
        var steps = new (Page p, bool full, string name)[]
        {
            (Page.Home, false, "1_beranda"), (Page.Design, false, "2_desain"), (Page.Plan, false, "3_titik"),
            (Page.Calib, false, "4_kalibrasi"), (Page.Viewer, false, "5_viewer"), (Page.Viewer, true, "6_viewer_layar_penuh"),
            (Page.Verify, false, "7_verifikasi"),
        };
        foreach (var st in steps)
        {
            vFull = st.full;
            cur = st.p == Page.Home ? null : proj;   // BuildHome mengosongkan cur; layar project butuh cur
            Show(st.p);
            yield return new WaitForSecondsRealtime(0.9f);   // tunggu animasi masuk selesai
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(dir, $"ARCons_{tag}_{st.name}.png");
            ScreenCapture.CaptureScreenshot(path);
            yield return null; yield return null;
        }
        vFull = keepFull; menuOpen = keepMenu; SetImmersive(false);
        cur = keepPage == Page.Home ? null : proj;
        Show(keepPage);
        Debug.Log("[ARCons] UI diekspor ke: " + dir);
    }

    // Salin angka/kata/warna kartu akurasi ke chip mini (layar penuh)
    void SyncMini()
    {
        if (vMini == null || vAccVal == null) return;
        vMiniTxt.text = $"{vAccVal.text} mm · {vAccLabel.text}";
        vMini.style.backgroundColor = vAccBadge.resolvedStyle.backgroundColor;
        vMiniTxt.style.color = vAccLabel.resolvedStyle.color;
    }

    void UpdateViewer()
    {
        if (vAccVal == null) return;
        if (localizer == null)
        {
            vAccVal.text = "–"; vAccLabel.text = "AR tidak aktif"; vAccHint.text = "";
            return;
        }

        bool locked = localizer.IsLocked;
        // Status = angka mm + KATA + warna (kata wajib: warna saja tidak cukup).
        void SetStatus(string word, string hint, Color bg, Color fg, float fillPct)
        {
            vAccLabel.text = word; vAccLabel.style.color = fg;
            vAccBadge.style.backgroundColor = bg;
            vAccHint.text = hint;
            vAccFill.style.width = Length.Percent(fillPct);
            vAccFill.style.backgroundColor = bg;
        }
        if (localizer.IsLockPending)
        {
            vSubTitle.text = "Membuat anchor...";
            vAccVal.text = "…";
            SetStatus("Mengunci", "Tahan perangkat diam sebentar", cBlueChip, cWhite, 50f);
        }
        else if (!locked)
        {
            vSubTitle.text = $"Siap {localizer.ReadyMarkerCount}/{localizer.MarkerCount} marker · jarak maks {Fmt(localizer.maxCameraDistance, 1)} m";
            vAccVal.text = "–";
            SetStatus("Belum terkunci", "Arahkan kamera ke marker, lalu tekan Kunci",
                cTrack, cWhite, localizer.MarkerCount > 0 ? (float)localizer.ReadyMarkerCount / localizer.MarkerCount * 100f : 0f);
            vAccFill.style.backgroundColor = cBlue;
        }
        else
        {
            float acc = localizer.CurrentAccuracyMm(out bool live);
            Color col; string word, hint; float fillPct;
            if (float.IsNaN(acc)) { col = cTrack; word = "Belum terukur"; hint = "akurasi belum bisa dihitung"; fillPct = 20f; }
            else if (acc <= localizer.goodMm) { col = cLime; word = "Baik"; hint = "layak patokan (≤ Ta)"; fillPct = Mathf.Clamp(100f - (acc / Mathf.Max(1f, localizer.goodMm)) * 25f, 65f, 100f); }
            else if (acc <= localizer.warnMm) { col = cYellow; word = "Waspada"; hint = "hanya visualisasi, di atas Ta"; fillPct = 50f; }
            else { col = cOrange; word = "Buruk"; hint = "kunci ulang lewat menu"; fillPct = 22f; }

            vSubTitle.text = $"{localizer.LockNote} · RMS {Fmt(localizer.LockRmsMm, 1)} mm · {(live ? "drift marker terlihat" : "residu saat kunci")}";
            vAccVal.text = float.IsNaN(acc) ? "–" : "±" + Fmt(acc, acc < 10f ? 1 : 0);
            SetStatus(word, hint, col, float.IsNaN(acc) ? cWhite : cOnAcc, fillPct);
        }

        if (vDetailBox != null && vDetailBox.style.display.value == DisplayStyle.Flex)
            vDetail.text = localizer.MarkerSummary();

        string t = localizer.CurrentToast;
        if (vToastBox != null)
        {
            vToastBox.style.display = string.IsNullOrEmpty(t) || menuOpen ? DisplayStyle.None : DisplayStyle.Flex;
            if (!string.IsNullOrEmpty(t)) vToast.text = t;
        }

        // satu tombol utama: Kunci -> Verifikasi
        vLockNow.text = locked ? "Verifikasi" : localizer.IsLockPending ? "Mengunci…" : "Kunci";
        SetEnabled(vLockNow, locked || (!localizer.IsLockPending && localizer.ReadyMarkerCount > 0));
    }

    void ApplyMode()
    {
        if (modelInstance == null) return;
        var t = modelInstance.transform;
        SetLayer(t, "Struktur", viewMode == "Struktur" || viewMode == "Kelistrikan");
        SetLayer(t, "Kelistrikan", viewMode == "Kelistrikan");
        SetLayer(t, "BangunanJadi", viewMode == "Bangunan jadi");
    }

    void SetLayer(Transform root, string name, bool on)
    {
        var layer = root.Find(name);
        if (layer == null) return;
        layer.gameObject.SetActive(on);
        if (!on) return;
        int n = layer.childCount;
        int show = Mathf.RoundToInt(n * progressPct / 100f);
        for (int i = 0; i < n; i++) layer.GetChild(i).gameObject.SetActive(i < show);
    }

    void RefreshModeButtons()
    {
        foreach (var b in vModeButtons)
        {
            bool on = (string)b.userData == viewMode;
            b.style.backgroundColor = on ? cActiveBg : Color.clear;
            b.style.color = on ? cActiveFg : cMuted;
        }
    }

    // ================================================================= 7. VERIFIKASI AS-BUILT (flow asli, kotak membulat rapi)
    void BuildVerify()
    {
        var main = Frame($"{cur.name} · Ta {Fmt(cur.toleranceMm, 1)} mm", "VERIFIKASI AS-BUILT");

        if (cur.points.Count == 0)
        {
            var w = GlassCard(14);
            w.Add(L("Belum ada titik desain", 14, true, cWhite));
            w.Add(Space(6));
            w.Add(PrimaryCta("Ke Desain", () => Show(Page.Design), 160));
            main.Add(w);
            return;
        }

        foreach (var p in cur.points)
            if (!cur.asBuilt.Any(r => r.pointId == p.id)) cur.asBuilt.Add(new AsBuiltRow { pointId = p.id });

        var cols = SplitBox();

        // ---------- Panel 1: Ringkasan statistik galat + Ekspor CSV & Salin CSV
        // landscape: kolom ini scroll sendiri (kolom kanan juga scroll; keduanya sejajar, bukan bersarang)
        var left = isPortrait ? new VisualElement() : (VisualElement)VScroll();
        SetPane(left, 0.92f, 10f);

        var sumCard = new VisualElement(); Pad(sumCard, 2, 2);
        sumCard.style.marginBottom = 10;

        // lencana PASS/FAIL besar (kata + warna) + lencana CONTOH bila data contoh
        var vRow = Row(); vRow.style.alignItems = Align.Center; vRow.style.marginBottom = 8;
        var verdictBadge = new VisualElement();
        Radius(verdictBadge, 8); Pad(verdictBadge, 14, 6);
        verdictBadge.style.backgroundColor = cTrack;
        var verdict = L("", 18, true, cWhite); verdict.style.marginBottom = 0; verdict.style.letterSpacing = 1.5f;
        verdictBadge.Add(verdict);
        vRow.Add(verdictBadge);
        if (cur.isExample) { var ch = Chip("CONTOH"); ch.style.marginLeft = 10; vRow.Add(ch); }
        sumCard.Add(vRow);
        var verdictNote = L("", 12, false, cMuted); verdictNote.style.marginBottom = 16;
        sumCard.Add(verdictNote);
        if (cur.isExample)
        {
            var exNote = L("Angka berasal dari data CONTOH, bukan hasil uji proyek.", 12, true, cYellow);
            exNote.style.marginBottom = 8;
            sumCard.Add(exNote);
        }

        var bigRow = Row();
        bigRow.style.justifyContent = Justify.SpaceBetween;
        bigRow.style.marginBottom = 16;
        var numTotal = BigStat(bigRow, "0", "dicek", cWhite);
        var numPass  = BigStat(bigRow, "0", "lolos Ta", cLime);
        var numFail  = BigStat(bigRow, "0", "melebihi", cOrange);
        foreach (var bx in bigRow.Children()) { bx.style.flexBasis = 0; }
        sumCard.Add(bigRow);

        var ratioBar = Row();
        ratioBar.style.height = 3; ratioBar.style.backgroundColor = cTrack; Radius(ratioBar, 3);
        ratioBar.style.overflow = Overflow.Hidden;
        ratioBar.style.marginBottom = 24;
        var barPass = new VisualElement(); barPass.style.height = 3; barPass.style.backgroundColor = cBlue;
        var barFail = new VisualElement(); barFail.style.height = 3; barFail.style.backgroundColor = cOrange;
        ratioBar.Add(barPass); ratioBar.Add(barFail);
        sumCard.Add(ratioBar);

        // statistik lengkap galat (jarak 2D per titik): n, rata-rata, SD, maks, RMSE, Ta
        var grid = Row(); grid.style.flexWrap = Wrap.Wrap; grid.style.marginBottom = 8;
        var statVals = new List<Label>();
        Label StatCell(string name)
        {
            var c = new VisualElement(); c.style.width = Length.Percent(33.3f); c.style.marginBottom = 16;
            c.Add(Cap(name)); c.ElementAt(0).style.marginBottom = 4;
            var v = Num("–", 22, cDim); statVals.Add(v);
            c.Add(v); grid.Add(c);
            return v;
        }
        var sN = StatCell("n titik"); var sMean = StatCell("Rata-rata · mm"); var sSd = StatCell("SD · mm");
        var sMax = StatCell("Maks · mm"); var sRmse = StatCell("RMSE · mm"); var sTa = StatCell("Ta · mm");
        sumCard.Add(grid);

        // bar "Maks X mm dari Ta Y mm": garis putih = batas Ta
        var maxLine = L("", 12, true, cWhite); maxLine.style.marginBottom = 4;
        var maxTrack = new VisualElement();
        maxTrack.style.height = 10; maxTrack.style.backgroundColor = cTrack; Radius(maxTrack, 4);
        maxTrack.style.marginBottom = 6;
        var maxFill = new VisualElement(); maxFill.style.height = 10; Radius(maxFill, 4);
        maxFill.style.width = Length.Percent(0);
        var taTick = new VisualElement();
        taTick.style.position = Position.Absolute; taTick.style.top = -3; taTick.style.height = 16; taTick.style.width = 2;
        taTick.style.backgroundColor = cWhite;
        maxTrack.Add(maxFill); maxTrack.Add(taTick);
        sumCard.Add(maxLine); sumCard.Add(maxTrack);
        left.Add(sumCard);

        // Ekspor / Salin: ekspor = aksi utama (biru), salin = sekunder (putih/outline)
        var exportBox = new VisualElement();
        var help = L("Ekspor CSV menyimpan file .csv di perangkat. Salin CSV menyalin isinya ke clipboard untuk ditempel (WhatsApp/Excel).", 12, false, cMuted);
        help.style.marginBottom = 8;
        exportBox.Add(help);

        var pathBox = new VisualElement();
        pathBox.style.display = DisplayStyle.None;
        pathBox.style.backgroundColor = cGlassRow; Radius(pathBox, 10); Pad(pathBox, 10, 8);
        pathBox.style.marginBottom = 8;
        var pathLabel = L("", 12, false, cWhite);
        pathLabel.style.whiteSpace = WhiteSpace.Normal;
        pathLabel.selection.isSelectable = true;   // path bisa disalin
        string exportedDir = null;
        // ponytail: OpenURL file:// jalan di Windows/Mac/Linux & Editor; di HP pakai Salin CSV (persistentDataPath tidak bisa dibuka)
        var openDir = RectBtn("Buka folder", () => { if (exportedDir != null) Application.OpenURL("file:///" + exportedDir.Replace('\\', '/')); },
            Color.white, cInk, cBorderHi, -1, 44);
        pathBox.Add(pathLabel); pathBox.Add(openDir);
        exportBox.Add(pathBox);

        Action doExport = () =>
        {
            try
            {
                ProjectStore.Save(cur);
                string path = CsvExport.ExportVerification(cur, AccuracyStats.Compute(cur));
                exportedDir = System.IO.Path.GetDirectoryName(path);
                pathLabel.text = "CSV tersimpan di:\n" + path;
                openDir.style.display = DisplayStyle.Flex;
                pathBox.style.display = DisplayStyle.Flex;
                Debug.Log("[ARCons] CSV: " + path);
                Toast("CSV tersimpan: " + System.IO.Path.GetFileName(path));
            }
            catch (Exception ex)
            {
                // gagal tulis (izin / disk): jangan diam, tampilkan alasan
                exportedDir = null;
                pathLabel.text = "Gagal menyimpan CSV: " + ex.Message + "\nCoba Salin CSV.";
                openDir.style.display = DisplayStyle.None;
                pathBox.style.display = DisplayStyle.Flex;
            }
        };
        var btnRow = Row();
        var expBtn = RectBtn("Ekspor CSV", doExport, cBlue, Color.white, Color.clear, -1, 48);
        expBtn.style.flexGrow = 1;
        var copyBtn = RectBtn("Salin CSV", () =>
        {
            ProjectStore.Save(cur);
            GUIUtility.systemCopyBuffer = CsvExport.BuildVerificationCsv(cur, AccuracyStats.Compute(cur));
            Toast("CSV disalin ke clipboard (siap tempel ke WhatsApp/Excel).");
        }, Color.white, cInk, cBorderHi, -1, 48);
        copyBtn.style.flexGrow = 1; copyBtn.style.marginLeft = 10;
        btnRow.Add(expBtn); btnRow.Add(copyBtn);
        exportBox.Add(btnRow);
        if (!isPortrait) left.Add(exportBox);
        cols.Add(left);

        // ---------- Panel 2: Hasil ukur (meter) — baris kotak membulat rapi
        var right = new VisualElement();
        SetPane(right, 1.18f);
        if (!isPortrait) right.style.marginBottom = 0;

        float wInfo = isPortrait ? 64 : 76, wIn = isPortrait ? 62 : 70;
        var hdr = Row();
        hdr.style.marginBottom = 8; Pad(hdr, 10, 0); hdr.style.paddingBottom = 4;
        hdr.Add(Cell("TITIK", wInfo + 28, true));
        hdr.Add(Cell("X UKUR", wIn, true));
        hdr.Add(Cell("Y UKUR", wIn, true));
        var hd = Cell("GALAT", 0, true); hd.style.width = StyleKeyword.Auto; hd.style.flexGrow = 1; hd.style.unityTextAlign = TextAnchor.MiddleRight;
        hdr.Add(hd);
        right.Add(hdr);

        var sc = isPortrait ? new VisualElement() : (VisualElement)VScroll();
        if (!isPortrait) sc.style.flexGrow = 1;
        var dLabels = new List<Label>();
        var statusBoxes = new List<VisualElement>();
        Action RefreshVerify = null;

        foreach (var p in cur.points)
        {
            var m = cur.asBuilt.First(a => a.pointId == p.id);
            var row = Row();
            row.style.backgroundColor = cGlassRow;
            Radius(row, 12); Pad(row, 10, 8);
            row.style.marginBottom = 6;
            Lift(row, cGlassRow, false);

            var stBox = new VisualElement();
            stBox.style.width = 22; stBox.style.height = 22;
            stBox.style.marginRight = 6;
            stBox.style.alignItems = Align.Center; stBox.style.justifyContent = Justify.Center;
            statusBoxes.Add(stBox);
            row.Add(stBox);

            var ptInfo = new VisualElement();
            ptInfo.style.width = wInfo;
            var idL = L($"Titik {p.id}", 13, true, cWhite); idL.style.marginBottom = 2;
            var renL = L($"{Fmt(p.x, 2)} · {Fmt(p.y, 2)}", 11, false, cMuted); renL.style.marginBottom = 0;
            ptInfo.Add(idL); ptInfo.Add(renL);
            row.Add(ptInfo);

            bool hasX = m.filled, hasY = m.filled;
            row.Add(OptNumField(m.filled, m.xM, (has, v) => { hasX = has; m.xM = v; m.filled = hasX && hasY; RefreshVerify(); }, wIn));
            row.Add(OptNumField(m.filled, m.yM, (has, v) => { hasY = has; m.yM = v; m.filled = hasX && hasY; RefreshVerify(); }, wIn));

            var d = L("–", 13, true, cDim);
            d.style.flexGrow = 1; d.style.unityTextAlign = TextAnchor.MiddleRight; d.style.marginBottom = 0; d.style.marginRight = 0;
            dLabels.Add(d);
            row.Add(d);
            sc.Add(row);
        }
        right.Add(sc);
        Sticky(right, hdr, sc);
        cols.Add(right);
        if (isPortrait) cols.Add(exportBox);
        main.Add(cols);

        RefreshVerify = () =>
        {
            var s = AccuracyStats.Compute(cur);
            int passCount = 0, failCount = 0;
            for (int i = 0; i < s.rows.Count && i < dLabels.Count; i++)
            {
                float d = s.rows[i].dMm;
                statusBoxes[i].Clear();
                if (float.IsNaN(d))
                {
                    dLabels[i].text = "–"; dLabels[i].style.color = cDim;
                    statusBoxes[i].Add(StatusSquare(cDim, false, false));
                    continue;
                }
                bool ok = d <= s.taMm;
                if (ok) passCount++; else failCount++;
                dLabels[i].text = Fmt(d, 1) + " mm";
                dLabels[i].style.color = ok ? cWhite : cOrange;
                statusBoxes[i].Add(StatusSquare(ok ? cLime : cOrange, ok, !ok));
            }

            numTotal.text = s.n.ToString(CultureInfo.InvariantCulture);
            numPass.text = passCount.ToString(CultureInfo.InvariantCulture);
            numFail.text = failCount.ToString(CultureInfo.InvariantCulture);

            float pPct = s.n > 0 ? (float)passCount / s.n * 100f : 0f;
            float fPct = s.n > 0 ? (float)failCount / s.n * 100f : 0f;
            barPass.style.width = Length.Percent(pPct);
            barFail.style.width = Length.Percent(fPct);

            sN.text = s.n.ToString(CultureInfo.InvariantCulture);
            sMean.text = Fmt(s.meanMm, 1); sSd.text = Fmt(s.sdMm, 1);
            sMax.text = Fmt(s.maxMm, 1); sRmse.text = Fmt(s.rmseMm, 1); sTa.text = Fmt(s.taMm, 1);
            foreach (var sv in statVals) sv.style.color = sv.text == "–" ? cDim : cWhite;

            if (s.n == 0)
            {
                verdict.text = "BELUM ADA DATA"; verdict.style.color = cWhite; verdictBadge.style.backgroundColor = cTrack;
                verdictNote.text = "Isi X/Y ukur minimal satu titik.";
                maxLine.text = $"Maks – dari Ta {Fmt(s.taMm, 1)} mm";
                maxFill.style.width = Length.Percent(0);
                taTick.style.left = Length.Percent(66f);
            }
            else
            {
                bool pass = s.Pass;
                Color vc = pass ? cLime : cOrange;
                verdict.text = pass ? "PASS" : "FAIL"; verdict.style.color = cOnAcc; verdictBadge.style.backgroundColor = vc;
                verdictNote.text = pass ? "Galat maks tidak melebihi Ta." : "Galat maks melebihi Ta.";
                maxLine.text = $"Maks {Fmt(s.maxMm, 1)} mm dari Ta {Fmt(s.taMm, 1)} mm";
                float scale = Mathf.Max(s.taMm * 1.5f, s.maxMm);   // skala bar: sampai 1,5 x Ta atau maks
                maxFill.style.width = Length.Percent(Mathf.Clamp01(s.maxMm / scale) * 100f);
                maxFill.style.backgroundColor = vc;
                taTick.style.left = Length.Percent(Mathf.Clamp01(s.taMm / scale) * 100f);
            }
        };
        RefreshVerify();
    }

    // ================================================================= komponen UI (semua kotak membulat rapi, tanpa oval)
    static Color Hex(string h, float a = 1f)
    {
        ColorUtility.TryParseHtmlString(h, out var c);
        c.a = a;
        return c;
    }

    static Font fReg, fBold, fLight;
    static Label L(string t, float size = 12.5f, bool bold = false, Color? color = null)
    {
        var l = new Label(t);
        if (bold && fBold != null) l.style.unityFont = fBold;
        size = size < 10f ? 10f : (size > 11f && size < 12f ? 12f : size);   // keterbacaan: label >= 11, isi >= 12
        l.style.fontSize = size;
        l.style.color = color ?? cWhite;
        l.style.unityFontStyleAndWeight = bold && fBold == null ? FontStyle.Bold : FontStyle.Normal;
        l.style.whiteSpace = WhiteSpace.Normal;
        l.style.marginBottom = 2;
        l.style.paddingLeft = 0; l.style.paddingRight = 0; l.style.paddingTop = 0; l.style.paddingBottom = 0;
        return l;
    }

    // Angka besar: Jost Light (kontras dengan label Bold). ponytail: tanpa file Light -> Regular.
    static Label Num(string t, float size, Color? color = null)
    {
        var l = L(t, size, false, color);
        if (fLight != null) l.style.unityFont = fLight;
        l.style.marginBottom = 0; l.style.whiteSpace = WhiteSpace.NoWrap;
        return l;
    }

    // Label kapital kecil: 10 px, jarak huruf lebar (hierarki lewat bentuk, bukan ukuran acak)
    static Label Cap(string t, Color? color = null)
    {
        var l = L(t.ToUpperInvariant(), 10f, true, color ?? cMuted);
        l.style.letterSpacing = 1.2f; l.style.marginBottom = 0; l.style.whiteSpace = WhiteSpace.NoWrap;
        return l;
    }

    // Lencana kecil beroutline kuning: penanda data CONTOH
    static VisualElement Chip(string text)
    {
        var c = new VisualElement();
        Border(c, 1, cYellow); Radius(c, 6); Pad(c, 7, 2);
        var l = L(text, 11, true, cYellow);
        l.style.marginBottom = 0; l.style.letterSpacing = 1f;
        c.Add(l);
        return c;
    }

    // Judul kartu: kapital kecil, jarak huruf lebar, biru lembut
    static Label Hd(string t)
    {
        var l = L(t.ToUpperInvariant(), 9.5f, true, cBlueSoft);
        l.style.letterSpacing = 1.4f; l.style.marginBottom = 4;
        return l;
    }

    static Label Cell(string t, float w, bool header = false, Color? col = null, bool bold = false)
    {
        var l = L(t, header ? 10f : 12f, header || bold, col ?? (header ? cMuted : cWhite));   // header 11 px abu (kontras >= 4,5:1)
        l.style.width = w; l.style.marginBottom = 0;
        l.style.marginLeft = 0; l.style.marginRight = 0;
        if (header) l.style.letterSpacing = 1.2f;
        l.style.unityTextAlign = TextAnchor.MiddleLeft;
        return l;
    }

    static Label BigStat(VisualElement parent, string val, string sub, Color col)
    {
        var box = new VisualElement();
        box.style.flexGrow = 1;
        var v = Num(val, 34, col);
        v.style.marginBottom = 2;
        var s = Cap(sub);
        box.Add(v); box.Add(s);
        parent.Add(box);
        return v;
    }

    static VisualElement Row()
    {
        var r = new VisualElement();
        r.style.flexDirection = FlexDirection.Row;
        r.style.alignItems = Align.Center;
        return r;
    }

    static VisualElement Space(float h) { var v = new VisualElement(); v.style.height = h; return v; }

    static ScrollView VScroll()
    {
        var sv = new ScrollView(ScrollViewMode.Vertical);
        sv.verticalScrollerVisibility = ScrollerVisibility.Auto;
        sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        var vs = sv.verticalScroller;
        vs.style.width = 10; vs.style.marginLeft = 4;
        vs.lowButton.style.display = DisplayStyle.None; vs.highButton.style.display = DisplayStyle.None;
        var tk = vs.Q("unity-tracker"); if (tk != null) { tk.style.backgroundColor = Color.clear; NoBorder(tk); }
        var dg = vs.Q("unity-dragger"); if (dg != null) { dg.style.backgroundColor = cTrack; dg.style.width = 6; dg.style.marginLeft = 2; Radius(dg, 3); NoBorder(dg); }
        return sv;
    }

    static VisualElement GlassCard(float radius = 14)
    {
        var c = new VisualElement();
        c.style.backgroundColor = cGlass;
        Radius(c, radius + 4f);
        Pad(c, 16, 14);
        return c;
    }

    static VisualElement FieldBox(string label, VisualElement input)
    {
        var c = new VisualElement();
        c.style.backgroundColor = cGlassInput;
        Radius(c, 12);
        Pad(c, 12, 7);
        c.style.marginBottom = 6;
        var lbl = L(label, 9.5f, false, cMuted);
        lbl.style.marginBottom = 1;
        c.Add(lbl);
        c.Add(input);
        return c;
    }

    static VisualElement BrandBadge(string text, Action onClick = null)
    {
        var p = Row();
        if (onClick != null) { Tactile(p); p.RegisterCallback<ClickEvent>(_ => onClick()); }
        p.style.alignSelf = Align.FlexStart;
        p.style.backgroundColor = cGlass;
        Radius(p, 10);
        Pad(p, 12, 6);
        p.Add(new ArIcon(IconKind.Logo, 14, cWhite));
        var l = L(text, 11.5f, true, cWhite);
        l.style.marginLeft = 7; l.style.marginBottom = 0;
        p.Add(l);
        return p;
    }

    static VisualElement PrimaryCta(string text, Action onClick, float width = 160)
    {
        var r = Row();
        var btn = RectBtn(text, onClick, cBlue, Color.white, Color.clear, width, 44);   // biru = aksi utama
        if (width < 0) btn.style.flexGrow = 1;
        r.Add(btn);
        return r;
    }

    static Button RectBtn(string text, Action onClick, Color bg, Color fg, Color border, float width = -1, float height = 34)
    {
        var b = new Button(onClick) { text = text };
        Radius(b, 12);
        Tactile(b);
        if (border.a > 0.01f) Border(b, 1, border); else NoBorder(b);   // putih/outline = sekunder
        b.style.backgroundColor = bg;
        b.style.color = fg;
        b.style.height = Mathf.Max(height, 44f);   // target sentuh >= 44 (ponytail: 48 penuh bila ruang cukup)
        if (width > 0) b.style.width = width;
        b.style.fontSize = 13;
        b.style.unityFontStyleAndWeight = FontStyle.Bold;
        b.style.marginLeft = 0; b.style.marginRight = 0; b.style.marginTop = 0; b.style.marginBottom = 0;
        b.style.paddingLeft = 12; b.style.paddingRight = 12;
        return b;
    }

    static Button SquareIconBtn(IconKind icon, float size, Color bg, Color fg, Color border, Action onClick)
    {
        var b = new Button(onClick) { text = "" };
        size = Mathf.Max(size, 44f);
        b.style.width = size; b.style.height = size;
        Radius(b, 12);
        Tactile(b);
        b.style.backgroundColor = bg;
        NoBorder(b);
        b.style.marginLeft = 0; b.style.marginRight = 0; b.style.marginTop = 0; b.style.marginBottom = 0;
        b.style.paddingLeft = 0; b.style.paddingRight = 0; b.style.paddingTop = 0; b.style.paddingBottom = 0;
        b.style.alignItems = Align.Center; b.style.justifyContent = Justify.Center;
        b.Add(new ArIcon(icon, size * 0.48f, fg));
        return b;
    }

    static void Anim(VisualElement e, params string[] props)
    {
        var l = new List<StylePropertyName>();
        foreach (var p in props) l.Add(new StylePropertyName(p));
        e.style.transitionProperty = l;
        e.style.transitionDuration = new List<TimeValue> { new TimeValue(0.16f, TimeUnit.Second) };
    }

    // Transisi dengan durasi + easing sendiri
    static void AnimMs(VisualElement e, float sec, EasingMode ease, params string[] props)
    {
        var l = new List<StylePropertyName>();
        foreach (var p in props) l.Add(new StylePropertyName(p));
        e.style.transitionProperty = l;
        e.style.transitionDuration = new List<TimeValue> { new TimeValue(sec, TimeUnit.Second) };
        e.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(ease) };
    }

    // Pop up konfirmasi: latar gelap + kartu membesar dengan pantulan kecil
    void Popup(string title, string msg, string okText, Action onOk)
    {
        var scrim = new VisualElement();
        scrim.style.position = Position.Absolute;
        scrim.style.left = 0; scrim.style.right = 0; scrim.style.top = 0; scrim.style.bottom = 0;
        scrim.style.backgroundColor = cScrim;
        scrim.style.alignItems = Align.Center; scrim.style.justifyContent = Justify.Center;
        scrim.style.opacity = 0f;
        AnimMs(scrim, 0.2f, EasingMode.EaseOut, "opacity");

        var card = GlassCard(10);
        card.style.backgroundColor = cGlassStrong;
        card.style.width = 300; card.style.maxWidth = Length.Percent(90);
        card.style.opacity = 0f; card.style.scale = new Scale(new Vector3(0.86f, 0.86f, 1f));
        card.style.translate = new Translate(0, 10);
        AnimMs(card, 0.32f, EasingMode.EaseOutBack, "scale", "opacity", "translate");
        var t = L(title, 15, true, cWhite); t.style.marginBottom = 4;
        var m = L(msg, 12, false, cMuted); m.style.marginBottom = 14;
        card.Add(t); card.Add(m);

        Action close = () =>
        {
            scrim.style.opacity = 0f; card.style.opacity = 0f; card.style.scale = new Scale(new Vector3(0.94f, 0.94f, 1f));
            scrim.schedule.Execute(() => scrim.RemoveFromHierarchy()).StartingIn(220);
        };
        var row = Row(); row.style.justifyContent = Justify.FlexEnd;
        var no = RectBtn("Batal", close, Color.clear, cMuted, Color.clear, 80, 44);
        var ok = RectBtn(okText, () => { close(); onOk(); }, cOrange, Color.white, Color.clear, 96, 44);
        ok.style.marginLeft = 6;
        row.Add(no); row.Add(ok); card.Add(row);
        scrim.Add(card);
        scrim.RegisterCallback<ClickEvent>(e => { if (e.target == scrim) close(); });
        app.Add(scrim);
        scrim.schedule.Execute(() =>
        {
            scrim.style.opacity = 1f; card.style.opacity = 1f;
            card.style.scale = new Scale(Vector3.one); card.style.translate = new Translate(0, 0);
        }).StartingIn(30);
    }

    // Hover: kartu naik sedikit dan lebih terang; tekan: mengecil
    static void Lift(VisualElement e, Color rest, bool grow = true)
    {
        if (!grow)
        {
            Color h2 = Color.Lerp(rest, Color.white, 0.06f); h2.a = Mathf.Max(rest.a, 0.9f);
            Anim(e, "background-color");
            e.RegisterCallback<PointerEnterEvent>(_ => e.style.backgroundColor = h2);
            e.RegisterCallback<PointerLeaveEvent>(_ => e.style.backgroundColor = rest);
            return;
        }
        Color hot = Color.Lerp(rest, Color.white, 0.07f); hot.a = Mathf.Max(rest.a, 0.9f);
        Anim(e, "background-color", "scale");
        e.RegisterCallback<PointerEnterEvent>(_ => { e.style.backgroundColor = hot; e.style.scale = new Scale(new Vector3(1.012f, 1.012f, 1f)); });
        e.RegisterCallback<PointerLeaveEvent>(_ => { e.style.backgroundColor = rest; e.style.scale = new Scale(Vector3.one); });
        e.RegisterCallback<PointerDownEvent>(_ => e.style.scale = new Scale(new Vector3(0.99f, 0.99f, 1f)));
        e.RegisterCallback<PointerUpEvent>(_ => e.style.scale = new Scale(new Vector3(1.012f, 1.012f, 1f)));
    }

    // Muncul halus: fade + naik 14 px, berurutan
    static void Enter(VisualElement e, long delayMs)
    {
        e.style.opacity = 0f; e.style.translate = new Translate(0, 14);
        Anim(e, "opacity", "translate");
        e.schedule.Execute(() => { e.style.opacity = 1f; e.style.translate = new Translate(0, 0); }).StartingIn(60 + delayMs);
    }

    // Umpan balik sentuh: tombol mengecil sedikit saat ditekan
    static void Tactile(VisualElement b)
    {
        Anim(b, "scale", "background-color");
        b.RegisterCallback<PointerEnterEvent>(_ => b.style.scale = new Scale(new Vector3(1.03f, 1.03f, 1f)));
        b.RegisterCallback<PointerDownEvent>(_ => b.style.scale = new Scale(new Vector3(0.97f, 0.97f, 1f)));
        b.RegisterCallback<PointerUpEvent>(_ => b.style.scale = new Scale(new Vector3(1.03f, 1.03f, 1f)));
        b.RegisterCallback<PointerLeaveEvent>(_ => b.style.scale = new Scale(Vector3.one));
    }

    static VisualElement StatusSquare(Color col, bool check, bool alert)
    {
        var d = new VisualElement();
        d.style.width = 22; d.style.height = 22;
        Radius(d, 6);
        d.style.backgroundColor = check || alert ? col : Color.clear;
        if (!check && !alert) Border(d, 1.5f, col);
        d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center;
        if (check) d.Add(new ArIcon(IconKind.Check, 12, cOnAcc));
        else if (alert) d.Add(new ArIcon(IconKind.Alert, 12, Color.white));
        return d;
    }

    static VisualElement WarnBox(string msg)
    {
        var l = L(msg, 10, true, cOrange);
        l.style.backgroundColor = cWarnBg;
        Border(l, 1, new Color(cOrange.r, cOrange.g, cOrange.b, 0.6f));
        Radius(l, 8); Pad(l, 8, 5);
        l.style.marginTop = 6;
        return l;
    }

    static void SetEnabled(Button b, bool on)
    {
        b.SetEnabled(on);
        b.style.opacity = on ? 1f : 0.42f;
    }

    static TextField TextIn(string value, Action<string> set)
    {
        var tf = new TextField { value = value ?? "" };
        StyleDarkField(tf, 13);
        tf.RegisterValueChangedCallback(e => set(e.newValue));
        return tf;
    }

    static TextField TextInMulti(string value, Action<string> set, float height)
    {
        var tf = new TextField { value = value ?? "", multiline = true };
        StyleDarkField(tf, 13);
        tf.style.height = height;
        var inp = tf.Q(TextField.textInputUssName);
        if (inp != null) { inp.style.whiteSpace = WhiteSpace.Normal; inp.style.unityTextAlign = TextAnchor.UpperLeft; }
        tf.RegisterValueChangedCallback(e => set(e.newValue));
        return tf;
    }

    static TextField MakeNumField(float width)
    {
        var tf = new TextField();
        StyleDarkField(tf, 13);
        if (width > 0)
        {
            tf.style.width = width;
            tf.style.backgroundColor = cGlassInput;
            Radius(tf, 9);
            Pad(tf, 6, 6);
            tf.style.marginLeft = 2; tf.style.marginRight = 2;
        }
        tf.keyboardType = TouchScreenKeyboardType.NumbersAndPunctuation;
        return tf;
    }

    static void StyleDarkField(TextField tf, float fontSize)
    {
        tf.style.fontSize = fontSize;
        tf.style.marginLeft = 0; tf.style.marginRight = 0; tf.style.marginTop = 0; tf.style.marginBottom = 0;
        tf.style.color = cWhite;
        var lbl = tf.Q<Label>();
        if (lbl != null) lbl.style.display = DisplayStyle.None;
        var inp = tf.Q(TextField.textInputUssName);
        if (inp != null)
        {
            inp.style.backgroundColor = Color.clear;
            NoBorder(inp);
            inp.style.color = cWhite;
            inp.style.paddingLeft = 0; inp.style.paddingRight = 0; inp.style.paddingTop = 1; inp.style.paddingBottom = 1;
            inp.style.unityTextAlign = TextAnchor.MiddleLeft;
        }
        var te = tf.Q<TextElement>();
        if (te != null) te.style.color = cWhite;
    }

    static VisualElement StyleSlider(Slider s, float initialPct)
    {
        VisualElement fill = null;
        var tr = s.Q("unity-tracker");
        if (tr != null)
        {
            // area klik 20 px, garis visual tetap 3 px
            tr.style.height = 20; tr.style.backgroundColor = Color.clear;
            NoBorder(tr);
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.style.height = 3; line.style.marginTop = 8.5f; line.style.backgroundColor = cTrack;
            line.style.overflow = Overflow.Hidden; Radius(line, 2);
            fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.style.height = 3;
            fill.style.width = Length.Percent(initialPct);
            fill.style.backgroundColor = cLime;
            Radius(fill, 2);
            line.Add(fill); tr.Add(line);
            var dc = s.Q("unity-drag-container"); if (dc != null) dc.style.height = 20;
        }
        var dr = s.Q("unity-dragger");
        if (dr != null)
        {
            dr.style.width = 12; dr.style.height = 12; Radius(dr, 6);
            dr.style.backgroundColor = cWhite;
            NoBorder(dr);
            dr.style.marginTop = 4;
        }
        return fill;
    }

    static TextField NumField(float v, Action<float> set, float width, int dec = 3)
    {
        var tf = MakeNumField(width);
        tf.value = Fmt(v, dec);
        tf.RegisterValueChangedCallback(e => { if (TryNum(e.newValue, out float x)) set(x); });
        return tf;
    }

    static TextField OptNumField(bool has, float v, Action<bool, float> set, float width, int dec = 3)
    {
        var tf = MakeNumField(width);
        tf.value = has ? Fmt(v, dec) : "";
        tf.RegisterValueChangedCallback(e =>
        {
            string s = (e.newValue ?? "").Trim();
            if (s.Length == 0) set(false, 0f);
            else if (TryNum(s, out float x)) set(true, x);
        });
        return tf;
    }

    static bool TryNum(string s, out float v)
        => float.TryParse((s ?? "").Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v);

    static string Fmt(float v, int dec)
        => float.IsNaN(v) || float.IsInfinity(v) ? "–" : v.ToString("F" + dec, CultureInfo.InvariantCulture).Replace('.', ',');

    static int StagePercent(ArConsProject p)
    {
        if (p.points.Count < 3) return 25;
        if (p.markers.Count < 2) return 50;
        if (!p.published) return 75;
        return 100;
    }

    static void Pad(VisualElement e, float h, float v)
    {
        e.style.paddingLeft = h; e.style.paddingRight = h; e.style.paddingTop = v; e.style.paddingBottom = v;
    }

    static void Radius(VisualElement e, float r)
    {
        e.style.borderTopLeftRadius = r; e.style.borderTopRightRadius = r;
        e.style.borderBottomLeftRadius = r; e.style.borderBottomRightRadius = r;
    }

    static void Border(VisualElement e, float w, Color c)
    {
        e.style.borderTopWidth = w; e.style.borderBottomWidth = w; e.style.borderLeftWidth = w; e.style.borderRightWidth = w;
        e.style.borderTopColor = c; e.style.borderBottomColor = c; e.style.borderLeftColor = c; e.style.borderRightColor = c;
    }

    static void NoBorder(VisualElement e) => Border(e, 0, Color.clear);

    void Toast(string msg)
    {
        var l = L(msg, 11.5f, false, cWhite);
        l.pickingMode = PickingMode.Ignore;
        l.style.position = Position.Absolute;
        l.style.alignSelf = Align.Center;
        l.style.bottom = 16;
        l.style.backgroundColor = cGlassStrong;
        l.style.unityTextAlign = TextAnchor.MiddleCenter;
        Pad(l, 16, 8); Radius(l, 12);
        l.style.opacity = 0f; l.style.translate = new Translate(0, 24);
        l.style.scale = new Scale(new Vector3(0.94f, 0.94f, 1f));
        AnimMs(l, 0.34f, EasingMode.EaseOutBack, "opacity", "translate", "scale");
        app.Add(l);
        l.schedule.Execute(() => { l.style.opacity = 1f; l.style.translate = new Translate(0, 0); l.style.scale = new Scale(Vector3.one); }).StartingIn(30);
        l.schedule.Execute(() => { l.style.opacity = 0f; l.style.translate = new Translate(0, 12); }).StartingIn(2500);
        l.schedule.Execute(() => l.RemoveFromHierarchy()).StartingIn(2900);
    }

    static Texture2D CreateAmbientBg()
    {
        const int W = 256, H = 128;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[W * H];
        Color cTop = Hex("#050914");
        Color cMid = Hex("#0A1533");
        Color cGlow = Hex("#2F6EFF");
        Color cCore = Hex("#7CB0FF");

        for (int y = 0; y < H; y++)
        {
            float v = (float)y / (H - 1);
            for (int x = 0; x < W; x++)
            {
                float u = (float)x / (W - 1);
                Color col = Color.Lerp(cTop, cMid, Mathf.Clamp01(u * 0.55f + (1f - v) * 0.45f));
                float dx = (u - 0.88f) * 1.15f;
                float dy = (v - 0.04f) * 0.85f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float g = Mathf.Exp(-(dist * dist) / (0.62f * 0.62f * 0.34f));
                col = Color.Lerp(col, cGlow, g * 0.80f);
                float core = Mathf.Exp(-(dist * dist) / (0.62f * 0.62f * 0.08f));
                col = Color.Lerp(col, cCore, core * 0.34f);
                float tl = Mathf.Exp(-((u - 0.12f) * (u - 0.12f) + (v - 0.92f) * (v - 0.92f)) / 0.18f);
                col = Color.Lerp(col, Hex("#183270"), tl * 0.38f);
                col.a = 1f;
                px[y * W + x] = col;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // ================================================================= ikon vektor Painter2D
    class ArIcon : VisualElement
    {
        readonly IconKind kind;
        Color col;

        public ArIcon(IconKind k, float size, Color c)
        {
            kind = k; col = c;
            pickingMode = PickingMode.Ignore;
            style.width = size; style.height = size;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext mgc)
        {
            var r = contentRect;
            if (r.width < 2f || r.height < 2f) return;
            var pa = mgc.painter2D;
            float s = Mathf.Min(r.width, r.height);
            float ox = (r.width - s) * 0.5f, oy = (r.height - s) * 0.5f;
            Vector2 P(float x, float y) => new Vector2(ox + x * s, oy + y * s);

            pa.strokeColor = col;
            pa.fillColor = col;
            pa.lineWidth = Mathf.Max(1.4f, s * 0.11f);
            pa.lineCap = LineCap.Round;
            pa.lineJoin = LineJoin.Round;

            switch (kind)
            {
                case IconKind.Logo:
                    pa.BeginPath();
                    pa.MoveTo(P(0.50f, 0.12f)); pa.LineTo(P(0.90f, 0.86f)); pa.LineTo(P(0.10f, 0.86f)); pa.ClosePath();
                    pa.Stroke();
                    break;
                case IconKind.Home:
                    pa.BeginPath();
                    pa.MoveTo(P(0.16f, 0.48f)); pa.LineTo(P(0.50f, 0.16f)); pa.LineTo(P(0.84f, 0.48f));
                    pa.LineTo(P(0.84f, 0.84f)); pa.LineTo(P(0.16f, 0.84f)); pa.ClosePath();
                    pa.Stroke();
                    break;
                case IconKind.Design:
                    pa.BeginPath();
                    pa.MoveTo(P(0.50f, 0.12f)); pa.LineTo(P(0.84f, 0.30f)); pa.LineTo(P(0.84f, 0.70f));
                    pa.LineTo(P(0.50f, 0.88f)); pa.LineTo(P(0.16f, 0.70f)); pa.LineTo(P(0.16f, 0.30f)); pa.ClosePath();
                    pa.MoveTo(P(0.16f, 0.30f)); pa.LineTo(P(0.50f, 0.49f)); pa.LineTo(P(0.84f, 0.30f));
                    pa.MoveTo(P(0.50f, 0.49f)); pa.LineTo(P(0.50f, 0.88f));
                    pa.Stroke();
                    break;
                case IconKind.Plan:
                    pa.BeginPath();
                    pa.MoveTo(P(0.20f, 0.24f)); pa.LineTo(P(0.80f, 0.24f)); pa.LineTo(P(0.80f, 0.76f)); pa.LineTo(P(0.20f, 0.76f)); pa.ClosePath();
                    pa.MoveTo(P(0.20f, 0.50f)); pa.LineTo(P(0.80f, 0.50f));
                    pa.MoveTo(P(0.50f, 0.24f)); pa.LineTo(P(0.50f, 0.76f));
                    pa.Stroke();
                    break;
                case IconKind.Calib:
                    pa.BeginPath();
                    pa.MoveTo(P(0.22f, 0.78f)); pa.LineTo(P(0.78f, 0.22f));
                    pa.MoveTo(P(0.34f, 0.52f)); pa.LineTo(P(0.44f, 0.62f));
                    pa.MoveTo(P(0.52f, 0.34f)); pa.LineTo(P(0.62f, 0.44f));
                    pa.Stroke();
                    break;
                case IconKind.Viewer:
                    pa.BeginPath();
                    pa.MoveTo(P(0.16f, 0.36f)); pa.LineTo(P(0.16f, 0.16f)); pa.LineTo(P(0.36f, 0.16f));
                    pa.MoveTo(P(0.64f, 0.16f)); pa.LineTo(P(0.84f, 0.16f)); pa.LineTo(P(0.84f, 0.36f));
                    pa.MoveTo(P(0.84f, 0.64f)); pa.LineTo(P(0.84f, 0.84f)); pa.LineTo(P(0.64f, 0.84f));
                    pa.MoveTo(P(0.36f, 0.84f)); pa.LineTo(P(0.16f, 0.84f)); pa.LineTo(P(0.16f, 0.64f));
                    pa.MoveTo(P(0.36f, 0.50f)); pa.LineTo(P(0.64f, 0.50f));
                    pa.Stroke();
                    break;
                case IconKind.Verify:
                    pa.BeginPath();
                    pa.MoveTo(P(0.24f, 0.80f)); pa.LineTo(P(0.24f, 0.48f));
                    pa.MoveTo(P(0.50f, 0.80f)); pa.LineTo(P(0.50f, 0.22f));
                    pa.MoveTo(P(0.76f, 0.80f)); pa.LineTo(P(0.76f, 0.38f));
                    pa.Stroke();
                    break;
                case IconKind.ArrowUpRight:
                    pa.BeginPath();
                    pa.MoveTo(P(0.26f, 0.74f)); pa.LineTo(P(0.74f, 0.26f));
                    pa.MoveTo(P(0.38f, 0.26f)); pa.LineTo(P(0.74f, 0.26f)); pa.LineTo(P(0.74f, 0.62f));
                    pa.Stroke();
                    break;
                case IconKind.ChevronLeft:
                    pa.BeginPath();
                    pa.MoveTo(P(0.62f, 0.22f)); pa.LineTo(P(0.34f, 0.50f)); pa.LineTo(P(0.62f, 0.78f));
                    pa.Stroke();
                    break;
                case IconKind.Check:
                    pa.BeginPath();
                    pa.MoveTo(P(0.20f, 0.52f)); pa.LineTo(P(0.42f, 0.74f)); pa.LineTo(P(0.82f, 0.28f));
                    pa.Stroke();
                    break;
                case IconKind.Alert:
                    pa.BeginPath();
                    pa.MoveTo(P(0.50f, 0.22f)); pa.LineTo(P(0.50f, 0.58f));
                    pa.Stroke();
                    pa.BeginPath();
                    pa.Arc(P(0.50f, 0.76f), s * 0.06f, Angle.Degrees(0), Angle.Degrees(360));
                    pa.Fill();
                    break;
                case IconKind.Lock:
                    pa.BeginPath();
                    pa.MoveTo(P(0.24f, 0.48f)); pa.LineTo(P(0.76f, 0.48f)); pa.LineTo(P(0.76f, 0.84f)); pa.LineTo(P(0.24f, 0.84f)); pa.ClosePath();
                    pa.MoveTo(P(0.34f, 0.48f)); pa.LineTo(P(0.34f, 0.32f)); pa.LineTo(P(0.50f, 0.20f)); pa.LineTo(P(0.66f, 0.32f)); pa.LineTo(P(0.66f, 0.48f));
                    pa.Stroke();
                    break;
                case IconKind.Layers:
                    pa.BeginPath();
                    pa.MoveTo(P(0.50f, 0.18f)); pa.LineTo(P(0.84f, 0.38f)); pa.LineTo(P(0.50f, 0.58f)); pa.LineTo(P(0.16f, 0.38f)); pa.ClosePath();
                    pa.MoveTo(P(0.16f, 0.58f)); pa.LineTo(P(0.50f, 0.78f)); pa.LineTo(P(0.84f, 0.58f));
                    pa.Stroke();
                    break;
                case IconKind.Trash:
                    pa.BeginPath();
                    pa.MoveTo(P(0.20f, 0.28f)); pa.LineTo(P(0.80f, 0.28f));
                    pa.MoveTo(P(0.38f, 0.18f)); pa.LineTo(P(0.62f, 0.18f));
                    pa.MoveTo(P(0.28f, 0.28f)); pa.LineTo(P(0.32f, 0.82f)); pa.LineTo(P(0.68f, 0.82f)); pa.LineTo(P(0.72f, 0.28f));
                    pa.Stroke();
                    break;
                case IconKind.Close:
                    pa.BeginPath();
                    pa.MoveTo(P(0.24f, 0.24f)); pa.LineTo(P(0.76f, 0.76f));
                    pa.MoveTo(P(0.76f, 0.24f)); pa.LineTo(P(0.24f, 0.76f));
                    pa.Stroke();
                    break;
                case IconKind.Expand:   // 4 sudut = layar penuh
                    pa.BeginPath();
                    pa.MoveTo(P(0.14f, 0.38f)); pa.LineTo(P(0.14f, 0.14f)); pa.LineTo(P(0.38f, 0.14f));
                    pa.MoveTo(P(0.62f, 0.14f)); pa.LineTo(P(0.86f, 0.14f)); pa.LineTo(P(0.86f, 0.38f));
                    pa.MoveTo(P(0.86f, 0.62f)); pa.LineTo(P(0.86f, 0.86f)); pa.LineTo(P(0.62f, 0.86f));
                    pa.MoveTo(P(0.38f, 0.86f)); pa.LineTo(P(0.14f, 0.86f)); pa.LineTo(P(0.14f, 0.62f));
                    pa.Stroke();
                    break;
                case IconKind.Plus:
                    pa.BeginPath();
                    pa.MoveTo(P(0.50f, 0.22f)); pa.LineTo(P(0.50f, 0.78f));
                    pa.MoveTo(P(0.22f, 0.50f)); pa.LineTo(P(0.78f, 0.50f));
                    pa.Stroke();
                    break;
            }
        }
    }
}

// ============================================================================ denah 2D blueprint gelap (layar Titik)
public class ArConsPlanView : VisualElement
{
    readonly List<Vector2> poly = new List<Vector2>();
    readonly List<Vector2> marks = new List<Vector2>();
    readonly List<Label> labels = new List<Label>();
    readonly Color cPoly, cPoint, cMark;

    public ArConsPlanView(Color polyColor, Color pointColor, Color markColor)
    {
        cPoly = polyColor; cPoint = pointColor; cMark = markColor;
        style.flexGrow = 1;
        style.minHeight = 170;
        style.backgroundColor = new Color(0.05f, 0.08f, 0.14f, 0.88f);
        style.borderTopLeftRadius = 14; style.borderTopRightRadius = 14;
        style.borderBottomLeftRadius = 14; style.borderBottomRightRadius = 14;
        style.overflow = Overflow.Hidden;
        generateVisualContent += Draw;
        RegisterCallback<GeometryChangedEvent>(_ => PlaceLabels());
    }

    public void SetData(ArConsProject p)
    {
        poly.Clear(); marks.Clear();
        foreach (var l in labels) l.RemoveFromHierarchy();
        labels.Clear();
        foreach (var q in p.points) { poly.Add(new Vector2(q.x, q.y)); labels.Add(MakeLabel(q.id, Color.white)); }
        foreach (var m in p.markers) { marks.Add(new Vector2(m.x, m.y)); labels.Add(MakeLabel(m.id, cPoint)); }
        PlaceLabels();
        MarkDirtyRepaint();
    }

    Label MakeLabel(string t, Color c)
    {
        var l = new Label(t) { pickingMode = PickingMode.Ignore };
        l.style.position = Position.Absolute;
        l.style.fontSize = 12;
        l.style.color = c;
        l.style.unityFontStyleAndWeight = FontStyle.Bold;
        Add(l);
        return l;
    }

    bool Mapper(out Vector2 c0, out float s, out Vector2 bc)
    {
        c0 = Vector2.zero; s = 1f; bc = Vector2.zero;
        Rect r = contentRect;
        if (r.width < 20f || r.height < 20f || poly.Count + marks.Count == 0) return false;
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        foreach (var p in poly.Concat(marks)) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
        Vector2 size = max - min;
        size.x = Mathf.Max(size.x, 0.2f); size.y = Mathf.Max(size.y, 0.2f);
        const float margin = 26f;
        s = Mathf.Min((r.width - 2f * margin) / size.x, (r.height - 2f * margin) / size.y);
        bc = (min + max) * 0.5f;
        c0 = r.center;
        return s > 0f;
    }

    static Vector2 Map(Vector2 p, Vector2 c0, float s, Vector2 bc)
        => new Vector2(c0.x + (p.x - bc.x) * s, c0.y - (p.y - bc.y) * s);

    void Draw(MeshGenerationContext mgc)
    {
        Rect r = contentRect;
        var pa = mgc.painter2D;

        // Grid blueprint halus
        pa.strokeColor = new Color(1f, 1f, 1f, 0.055f);
        pa.lineWidth = 1f;
        pa.BeginPath();
        for (float x = 20f; x < r.width; x += 22f) { pa.MoveTo(new Vector2(x, 0)); pa.LineTo(new Vector2(x, r.height)); }
        for (float y = 20f; y < r.height; y += 22f) { pa.MoveTo(new Vector2(0, y)); pa.LineTo(new Vector2(r.width, y)); }
        pa.Stroke();

        if (!Mapper(out var c0, out var s, out var bc)) return;

        int pairs = Mathf.Min(poly.Count, marks.Count);
        pa.strokeColor = new Color(cPoint.r, cPoint.g, cPoint.b, 0.55f);
        pa.lineWidth = 1.2f;
        for (int i = 0; i < pairs; i++)
            DrawDashed(pa, Map(poly[i], c0, s, bc), Map(marks[i], c0, s, bc), 4f, 4f);

        if (poly.Count >= 2)
        {
            pa.fillColor = new Color(0.24f, 0.48f, 1f, 0.22f);
            pa.BeginPath();
            pa.MoveTo(Map(poly[0], c0, s, bc));
            for (int i = 1; i < poly.Count; i++) pa.LineTo(Map(poly[i], c0, s, bc));
            pa.ClosePath();
            pa.Fill();

            pa.strokeColor = cPoly;
            pa.lineWidth = 2.2f;
            pa.BeginPath();
            pa.MoveTo(Map(poly[0], c0, s, bc));
            for (int i = 1; i < poly.Count; i++) pa.LineTo(Map(poly[i], c0, s, bc));
            pa.ClosePath();
            pa.Stroke();
        }

        // Sudut bangunan warna Lime (kotak kecil tajam)
        pa.fillColor = cPoint;
        const float ps = 3.5f;
        foreach (var p in poly)
        {
            var q = Map(p, c0, s, bc);
            pa.BeginPath();
            pa.MoveTo(q + new Vector2(-ps, -ps));
            pa.LineTo(q + new Vector2(ps, -ps));
            pa.LineTo(q + new Vector2(ps, ps));
            pa.LineTo(q + new Vector2(-ps, ps));
            pa.ClosePath();
            pa.Fill();
        }

        // Marker putih kotak bersih
        pa.fillColor = cMark;
        const float h = 6f;
        foreach (var p in marks)
        {
            var q = Map(p, c0, s, bc);
            pa.BeginPath();
            pa.MoveTo(q + new Vector2(-h, -h));
            pa.LineTo(q + new Vector2(h, -h));
            pa.LineTo(q + new Vector2(h, h));
            pa.LineTo(q + new Vector2(-h, h));
            pa.ClosePath();
            pa.Fill();
        }
    }

    static void DrawDashed(Painter2D pa, Vector2 a, Vector2 b, float dash, float gap)
    {
        Vector2 d = b - a;
        float len = d.magnitude;
        if (len < 1f) return;
        Vector2 dir = d / len;
        pa.BeginPath();
        for (float t = 0f; t < len; t += dash + gap)
        {
            pa.MoveTo(a + dir * t);
            pa.LineTo(a + dir * Mathf.Min(len, t + dash));
        }
        pa.Stroke();
    }

    void PlaceLabels()
    {
        if (!Mapper(out var c0, out var s, out var bc)) return;
        var all = poly.Concat(marks).ToList();
        for (int i = 0; i < labels.Count && i < all.Count; i++)
        {
            var q = Map(all[i], c0, s, bc);
            bool isPoint = i < poly.Count;
            labels[i].style.left = q.x + (isPoint ? 7f : 9f);
            labels[i].style.top = q.y + (isPoint ? -14f : -7f);
        }
    }
}
