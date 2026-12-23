// AppUI.cs  —  ARCons: frontend 6 layar (UI Toolkit, adaptif landscape & portrait, tema gelap & terang)
// Tujuan file : Assets/ARCons/Scripts/AppUI.cs
// Unity 6 (6000.x) + AR Foundation 6.x. Butuh: ArConsData.cs, SiteLocalizer.cs (v2), MarkerPreview.cs,
//               font Resources/Fonts/HankenGrotesk-Regular, -Medium, -SemiBold (lebar semua angkanya sama, jadi tabel lurus).
//
// Alur layar (sama persis dengan workflow 7 tahap asli):
//   Beranda          : daftar project, buat / buka / hapus
//   1 Desain         : nama, toleransi Ta + dasar standarnya, titik desain, info model 3D
//   2 Titik          : offset marker 1-2 m di luar sudut, denah 2D, koordinat pusat marker
//   3-4 Kalibrasi    : isi jarak antar-marker hasil meteran, cek terhadap Ta, kunci & publish
//   6 Viewer AR      : kartu akurasi (hijau/kuning/merah), mode Struktur/Kelistrikan/Bangunan jadi, slider Progres, detail marker
//   7 Verifikasi     : isi posisi hasil ukur, hitung dX, dY, D, n, rata-rata, SD, maks, RMSE, PASS/FAIL, Ekspor & Salin CSV
//
// Aturan tampilan (pegang ini bila menambah layar):
//   - Warna hijau/kuning/merah HANYA untuk status akurasi. Satu tombol cPrimary per layar.
//   - Latar tema gelap = gradient biru navy (CreateAmbientBg); panel navy hampir solid di atasnya.
//   - Angka yang diisi = rata tengah di kotaknya; angka hasil hitungan = rata kanan.
//   - Aksi utama selalu paling kanan bawah dan selalu terlihat (lihat Actions()).
//   - Jarak kelipatan 4. Sudut: panel 12, kontrol 8, lencana 6. Teks minimal 12.
//   - Gerak: setiap animasi menjelaskan sesuatu (tombol ditekan, arah pindah tahap, status berubah) dan selesai < 1 detik.
//     Angka akurasi di Viewer TIDAK dianimasikan: yang tampil selalu nilai terakhir. Matikan semua gerak: centang "Animasi" di Inspector.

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
    [Tooltip("Hijau bila akurasi <= Ta. Kuning bila <= faktor x Ta (2,5 = sama dengan 10/25 mm versi awal). Lebih dari itu merah")]
    public float warnFactor = 2.5f;

    [Header("Tampilan")]
    [Tooltip("Animasi antarmuka. Matikan bila HP terasa berat atau pengguna tidak nyaman dengan gerakan")]
    public bool animasi = true;

    enum Page { Home, Design, Plan, Calib, Viewer, Verify }
    enum IconKind { Logo, Home, Design, Plan, Calib, Viewer, Verify, ChevronLeft, Check, Alert, Lock, Layers, Trash, Expand }
    enum BtnKind { Primary, Secondary, Ghost, Danger }

    // ---------------------------------------------------------------- palet: satu tangga abu, satu aksen, tiga warna status
    static Color cBg, cPanel, cRaised, cHud;              // latar, panel, baris/tombol, panel di atas kamera
    static Color cField, cFieldLine;                      // kolom isian + tepinya
    static Color cLine, cLineHi;                          // garis rambut, garis tegas
    static Color cText, cMuted, cDim;                     // tiga peran teks
    static Color cPrimary, cPrimaryHover, cOnPrimary;      // tombol aksi utama
    static Color cFocus, cLink, cPop;                     // tepi isian aktif, tautan, menu/pop up (tidak tembus pandang)
    static Color cGood, cWarn, cBad, cOnStatus;           // status akurasi + teks di atasnya
    static Color cHover, cScrim;
    static bool light;   // tema terang / kontras tinggi (untuk di luar ruangan)

    static void SetTheme(bool l)
    {
        light = l;
        if (!l)
        {
            // abu kebiruan supaya menyatu dengan latar gradient navy (lihat CreateAmbientBg)
            // panel navy hampir solid: gradient hanya terlihat samar di baliknya. Kolom isian dan tombol solid.
            cBg = Hex("#050914"); cPanel = Hex("#0F1930", 0.84f); cRaised = Hex("#283859"); cField = Hex("#1C2947"); cFieldLine = Hex("#33446B"); cHud = Hex("#0E172B", 0.90f);
            cLine = Hex("#DCE6FF", 0.13f); cLineHi = Hex("#DCE6FF", 0.30f);
            cText = Hex("#F4F7FF"); cMuted = Hex("#C3CEE3"); cDim = Hex("#A9B7D1");
            // putih, bukan biru: tombol ini duduk tepat di atas cahaya biru gradient, biru di atas biru sulit dilihat
            cPrimary = Hex("#F2F6FF"); cPrimaryHover = Hex("#D5E1FF"); cOnPrimary = Hex("#0A1733");
            cFocus = Hex("#6C9BFF"); cLink = Hex("#9DBBFF"); cPop = Hex("#121D33");
            cGood = Hex("#55C58A"); cWarn = Hex("#F0C04E"); cBad = Hex("#F07360"); cOnStatus = Hex("#0A1020");
            cHover = Hex("#344770"); cScrim = new Color(0f, 0.02f, 0.06f, 0.70f);
        }
        else
        {
            // terang: warna status digelapkan supaya terbaca di bawah matahari
            cBg = Hex("#EEF0F2"); cPanel = Hex("#FFFFFF"); cRaised = Hex("#E9ECEF"); cField = Hex("#F1F3F5"); cFieldLine = Hex("#14171A", 0.14f); cHud = Hex("#FFFFFF", 0.95f);
            cLine = Hex("#14171A", 0.14f); cLineHi = Hex("#14171A", 0.34f);
            cText = Hex("#14171A"); cMuted = Hex("#474E55"); cDim = Hex("#5F666E");
            cPrimary = Hex("#1F4FBF"); cPrimaryHover = Hex("#2A5FD6"); cOnPrimary = Color.white;
            cFocus = Hex("#1F4FBF"); cLink = Hex("#1F4FBF"); cPop = Color.white;
            cGood = Hex("#1B7F47"); cWarn = Hex("#8A5A00"); cBad = Hex("#BE3420"); cOnStatus = Color.white;
            cHover = Hex("#DDE1E5"); cScrim = new Color(0.08f, 0.09f, 0.10f, 0.45f);
        }
    }

    void ToggleTheme()
    {
        SetTheme(!light);
        PlayerPrefs.SetInt("arcons_light", light ? 1 : 0); PlayerPrefs.Save();
        Show(page);   // bangun ulang halaman dengan warna baru
        foreach (var s in stage) Enter(s, 0, 0f, 0f);
    }

    // ---------------------------------------------------------------- status
    UIDocument doc;
    VisualElement bgLayer, app;
    Texture2D bgMainTex;   // latar gradient biru navy (tema gelap)
    ArConsProject cur;
    Page page = Page.Home;
    Page lastPage = Page.Calib;
    GameObject modelInstance;
    string viewMode = "Struktur";
    float progressPct = 100f;
    bool isPortrait;
    float appliedLeft = -1f, appliedRight = -1f, appliedTop = -1f, appliedBottom = -1f;

    // elemen layar Viewer (diperbarui tiap 0,2 detik)
    Label vSubTitle, vAccVal, vAccLabel, vAccHint, vDetail, vToast;
    VisualElement vAccBadge;   // lencana status akurasi (kata + warna, bukan warna saja)
    VisualElement vAccCard; bool vWasLocked;   // kartu akurasi menyala sekali saat posisi baru terkunci
    TaRuler vRuler;            // penggaris Ta: posisi galat terhadap batas Ta dan faktor x Ta
    VisualElement vDetailBox, vToastBox;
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
        motion = animasi;

        var root = doc.rootVisualElement;
        root.style.overflow = Overflow.Hidden;
        fReg = Resources.Load<Font>("Fonts/HankenGrotesk-Regular") ?? Resources.Load<Font>("Fonts/Jost-Regular");
        fMed = Resources.Load<Font>("Fonts/HankenGrotesk-Medium") ?? Resources.Load<Font>("Fonts/Jost-Bold");
        fSemi = Resources.Load<Font>("Fonts/HankenGrotesk-SemiBold") ?? fMed;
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
        left = right = Mathf.Max(left, right);   // notch hanya di satu sisi: samakan kiri-kanan supaya bingkai tetap di tengah HP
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
        // arah gerak: maju = isi datang dari kanan, mundur = dari kiri. Halaman yang sama dibangun ulang tanpa gerak.
        pageMoved = !shownOnce || p != page;
        pageDir = shownOnce ? Math.Sign((int)p - (int)page) : 0;
        fromStep = (int)page; shownOnce = true;
        page = p;

        app.Clear(); stage.Clear();
        vAccVal = null; vDetailBox = null; vToastBox = null; menuBtn = null; menuPanel = null;
        bool viewer = p == Page.Viewer;

        doc.rootVisualElement.style.backgroundColor = viewer ? Color.clear : cBg;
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

        // Panel masuk bergantian; header, tahap, dan tombol utama diam supaya mata punya patokan
        if (!viewer && pageMoved)
        {
            if (stage.Count == 0) stage.AddRange(app.Children());
            for (int i = 0; i < stage.Count; i++) Enter(stage[i], i * 55, pageDir * 22f, pageDir == 0 ? 10f : 0f);
        }
    }

    readonly List<VisualElement> stage = new List<VisualElement>();   // bagian layar yang masuk bergantian
    bool shownOnce, pageMoved, markersReplay;   // markersReplay = marker baru dihitung: putar gerak marker keluar dari sudut
    int pageDir, fromStep;

    void Open(ArConsProject p)
    {
        cur = p;
        if (p.points.Count < 3) Show(Page.Design);
        else if (p.markers.Count < 2) Show(Page.Plan);
        else if (!p.published) Show(Page.Calib);
        else Show(Page.Viewer);
    }

    // Kerangka layar project:
    //   Landscape: header 48 (menu, merek, judul, tahap) lalu isi selebar layar.
    //   Portrait : header 48, baris tahap, isi yang bisa di-scroll, lalu baris aksi menempel di bawah.
    float Edge => isPortrait ? 20f : 32f;      // jarak isi ke tepi kiri/kanan layar (di luar safe area)
    float HudEdge => isPortrait ? 16f : 24f;   // jarak panel Viewer ke tepi layar
    const float AccW = 250f;      // lebar kartu akurasi Viewer (landscape)
    const float FootGap = 16f;    // jarak isi ke tepi bawah (landscape)
    const float Gap = 12f;        // jarak antar-panel
    const float HeaderH = 48f;
    ScrollView pageScroll;        // scroll halaman portrait
    VisualElement pageFoot;       // baris aksi portrait

    static void Ell(Label l)
    {
        l.style.whiteSpace = WhiteSpace.NoWrap; l.style.overflow = Overflow.Hidden;
        l.style.textOverflow = TextOverflow.Ellipsis; l.style.minWidth = 0; l.style.flexShrink = 1;
    }

    VisualElement Frame(string kicker, string title)
    {
        pageScroll = null; pageFoot = null;
        var col = new VisualElement();
        col.style.flexGrow = 1; col.style.minHeight = 0; col.style.paddingTop = 4;

        var bar = HeaderBar();
        var titleCol = new VisualElement();
        titleCol.style.flexGrow = 1; titleCol.style.flexShrink = 1; titleCol.style.flexBasis = 0; titleCol.style.minWidth = 0;
        var tl = L(title, 15, true, cText); Ell(tl);
        var kk = L(kicker, 12, false, cMuted); Ell(kk);
        titleCol.Add(tl); titleCol.Add(kk);
        if (pageMoved) Enter(titleCol, 0, pageDir * 10f, 0f);

        if (isPortrait)
        {
            bar.Add(titleCol);
            bar.Add(Brand(() => Show(Page.Home)));
            col.Add(bar);
            var stp = Stepper(); Pad(stp, Edge, 0); stp.style.marginBottom = 8;
            col.Add(stp);

            var sc = VScroll();
            sc.style.flexGrow = 1; sc.style.flexShrink = 1; sc.style.flexBasis = 0; sc.style.minHeight = 0;
            Pad(sc.contentContainer, Edge, 0); sc.contentContainer.style.paddingBottom = 16;
            CenterWhenShort(sc);
            col.Add(sc);
            pageScroll = sc;

            pageFoot = new VisualElement();
            pageFoot.style.flexShrink = 0; Pad(pageFoot, Edge, 12);
            pageFoot.style.backgroundColor = cPanel;
            pageFoot.style.borderTopWidth = 1; pageFoot.style.borderTopColor = cLine;
            pageFoot.style.display = DisplayStyle.None;   // tampil begitu ada aksi
            col.Add(pageFoot);
            app.Add(col);
            return sc.contentContainer;
        }

        bar.Add(Brand(() => Show(Page.Home)));
        var sep = new VisualElement(); sep.style.width = 1; sep.style.height = 20; sep.style.backgroundColor = cLineHi;
        sep.style.marginLeft = 12; sep.style.marginRight = 12;
        bar.Add(sep); bar.Add(titleCol); bar.Add(Stepper());
        col.Add(bar);

        var main = new VisualElement();
        main.style.flexGrow = 1; main.style.flexShrink = 1; main.style.flexBasis = 0; main.style.minHeight = 0;
        Pad(main, Edge, 0); main.style.paddingTop = 2; main.style.paddingBottom = FootGap;
        col.Add(main);
        app.Add(col);
        return main;
    }

    // HP portrait: isi yang lebih pendek dari layar ditaruh di tengah, bukan menempel di atas
    static void CenterWhenShort(ScrollView sv)
    {
        sv.contentContainer.style.flexGrow = 1; sv.contentContainer.style.flexShrink = 0;
        sv.contentContainer.style.justifyContent = Justify.Center;
    }

    // Header bersama: ruang di kiri untuk tombol menu (tombolnya melayang, lihat AddMenu; garis menunya segaris dengan tepi isi)
    VisualElement HeaderBar()
    {
        AddMenu();
        var bar = Row();
        bar.style.height = HeaderH; bar.style.flexShrink = 0;
        bar.style.paddingLeft = Edge + 36f; bar.style.paddingRight = Edge;
        return bar;
    }

    // Tahap 1-5: nomor dihubungkan garis, langkah aktif diisi warna + nama. Bisa diklik.
    VisualElement Stepper()
    {
        int idx = page == Page.Design ? 1 : page == Page.Plan ? 2 : page == Page.Calib ? 3 : page == Page.Viewer ? 4 : 5;
        var pages = new[] { Page.Design, Page.Plan, Page.Calib, Page.Viewer, Page.Verify };
        var names = new[] { "Desain", "Titik", "Kalibrasi", "Viewer", "Verifikasi" };
        var r = Row();
        r.style.flexShrink = 0; r.style.height = 44;
        for (int i = 0; i < 5; i++)
        {
            int n = i + 1; var target = pages[i];
            bool on = n == idx, done = n < idx;
            if (i > 0)
            {
                var link = new VisualElement { pickingMode = PickingMode.Ignore };
                link.style.height = 1; link.style.width = 8; link.style.flexGrow = isPortrait ? 1 : 0;
                link.style.backgroundColor = n <= idx ? cMuted : cLineHi;
                if (motion && pageMoved && n == idx && fromStep < idx)
                {
                    // maju satu tahap: garis penghubung memanjang ke tahap baru
                    link.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(50));
                    link.style.scale = new Scale(new Vector3(0.01f, 1f, 1f));
                    Tween(link, 0.24f, k => link.style.scale = new Scale(new Vector3(Mathf.Max(k, 0.01f), 1f, 1f)));
                }
                r.Add(link);
            }
            var item = Row();
            item.style.height = 44; item.style.flexShrink = 0; Pad(item, 4, 0);
            item.RegisterCallback<ClickEvent>(_ => Show(target));
            Tap(item, 0.94f);

            var node = new VisualElement { pickingMode = PickingMode.Ignore };
            node.style.width = 22; node.style.height = 22; Radius(node, 11);
            node.style.alignItems = Align.Center; node.style.justifyContent = Justify.Center;
            node.style.backgroundColor = on ? cText : done ? cRaised : Color.clear;
            if (!on) Border(node, 1, done ? cLineHi : cLine);
            var num = L(n.ToString(), 12, true, on ? cBg : done ? cText : cDim); num.pickingMode = PickingMode.Ignore;
            num.style.unityTextAlign = TextAnchor.MiddleCenter;
            node.Add(num); item.Add(node);
            if (on && pageMoved) Pop(node, 90, 0.6f);
            if (on)
            {
                var nm = L(names[i], 12, true, cText); nm.pickingMode = PickingMode.Ignore;
                nm.style.marginLeft = 6; nm.style.marginRight = 2; nm.style.whiteSpace = WhiteSpace.NoWrap;
                item.Add(nm);
            }
            r.Add(item);
        }
        return r;
    }

    // Wadah 2 panel: sejajar saat landscape, bertumpuk saat portrait
    VisualElement SplitBox()
    {
        var box = new VisualElement();
        box.style.flexDirection = isPortrait ? FlexDirection.Column : FlexDirection.Row;
        if (!isPortrait)
        {
            box.style.flexGrow = 1; box.style.flexShrink = 1; box.style.flexBasis = 0; box.style.minHeight = 0;
            box.style.alignItems = Align.Stretch;
        }
        return box;
    }

    VisualElement Pane(VisualElement box, float grow, bool first)
    {
        var pane = new VisualElement();
        if (isPortrait) { if (first) pane.style.marginBottom = Gap; }
        else { Fill(pane, grow); pane.style.minHeight = 0; if (first) pane.style.marginRight = Gap; }
        box.Add(pane); stage.Add(pane);
        return pane;
    }

    // Baris aksi. Landscape: dasar kolom kanan. Portrait: menempel di bawah layar. Aksi utama ditaruh TERAKHIR = paling kanan.
    void Actions(VisualElement landscapeHost, params VisualElement[] items)
    {
        var r = Row(); r.style.flexShrink = 0;
        if (!isPortrait) { r.style.marginTop = 8; r.style.justifyContent = Justify.FlexEnd; }
        for (int i = 0; i < items.Length; i++)
        {
            if (i > 0) items[i].style.marginLeft = 8;
            if (isPortrait) Fill(items[i], 1);
            r.Add(items[i]);
        }
        FootHost(landscapeHost).Add(r);
    }

    VisualElement FootHost(VisualElement landscapeHost)
    {
        if (!isPortrait) return landscapeHost;
        pageFoot.style.display = DisplayStyle.Flex;
        return pageFoot;
    }

    // Layar yang belum bisa dipakai: apa yang kurang + satu tombol ke tempat mengisinya
    void Blocked(VisualElement main, string title, string msg, string button, Page target)
    {
        var w = Panel();
        w.style.alignItems = Align.FlexStart;
        w.Add(L(title, 15, true, cText));
        if (msg.Length > 0) w.Add(L(msg, 12, false, cMuted));
        var b = Btn(button, () => Show(target), BtnKind.Primary); b.style.marginTop = 12;
        w.Add(b);
        main.Add(w); stage.Add(w);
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
        Cover(scrim);
        scrim.style.backgroundColor = cScrim;
        AnimMs(scrim, 0.18f, "opacity");

        bool onCam = page == Page.Viewer;
        var panel = new VisualElement();
        panel.style.position = Position.Absolute;
        panel.style.left = onCam ? HudEdge : Edge; panel.style.top = onCam ? 68 : HeaderH + 8;
        panel.style.backgroundColor = cPop; Radius(panel, 12); Pad(panel, 6, 6); Border(panel, 1, cLineHi);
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
        sep.style.backgroundColor = cLine;
        if (isPortrait) { sep.style.height = 1; sep.style.marginTop = 6; sep.style.marginBottom = 6; }
        else { sep.style.width = 1; sep.style.marginLeft = 6; sep.style.marginRight = 6; }
        panel.Add(sep);

        // kolom 2: tampilan & aksi sekunder viewer
        var setCol = new VisualElement();
        var hd = L(page == Page.Viewer ? "Viewer" : "Tampilan", 12, false, cDim);
        hd.style.marginLeft = 12; hd.style.marginTop = 8; hd.style.marginBottom = 4;
        setCol.Add(hd);
        AddRailItem(setCol, IconKind.Layers, light ? "Tema gelap" : "Tema terang", false, ToggleTheme);
        if (page == Page.Viewer)
        {
            AddRailItem(setCol, IconKind.Lock, "Kunci ulang", false, () => { SetOpen(false); localizer?.Relock(); });
            AddRailItem(setCol, IconKind.ChevronLeft, "Keluar viewer", false, () => Go(() => Show(lastPage)));
        }
        panel.Add(setCol);

        var btn = new Button(() => SetOpen(!menuOpen)) { text = "" };
        ZeroMargin(btn); Pad(btn, 0, 0);
        btn.style.position = Position.Absolute;
        btn.style.left = onCam ? HudEdge : Edge - 13f; btn.style.top = onCam ? 16 : 6; btn.style.width = 44; btn.style.height = 44;   // target sentuh 44
        Radius(btn, onCam ? 12 : 8);
        Color rest = onCam ? cHud : Color.clear;
        if (onCam) Border(btn, 1, cLine); else NoBorder(btn);
        Press(btn, rest, cRaised);
        btn.style.alignItems = Align.Center; btn.style.justifyContent = Justify.Center;
        for (int i = 0; i < 3; i++)
        {
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.style.width = 18; bar.style.height = 1.5f; bar.style.flexShrink = 0;
            bar.style.backgroundColor = cText;
            bar.style.marginTop = i == 0 ? 0 : 4.5f;
            btn.Add(bar);
        }
        scrim.RegisterCallback<ClickEvent>(_ => SetOpen(false));
        AnimMs(panel, 0.18f, "opacity", "translate", "scale");
        panel.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(0));   // tumbuh dari arah tombolnya
        bars = btn.Children().ToList();
        foreach (var b in bars) AnimMs(b, 0.18f, "rotate", "translate", "opacity");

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
                panel.style.translate = new Translate(0, open ? 0 : -6);
                float ps = open ? 1f : 0.96f; panel.style.scale = new Scale(new Vector3(ps, ps, 1f));
                bars[0].style.rotate = new Rotate(open ? 45 : 0);  bars[0].style.translate = new Translate(0, open ? 6 : 0);
                bars[1].style.opacity = open ? 0f : 1f;
                bars[2].style.rotate = new Rotate(open ? -45 : 0); bars[2].style.translate = new Translate(0, open ? -6 : 0);
            };
            if (!animate)
            {
                apply();
                panel.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
                scrim.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
                return;
            }
            if (open)
            {
                scrim.style.opacity = 0f; panel.style.opacity = 0f;
                int n = 0;   // item menu muncul berurutan dari atas
                foreach (var item in navCol.Children().Concat(setCol.Children())) Enter(item, 30 + 16 * n++, -8f, 0f);
            }
            panel.schedule.Execute(apply).StartingIn(20);
            if (!open) panel.schedule.Execute(() =>
            {
                if (menuOpen) return;
                panel.style.display = DisplayStyle.None; scrim.style.display = DisplayStyle.None;
            }).StartingIn(220);
        }
        SetMenu(menuOpen, false);
        menuBtn = btn; menuPanel = panel;
        // ditambah setelah halaman supaya selalu di atas: latar redup -> panel -> tombol
        app.schedule.Execute(() => { if (menuBtn != btn) return; app.Add(scrim); app.Add(panel); app.Add(btn); });   // menuBtn != btn = halaman sudah diganti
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

    // Item menu: ikon 18 + label 13, tinggi 44
    void AddRailItem(VisualElement col, IconKind icon, string label, bool active, Action onClick)
    {
        var b = new Button(onClick) { text = "" };
        ZeroMargin(b); NoBorder(b);
        b.style.width = 152; b.style.height = 44; Radius(b, 8); Pad(b, 12, 0);
        Press(b, active ? cRaised : Color.clear, active ? cRaised : cField);
        b.style.flexDirection = FlexDirection.Row;
        b.style.alignItems = Align.Center; b.style.justifyContent = Justify.FlexStart;
        b.Add(new ArIcon(icon, 18, active ? cText : cMuted));
        var l = L(label, 13, active, active ? cText : cMuted);
        l.style.marginLeft = 10;
        b.Add(l);
        col.Add(b);
    }

    // ================================================================= BERANDA (adaptif portrait & landscape)
    void BuildHome()
    {
        cur = null;

        // ---------- Kolom kiri: apa ini + mulai
        var left = new VisualElement();
        var h1 = L("Bangun tepat", 28, true, cText); h1.style.marginBottom = -4; h1.style.whiteSpace = WhiteSpace.NoWrap;
        var h2 = L("pada titiknya", 28, true, cText); h2.style.whiteSpace = WhiteSpace.NoWrap;
        left.Add(h1); left.Add(h2);
        var sub = L("AR presisi untuk stakeout dan verifikasi as-built konstruksi sipil.", 13, false, cMuted);
        sub.style.marginTop = 6; sub.style.marginBottom = 16;
        left.Add(sub);
        var create = Btn("+ Project baru", () =>
        {
            cur = ProjectStore.CreateNew();
            ProjectStore.Save(cur);
            Show(Page.Design);
        }, BtnKind.Primary);
        create.style.alignSelf = Align.FlexStart;
        left.Add(create);
        var note = L("Data tersimpan lokal di perangkat ini. Sinkron ke server menyusul.", 12, false, cMuted);

        // ---------- Kolom kanan: daftar project
        var listPanel = Panel(0);
        var list = ProjectStore.LoadAll();
        var head = Row(); Pad(head, 16, 0); head.style.height = 40; head.style.flexShrink = 0; head.style.justifyContent = Justify.SpaceBetween;
        head.Add(Hd("Daftar project")); head.Add(Num(list.Count.ToString(CultureInfo.InvariantCulture), 12, cDim));
        listPanel.Add(head);
        var rows = isPortrait ? new VisualElement() : (VisualElement)VScroll();
        if (!isPortrait) FillScroll(rows);
        listPanel.Add(rows);
        if (list.Count == 0)
        {
            var empty = new VisualElement(); Pad(empty, 16, 16); TopLine(empty);
            empty.Add(L("Belum ada project", 14, true, cText));
            var em = L("Buat project baru, masukkan titik desain, lalu ikuti tahapnya: rencana titik, stakeout & kalibrasi, viewer, verifikasi.", 12, false, cMuted);
            em.style.marginTop = 2; empty.Add(em);
            rows.Add(empty);
        }
        int rowNo = 0;
        foreach (var p in list)
        {
            var pr = ProjectRow(p); rows.Add(pr);
            if (!pageMoved) continue;
            int wait = 90 + 45 * Mathf.Min(rowNo++, 6);
            Enter(pr, wait); pr.Q<ArConsPlanView>().Reveal(0f, 0.6f, wait);   // denah mini ikut tergambar
        }

        if (isPortrait)
        {
            var sc = VScroll();
            sc.style.flexGrow = 1;
            Pad(sc.contentContainer, Edge, Edge);
            CenterWhenShort(sc);
            var br = Brand(null); br.style.marginBottom = 12; br.style.alignSelf = Align.FlexStart;
            sc.Add(br); sc.Add(left);
            listPanel.style.marginTop = 24; listPanel.style.marginBottom = 12;
            sc.Add(listPanel); sc.Add(note);
            // Portrait tidak punya menu: tema diganti dari sini
            var themeBtn = Btn(light ? "Tema gelap" : "Tema terang / kontras tinggi", ToggleTheme, BtnKind.Secondary);
            themeBtn.style.alignSelf = Align.FlexStart; themeBtn.style.marginTop = 12;
            sc.Add(themeBtn);
            app.Add(sc);
            stage.Add(br); stage.Add(left); stage.Add(listPanel); stage.Add(note); stage.Add(themeBtn);
            return;
        }

        var col = new VisualElement(); col.style.flexGrow = 1; col.style.paddingTop = 4;
        var bar = HeaderBar(); bar.Add(Brand(null));
        col.Add(bar);
        var body = SplitBox();
        Pad(body, Edge, 0); body.style.paddingTop = 2; body.style.paddingBottom = FootGap;
        Fill(left, 0.56f); left.style.marginRight = 24; left.style.paddingTop = 20;
        var push = new VisualElement(); push.style.flexGrow = 1; left.Add(push); left.Add(note);
        Fill(listPanel, 1.44f);
        body.Add(left); body.Add(listPanel); stage.Add(left); stage.Add(listPanel);
        col.Add(body);
        app.Add(col);
    }

    // Satu project: denah mini dari titik aslinya + tahap, identitas, status, aksi
    VisualElement ProjectRow(ArConsProject p)
    {
        var row = new VisualElement();
        row.style.flexShrink = 0; Pad(row, 16, 10); TopLine(row);
        row.style.flexDirection = isPortrait ? FlexDirection.Column : FlexDirection.Row;
        row.style.alignItems = isPortrait ? Align.Stretch : Align.Center;

        var main = Row(); main.style.flexGrow = 1; main.style.flexShrink = 1; main.style.minWidth = 0;
        var thumbCol = new VisualElement(); thumbCol.style.width = 50; thumbCol.style.flexShrink = 0; thumbCol.style.marginRight = 12;
        var thumb = new ArConsPlanView(PlanColors(), true);
        thumb.style.height = 38; thumb.SetData(p);
        thumbCol.Add(thumb);
        var segs = Segments(4); segs.style.marginTop = 4;
        int done = StagePercent(p) / 25;
        for (int i = 0; i < 4; i++) segs.ElementAt(i).style.backgroundColor = i < done ? cMuted : cLineHi;
        thumbCol.Add(segs);
        main.Add(thumbCol);

        var info = new VisualElement(); Fill(info, 1);
        var nameRow = Row();
        var nm = L(p.name, 14, true, cText); Ell(nm);
        nameRow.Add(nm);
        if (p.isExample) { var ch = Chip("Contoh"); ch.style.marginLeft = 6; nameRow.Add(ch); }   // data contoh, bukan hasil uji
        var gap = new VisualElement(); gap.style.flexGrow = 1; gap.style.minWidth = 6; nameRow.Add(gap);
        bool calib = p.markers.Count >= 2;
        nameRow.Add(StatusText(p.published ? "Siap AR" : calib ? "Kalibrasi" : "Desain", p.published ? cGood : calib ? cWarn : cDim));
        info.Add(nameRow);
        var l2 = L($"{p.StageLabel} · Ta {Fmt(p.toleranceMm, 1)} mm", 12, false, cMuted); Ell(l2); info.Add(l2);
        var l3 = L($"{p.points.Count} titik, {p.markers.Count} marker · diubah {p.updatedAt}", 12, false, cDim); Ell(l3); info.Add(l3);
        main.Add(info);
        row.Add(main);

        var act = Row(); act.style.flexShrink = 0;
        if (isPortrait) { act.style.marginTop = 8; act.style.marginLeft = 62; } else act.style.marginLeft = 12;
        var open = Btn("Buka", () => Open(p), BtnKind.Secondary); Pad(open, 11, 0);
        if (isPortrait) open.style.flexGrow = 1;
        var del = IconBtn(IconKind.Trash, () => Popup("Hapus project?", $"\"{p.name}\" dan datanya dihapus permanen.", "Hapus", () => { ProjectStore.Delete(p); Leave(row, () => Show(Page.Home)); }), "Hapus");
        del.style.marginLeft = 4; if (!isPortrait) del.style.marginRight = -10;
        act.Add(open); act.Add(del);
        row.Add(act);
        return row;
    }

    // ================================================================= 1. INPUT DESAIN
    void BuildDesign()
    {
        var main = Frame(cur.name, "Desain: input titik & toleransi");
        var cols = SplitBox();

        // ---------- Panel 1: identitas project + model 3D
        var left = Pane(cols, 0.78f, true);
        var idPanel = Panel(); if (!isPortrait) Fill(idPanel, 1);
        left.Add(idPanel);
        var idBody = isPortrait ? new VisualElement() : (VisualElement)VScroll();
        if (!isPortrait) FillScroll(idBody);
        idPanel.Add(idBody);

        idBody.Add(Hd("Identitas project"));
        var r1 = Row(); r1.style.alignItems = Align.FlexEnd; r1.style.marginTop = 8;
        var nameBox = FieldBox("Nama project", TextIn(cur.name, v => cur.name = v)); Fill(nameBox, 1);
        var taField = NumField(cur.toleranceMm, v => { cur.toleranceMm = Mathf.Max(0.1f, v); cur.published = false; }, 1);
        taField.style.height = 36;
        // landscape: panel sempit, label dipendekkan supaya nama project muat utuh
        var taBox = FieldBox(isPortrait ? "Toleransi Ta (mm)" : "Ta (mm)", taField);
        taBox.style.width = isPortrait ? 96 : 64; taBox.style.marginLeft = 8; taBox.style.flexShrink = 0;
        r1.Add(nameBox); r1.Add(taBox);
        idBody.Add(r1);
        // dasar standar: kolom penuh + multibaris supaya teks panjang tidak terpotong
        var srcBox = FieldBox("Dasar standar Ta (wajib): nama standar, pasal/tabel", TextInMulti(cur.toleranceSource, v => cur.toleranceSource = v, 52));
        srcBox.style.marginTop = 12;
        idBody.Add(srcBox);

        var mh = Hd("Model 3D"); mh.style.marginTop = 16; idBody.Add(mh);
        if (buildingModelPrefab == null)
            idBody.Add(L("Belum ada prefab model. Viewer menampilkan garis desain dan titik saja. Pasang prefab (hasil impor IFC/glTF) di field Building Model Prefab pada AppUI.", 12, false, cMuted));
        else
        {
            var t = buildingModelPrefab.transform;
            string layers = string.Join(", ", new[] { "Struktur", "Kelistrikan", "BangunanJadi" }.Select(n => n + (t.Find(n) != null ? " (ada)" : " (tidak ada)")));
            idBody.Add(L("Prefab: " + buildingModelPrefab.name, 12, false, cText));
            idBody.Add(L("Lapisan: " + layers, 12, false, cMuted));
        }

        // ---------- Panel 2: tabel titik desain
        var right = Pane(cols, 1.22f, false);
        var pts = Panel(); pts.style.paddingBottom = 8; if (!isPortrait) Fill(pts, 1);
        right.Add(pts);

        var headRow = Row(); headRow.style.flexShrink = 0;
        headRow.Add(Hd("Titik desain (meter)"));
        // penanda CONTOH (hanya tampil bila data berasal dari tombol "Isi contoh")
        var exBanner = Row(); exBanner.style.flexGrow = 1; exBanner.style.marginLeft = 8;
        exBanner.Add(Chip("Contoh"));
        var exPush = new VisualElement(); exPush.style.flexGrow = 1; exBanner.Add(exPush);
        var exOff = Btn("Ini data asli", () => Popup("Tandai data asli?", "Lencana CONTOH dihapus dari project ini. Lakukan hanya bila titik sudah diganti data proyek sungguhan.", "Ya, data asli", () => { cur.isExample = false; Show(Page.Design); }), BtnKind.Ghost);
        exOff.style.color = cLink; Pad(exOff, 8, 0); exOff.style.marginTop = -12; exOff.style.marginBottom = -12; exOff.style.marginRight = -8;
        exBanner.Add(exOff);
        headRow.Add(exBanner);
        pts.Add(headRow);
        var exTxt = L("Titik ini data contoh, bukan hasil proyek.", 12, false, cWarn);
        pts.Add(exTxt);
        exBanner.style.display = exTxt.style.display = cur.isExample ? DisplayStyle.Flex : DisplayStyle.None;

        var h = TableHead(); h.style.marginTop = 2;
        var ht = Fix(Cell("Titik", true), 44); ht.style.unityTextAlign = TextAnchor.MiddleCenter; h.Add(ht);
        h.Add(InHead("X")); h.Add(InHead("Y")); h.Add(InHead("H")); h.Add(Fix(new VisualElement(), 40));
        pts.Add(h);
        var body = isPortrait ? new VisualElement() : (VisualElement)VScroll();
        if (!isPortrait) FillScroll(body);
        pts.Add(body);
        var tableHost = new VisualElement();
        body.Add(tableHost);
        var hint = L("Urutkan mengelilingi bangunan: A, B, C, D. A = (0,0), X searah A ke B, Y searah A ke D, H = tinggi.", 12, false, cDim);
        hint.style.marginTop = 4;
        body.Add(hint);

        Action Render = null;
        Render = () =>
        {
            tableHost.Clear();
            foreach (var p in cur.points)
            {
                var pt = p;
                var r = TableRow();
                var idf = Field(TextAnchor.MiddleCenter);
                idf.keyboardType = TouchScreenKeyboardType.Default;
                idf.value = pt.id ?? "";
                idf.RegisterValueChangedCallback(e => { pt.id = e.newValue.Trim(); cur.published = false; });
                r.Add(Fix(idf, 44));
                r.Add(NumCell(NumField(pt.x, v => { pt.x = v; cur.published = false; })));
                r.Add(NumCell(NumField(pt.y, v => { pt.y = v; cur.published = false; })));
                r.Add(NumCell(NumField(pt.h, v => { pt.h = v; cur.published = false; })));
                var rm = IconBtn(IconKind.Trash, () =>
                    Popup("Hapus titik?", $"Titik {pt.id} dihapus dari desain.", "Hapus", () =>
                    {
                        cur.points.Remove(pt); cur.published = false; Leave(r, Render);
                    }), "Hapus titik");
                rm.style.marginRight = -4; rm.style.marginTop = -4; rm.style.marginBottom = -4;
                r.Add(rm);
                tableHost.Add(r);
            }
            if (cur.points.Count == 0) { var none = L("Belum ada titik.", 12, false, cMuted); none.style.marginTop = 8; tableHost.Add(none); }
        };
        Render();

        var add = Btn("+ Titik", () =>
        {
            var last = cur.points.LastOrDefault();
            cur.points.Add(new PointDef { id = NextPointId(), x = last?.x ?? 0f, y = last?.y ?? 0f });
            cur.published = false;
            Render();
            // baris baru: digulir ke layar, masuk, lalu disorot sebentar
            var fresh = tableHost.ElementAt(tableHost.childCount - 1);
            Enter(fresh, 40, 0f, -8f); Flash(fresh);
            if (body is ScrollView bs) bs.schedule.Execute(() => { if (fresh.panel != null) bs.ScrollTo(fresh); }).StartingIn(40);
        }, BtnKind.Secondary);
        var ex = Btn("Isi contoh 10 x 5 m", () =>
        {
            cur.points = ArConsGeo.ExampleRectangle();
            cur.isExample = true;   // ditandai CONTOH: tampil di Beranda, Verifikasi, dan CSV
            cur.published = false;
            exBanner.style.display = exTxt.style.display = DisplayStyle.Flex;
            Render();
            for (int i = 0; i < tableHost.childCount; i++) Enter(tableHost.ElementAt(i), i * 45);
            Toast("Diisi data CONTOH (uji lapangan 10 x 5 m), bukan data proyek.");
        }, BtnKind.Secondary);
        var next = Btn("Simpan & lanjut: Titik", () => Show(Page.Plan), BtnKind.Primary);

        if (isPortrait)
        {
            var br = Row(); br.style.marginTop = 12;
            Fill(add, 1); Fill(ex, 1.6f); ex.style.marginLeft = 8;
            br.Add(add); br.Add(ex); pts.Add(br);
            Actions(null, next);
        }
        else
        {
            Pad(add, 12, 0); Pad(ex, 12, 0);
            var push = new VisualElement(); push.style.flexGrow = 1;
            Actions(right, add, ex, push, next);
            push.style.marginLeft = 0;
        }
        main.Add(cols);
    }

    string NextPointId()
    {
        for (char c = 'A'; c <= 'Z'; c++)
            if (!cur.points.Any(p => p.id == c.ToString())) return c.ToString();
        return "P" + (cur.points.Count + 1);
    }

    // ================================================================= 2. RENCANA TITIK
    void BuildPlan()
    {
        var main = Frame(cur.name, "Titik: rencana & offset marker");

        if (cur.points.Count < 3)
        {
            Blocked(main, "Titik desain belum lengkap", "Isi minimal 3 titik desain dulu.", "Ke Desain", Page.Design);
            return;
        }

        var cols = SplitBox();

        // ---------- Panel 1: denah + kontrol offset
        var left = Pane(cols, 1.12f, true);
        var planPanel = Panel(0); planPanel.style.overflow = Overflow.Hidden;
        if (!isPortrait) Fill(planPanel, 1);
        left.Add(planPanel);
        var plan = new ArConsPlanView(PlanColors());
        if (isPortrait) plan.style.height = 240; else Fill(plan, 1);
        plan.SetData(cur);
        planPanel.Add(plan);
        // garis bangunan tergambar, lalu marker keluar dari sudut ke titik offsetnya
        bool replay = markersReplay; markersReplay = false;
        if (pageMoved) plan.Reveal(0f, 0.85f, 120); else if (replay) plan.Reveal(0.45f, 0.6f, 0);

        var foot = Row(); foot.style.flexShrink = 0; Pad(foot, 16, 8); TopLine(foot);
        foot.style.justifyContent = Justify.SpaceBetween;
        var offLeft = Row();
        offLeft.Add(L("Offset (m)", 12, false, cMuted));
        var off = NumField(cur.offsetM, v => cur.offsetM = Mathf.Clamp(v, 0.03f, 5f));
        off.style.width = 76; off.style.marginLeft = 10;
        offLeft.Add(off);
        foot.Add(offLeft);
        // belum ada marker = menghitung adalah aksi utama; setelah itu aksi utamanya "Lanjut"
        var calc = Btn("Hitung posisi marker", () =>
        {
            cur.markers = ArConsGeo.OffsetMarkers(cur.points, cur.offsetM);
            cur.pairs = ArConsGeo.BuildPairs(cur.markers, null);
            cur.calibrated = false; cur.published = false;
            markersReplay = true;
            Show(Page.Plan);
            Toast($"{cur.markers.Count} marker dihitung. Kalibrasi perlu diulang.");
        }, cur.markers.Count == 0 ? BtnKind.Primary : BtnKind.Secondary);
        foot.Add(calc);
        planPanel.Add(foot);
        if (cur.offsetM < 1f || cur.offsetM > 2f)
        {
            var wb = WarnBox("Offset di luar rentang 1–2 m (wajar bila sedang uji meja skala kecil).");
            wb.style.marginLeft = 16; wb.style.marginRight = 16; wb.style.marginTop = 0; wb.style.marginBottom = 10;
            planPanel.Add(wb);
        }

        // ---------- Panel 2: koordinat pusat marker
        var right = Pane(cols, 1f, false);
        var mk0 = Panel(); if (!isPortrait) Fill(mk0, 1);
        right.Add(mk0);
        mk0.Add(Hd("Koordinat pusat marker (meter)"));

        if (cur.markers.Count == 0)
        {
            var none = L("Tekan \"Hitung posisi marker\" di atas/kiri.", 12, false, cMuted); none.style.marginTop = 8;
            mk0.Add(none);
        }
        else
        {
            var h = TableHead(); h.style.marginTop = 8;
            h.Add(Fix(Cell("ID", true), 40)); h.Add(InHead("X")); h.Add(InHead("Y")); h.Add(InHead("H"));
            mk0.Add(h);
            var sc = isPortrait ? new VisualElement() : (VisualElement)VScroll();
            if (!isPortrait) FillScroll(sc);
            mk0.Add(sc);
            foreach (var m in cur.markers)
            {
                var mk = m;
                var row = TableRow();
                row.Add(Fix(Cell(mk.id, false, cText, true), 40));
                row.Add(NumCell(NumField(mk.x, v => { mk.x = v; MarkersEdited(); plan.SetData(cur); })));
                row.Add(NumCell(NumField(mk.y, v => { mk.y = v; MarkersEdited(); plan.SetData(cur); })));
                row.Add(NumCell(NumField(mk.h, v => { mk.h = v; MarkersEdited(); })));
                sc.Add(row);
                if (replay) Enter(row, 120 + 60 * cur.markers.IndexOf(mk));
            }
            var missing = MissingInLibrary();
            if (missing == null)
                sc.Add(L("Reference Image Library belum terbaca; pastikan nama gambar sama dengan ID marker.", 12, false, cMuted));
            else if (missing.Count > 0)
                sc.Add(WarnBox("Belum ada di Reference Image Library: " + string.Join(", ", missing) + "."));
            var note = L("Cetak marker nama sama persis (M01, M02, ...). Koordinat adalah posisi PUSAT marker.", 12, false, cDim);
            note.style.marginTop = 8;
            sc.Add(note);
        }
        Actions(right, Btn("Lanjut: Stakeout & kalibrasi", () => Show(Page.Calib), cur.markers.Count == 0 ? BtnKind.Secondary : BtnKind.Primary));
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

    // ================================================================= 3-4. STAKEOUT & KALIBRASI
    void BuildCalib()
    {
        var main = Frame(cur.name, "Kalibrasi: stakeout marker");

        if (cur.markers.Count < 2)
        {
            Blocked(main, "Marker belum ada", "Hitung posisi marker di layar Titik dulu (minimal 2 marker).", "Ke Titik", Page.Plan);
            return;
        }
        int expected = cur.markers.Count * (cur.markers.Count - 1) / 2;
        if (cur.pairs.Count != expected) cur.pairs = ArConsGeo.BuildPairs(cur.markers, cur.pairs);

        var cols = SplitBox();

        // ---------- Panel 1: hasil kalibrasi + denah pasangan (garis diwarnai status)
        var left = Pane(cols, 0.78f, true);
        var c0 = Panel(); if (!isPortrait) Fill(c0, 1);
        c0.style.overflow = Overflow.Hidden;
        left.Add(c0);
        var summary = L("", 16, true, cText);
        c0.Add(summary);
        c0.Add(L("Selisih antar-marker wajib ≤ Ta (" + Fmt(cur.toleranceMm, 1) + " mm)", 12, false, cMuted));
        var segs = Segments(cur.pairs.Count); segs.style.marginTop = 10; segs.style.marginBottom = 8; segs.style.flexShrink = 0;
        c0.Add(segs);
        foreach (var sg in segs.Children()) AnimMs(sg, 0.2f, "background-color");
        var reason = L("", 12, false, cWarn);
        c0.Add(reason);
        var toDesign = Btn("Isi Ta di Desain", () => Show(Page.Design), BtnKind.Secondary);
        toDesign.style.marginTop = 8; toDesign.style.alignSelf = Align.FlexStart; toDesign.style.flexShrink = 0;
        c0.Add(toDesign);
        if (cur.published) c0.Add(L("Dipublish " + cur.updatedAt, 12, false, cDim));

        var plan = new ArConsPlanView(PlanColors());
        plan.style.marginLeft = -16; plan.style.marginRight = -16; plan.style.marginBottom = -14; plan.style.marginTop = 12;
        if (isPortrait) plan.style.height = 180; else Fill(plan, 1);
        plan.style.borderTopWidth = 1; plan.style.borderTopColor = cLine;
        c0.Add(plan);
        if (pageMoved) plan.Reveal(0f, 0.85f, 120);

        // ---------- Panel 2: tabel jarak antar-marker
        var right = Pane(cols, 1.22f, false);
        var tp = Panel(); if (isPortrait) Pad(tp, 8, 0); tp.style.paddingBottom = 8; tp.style.paddingTop = 10; if (!isPortrait) Fill(tp, 1);
        right.Add(tp);
        const float wPair = 54, wStat = 48;
        var h = TableHead();
        h.Add(Fix(Cell("Pasang", true), wPair)); h.Add(NumHead("Desain (m)")); h.Add(InHead("Ukur (m)")); h.Add(NumHead("Selisih (mm)"));
        var ht = Fix(Cell("Status", true), wStat); ht.style.marginLeft = 8; h.Add(ht);
        tp.Add(h);

        var sc = isPortrait ? new VisualElement() : (VisualElement)VScroll();
        if (!isPortrait) FillScroll(sc);
        var diffs = new List<Label>();
        var stats = new List<VisualElement>();
        Action RefreshCalib = null;

        foreach (var pc in cur.pairs)
        {
            var pair = pc;
            var r = TableRow();
            r.Add(Fix(Cell($"{pc.a}-{pc.b}", false, cText, true), wPair));
            // 4 desimal = 0,1 mm: selisih mm = (Ukur - Desain) x 1000 cocok dengan angka yang tampil
            r.Add(NumCell(NumText(Fmt((float)ArConsGeo.DesignDistanceD(cur, pc), 4), cMuted)));
            r.Add(NumCell(OptNumField(pc.measured, pc.measuredM, (has, v) =>
            {
                pair.measured = has; pair.measuredM = v;
                cur.calibrated = false; cur.published = false;
                RefreshCalib();
            })));
            var d = NumText("–", cText); diffs.Add(d); r.Add(NumCell(d));
            var s = Fix(new VisualElement(), wStat); s.style.marginLeft = 8; stats.Add(s); r.Add(s);
            sc.Add(r);
        }
        tp.Add(sc);

        Action doPublish = () =>
        {
            cur.calibrated = true; cur.published = true;
            ProjectStore.Save(cur);
            Show(Page.Viewer);
            Toast("Project dikunci & dipublish (tersimpan di perangkat; sinkron server menyusul).");
        };
        var publish = Btn("Kunci & publish", doPublish, BtnKind.Primary);
        Actions(right, publish);
        main.Add(cols);

        bool first = true, wasReady = false;
        var seen = new int[cur.pairs.Count];   // status terakhir tiap pasangan: 0 kosong, 1 OK, 2 ulang. Animasi hanya saat berubah.
        RefreshCalib = () =>
        {
            int measured = 0, fail = 0;
            var failCount = new Dictionary<string, int>();
            var lines = new List<(string a, string b, Color c)>();
            for (int i = 0; i < cur.pairs.Count; i++)
            {
                var pc = cur.pairs[i];
                float e = ArConsGeo.PairErrorMm(cur, pc);
                stats[i].Clear();
                if (!pc.measured || float.IsNaN(e))
                {
                    diffs[i].text = "–"; diffs[i].style.color = cDim;
                    stats[i].Add(L("–", 12, false, cDim));
                    segs.ElementAt(i).style.backgroundColor = cLineHi;
                    lines.Add((pc.a, pc.b, cLineHi));
                    seen[i] = 0;
                    continue;
                }
                measured++;
                bool ok = Mathf.Abs(e) <= cur.toleranceMm;
                Color sc0 = ok ? cGood : cBad;
                diffs[i].text = Fmt(e, 1); diffs[i].style.color = ok ? cText : cBad;
                stats[i].Add(StatusText(ok ? "OK" : "Ulang", sc0));
                int now = ok ? 1 : 2;
                if (!first && seen[i] != now) Pop(stats[i], 0, 0.7f);
                seen[i] = now;
                segs.ElementAt(i).style.backgroundColor = sc0;
                lines.Add((pc.a, pc.b, sc0));
                if (!ok)
                {
                    fail++;
                    failCount[pc.a] = failCount.TryGetValue(pc.a, out int x) ? x + 1 : 1;
                    failCount[pc.b] = failCount.TryGetValue(pc.b, out int y) ? y + 1 : 1;
                }
            }
            plan.SetData(cur, lines);

            var reasons = new List<string>();
            if (measured < cur.pairs.Count)
            {
                summary.text = $"{measured}/{cur.pairs.Count} pasangan sudah diukur";
                summary.style.color = cText;
                reasons.Add("Ukur semua pasangan.");
            }
            else if (fail > 0)
            {
                string worst = failCount.OrderByDescending(kv => kv.Value).First().Key;
                summary.text = $"{fail} pasangan melewati Ta";
                summary.style.color = cBad;
                reasons.Add($"Periksa / pasang ulang marker {worst} (tahap 3), lalu ukur lagi.");
            }
            else
            {
                summary.text = "Semua pasangan dalam toleransi";
                summary.style.color = cGood;
            }
            if (string.IsNullOrWhiteSpace(cur.toleranceSource))
                reasons.Add("Isi dasar standar Ta di layar Desain.");

            reason.text = string.Join("\n", reasons);
            reason.style.display = reasons.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            toDesign.style.display = string.IsNullOrWhiteSpace(cur.toleranceSource) ? DisplayStyle.Flex : DisplayStyle.None;
            bool ready = reasons.Count == 0;
            SetPrimaryEnabled(publish, ready);
            if (ready && !wasReady && !first) Nudge(publish);   // semua syarat terpenuhi: tombolnya memanggil sekali
            wasReady = ready; first = false;
        };
        RefreshCalib();
    }

    // ================================================================= 6. VIEWER AR (adaptif portrait & landscape)
    void BuildViewer()
    {
        EnterViewer();

        // Tombol menu (kiri atas) selalu ada; Kunci ulang / Keluar ada di dalam menu
        // Kiri atas: nama project + status (di portrait turun di bawah kartu akurasi)
        var topLeft = HudCard();
        if (isPortrait) { topLeft.style.left = HudEdge; topLeft.style.right = HudEdge; topLeft.style.top = 154; }
        else { topLeft.style.position = Position.Relative; topLeft.style.maxWidth = Length.Percent(100); topLeft.style.minHeight = 44; }
        Pad(topLeft, isPortrait ? 14 : 11, 3);
        var nameRow = Row();
        var pname = L(cur.name, 13, true, cText); Ell(pname);
        nameRow.Add(pname);
        if (cur.isExample) { var ch = Chip("Contoh"); ch.style.marginLeft = 8; nameRow.Add(ch); }
        topLeft.Add(nameRow);
        vSubTitle = L("Menyiapkan kamera AR...", 12, false, cMuted); Ell(vSubTitle);
        topLeft.Add(vSubTitle);
        if (!cur.published) topLeft.Add(L("Belum dikalibrasi & publish: hanya untuk uji.", 12, false, cWarn));
        if (localizer == null) topLeft.Add(L("SiteLocalizer tidak ditemukan di scene.", 12, false, cBad));
        if (isPortrait) app.Add(topLeft);
        else
        {
            // ruang antara tombol menu dan kartu akurasi: keterangan panjang dipotong "…", tidak menabrak kartu
            var slot = new VisualElement { pickingMode = PickingMode.Ignore };
            slot.style.position = Position.Absolute; slot.style.alignItems = Align.FlexStart;
            slot.style.left = HudEdge + 52f; slot.style.right = HudEdge + AccW + 10f; slot.style.top = 16;
            slot.Add(topLeft); app.Add(slot);
        }

        // Kanan atas: indikator akurasi = elemen paling menonjol. Angka mm besar + KATA status + penggaris Ta.
        var accCard = HudCard();
        accCard.style.right = HudEdge; accCard.style.top = 16;
        if (isPortrait) accCard.style.left = HudEdge + 52f; else accCard.style.width = AccW;
        Pad(accCard, 14, 10);
        var accHead = Row(); accHead.style.justifyContent = Justify.SpaceBetween;
        accHead.Add(L("Akurasi saat ini", 12, false, cMuted)); accHead.Add(L("Ta " + Fmt(cur.toleranceMm, 1) + " mm", 12, false, cMuted));
        accCard.Add(accHead);
        var valRow = Row(); valRow.style.justifyContent = Justify.SpaceBetween; valRow.style.marginTop = -4; valRow.style.height = 48;
        vAccVal = BigNum(valRow, 38f, 14f);

        // lencana status: kata + warna latar (tetap terbaca bila buta warna)
        vAccBadge = new VisualElement();
        vAccBadge.style.backgroundColor = cRaised; Radius(vAccBadge, 6); Pad(vAccBadge, 9, 3); vAccBadge.style.flexShrink = 0;
        vAccLabel = L("Belum terkunci", 12, true, cText); vAccLabel.style.whiteSpace = WhiteSpace.NoWrap;
        vAccBadge.Add(vAccLabel);
        AnimMs(vAccBadge, 0.18f, "background-color", "opacity");
        vAccCard = accCard;
        valRow.Add(vAccBadge);
        accCard.Add(valRow);
        vRuler = new TaRuler(cGood, cWarn, cBad, cText, cMuted);
        accCard.Add(vRuler);
        vAccHint = L("", 12, false, cMuted); vAccHint.style.marginTop = 2;
        accCard.Add(vAccHint);
        app.Add(accCard);

        // Panel detail marker (buka/tutup lewat tombol Detail)
        vDetailBox = HudCard();
        vDetailBox.style.left = HudEdge; vDetailBox.style.top = isPortrait ? 208 : 72;
        if (isPortrait) vDetailBox.style.right = HudEdge; else vDetailBox.style.width = 320;
        Pad(vDetailBox, 14, 10);
        vDetailBox.Add(Hd("Detail marker"));
        vDetail = L("–", 12, false, cMuted); vDetail.style.marginTop = 2;
        vDetailBox.Add(vDetail);
        vDetailBox.style.display = DisplayStyle.None;
        app.Add(vDetailBox);

        // Toast AR
        vToastBox = HudCard();
        vToastBox.style.bottom = ViewerToastY;
        vToastBox.style.alignSelf = Align.Center;
        Pad(vToastBox, 14, 8);
        vToast = L("", 12, false, cText);
        vToastBox.Add(vToast);
        vToastBox.style.display = DisplayStyle.None;
        app.Add(vToastBox);

        // Kontrol bawah: satu baris di landscape supaya kamera lebih luas, bertumpuk di portrait
        var bottom = HudCard();
        bottom.style.left = HudEdge; bottom.style.right = HudEdge; bottom.style.bottom = 16;
        Pad(bottom, 8, 8);
        if (buildingModelPrefab == null)
        {
            var nm = L("Model 3D belum dipasang: mode & progres belum berpengaruh.", 12, false, cMuted);
            nm.style.marginLeft = 4; nm.style.marginBottom = 6; bottom.Add(nm);
        }
        var row1 = new VisualElement();
        row1.style.flexDirection = isPortrait ? FlexDirection.Column : FlexDirection.Row;
        if (!isPortrait) row1.style.alignItems = Align.Center;

        // Mode tampilan (persis 3 mode asli)
        var modes = Row();
        modes.style.flexShrink = 0; modes.style.height = 44;
        modes.style.backgroundColor = cField; Radius(modes, 8); Pad(modes, 3, 3);
        vModeButtons.Clear();
        foreach (var m in new[] { "Struktur", "Kelistrikan", "Bangunan jadi" })
        {
            var mode = m;
            var b = new Button(() => { viewMode = mode; ApplyMode(); RefreshModeButtons(); }) { text = mode };
            ZeroMargin(b); NoBorder(b); Pad(b, 10, 0); Radius(b, 5);
            b.userData = mode;
            b.style.height = 38; b.style.fontSize = 12; b.style.whiteSpace = WhiteSpace.NoWrap;
            if (fMed != null) b.style.unityFont = fMed;
            b.style.unityFontStyleAndWeight = FontStyle.Normal;
            if (isPortrait) b.style.flexGrow = 1;
            Tap(b);
            vModeButtons.Add(b);
            modes.Add(b);
        }
        RefreshModeButtons();
        row1.Add(modes);

        // Slider progres
        var progWrap = new VisualElement();
        if (isPortrait) { progWrap.style.marginTop = 8; progWrap.style.marginBottom = 8; Pad(progWrap, 4, 0); }
        else { Fill(progWrap, 1); progWrap.style.marginLeft = 14; progWrap.style.marginRight = 14; }
        var progHead = Row(); progHead.style.justifyContent = Justify.SpaceBetween;
        progHead.Add(L("Progres", 12, false, cMuted));
        var progLabel = Num($"{progressPct:0}%", 12, cText);
        progHead.Add(progLabel);
        progWrap.Add(progHead);
        var slider = new Slider(0f, 100f) { value = progressPct };
        ZeroMargin(slider);
        var sliderFill = StyleSlider(slider, progressPct);
        slider.RegisterValueChangedCallback(e =>
        {
            progressPct = e.newValue;
            progLabel.text = $"{progressPct:0}%";
            if (sliderFill != null) sliderFill.style.width = Length.Percent(progressPct);
            ApplyMode();
        });
        // kenop membesar selama digeser: terasa "terpegang" walau tertutup jari
        var knob = slider.Q("unity-dragger");
        if (knob != null) AnimMs(knob, 0.12f, "scale");
        void Grab(bool on) { if (knob != null) { float ks = on ? 1.5f : 1f; knob.style.scale = new Scale(new Vector3(ks, ks, 1f)); } }
        // ponytail: drag manual; Slider bawaan sering tidak menerima klik di panel ini
        bool dragging = false;
        void SetFromPointer(Vector2 lp)
        {
            float w = slider.contentRect.width; if (w <= 0) return;
            slider.value = Mathf.Clamp01((lp.x - 6f) / (w - 12f)) * 100f;
        }
        slider.style.height = 24;
        slider.RegisterCallback<PointerDownEvent>(e => { dragging = true; Grab(true); slider.CapturePointer(e.pointerId); SetFromPointer(e.localPosition); e.StopPropagation(); }, TrickleDown.TrickleDown);
        slider.RegisterCallback<PointerMoveEvent>(e => { if (dragging) { SetFromPointer(e.localPosition); e.StopPropagation(); } }, TrickleDown.TrickleDown);
        slider.RegisterCallback<PointerUpEvent>(e => { dragging = false; Grab(false); slider.ReleasePointer(e.pointerId); e.StopPropagation(); }, TrickleDown.TrickleDown);
        progWrap.Add(slider);
        row1.Add(progWrap);

        Action<bool> applyFull = null;
        // Aksi. Satu tombol utama (biru): "Kunci" saat belum terkunci, "Verifikasi" setelah terkunci.
        // Kunci ulang / Keluar ada di menu (ikon 3 garis).
        vLockNow = Btn("Kunci", () =>
        {
            if (localizer != null && localizer.IsLocked) Show(Page.Verify);
            else localizer?.TryLock();
        }, BtnKind.Primary);
        vLockNow.style.width = isPortrait ? StyleKeyword.Auto : (StyleLength)108f;
        var detail = Btn("Detail marker", () =>
        {
            bool show = vDetailBox.style.display.value == DisplayStyle.None;
            vDetailBox.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (show) Enter(vDetailBox, 0, 0f, -8f);
            if (show && localizer != null) vDetail.text = localizer.MarkerSummary();
        }, BtnKind.Secondary);
        Pad(detail, 12, 0);
        var fsBtn = IconBtn(IconKind.Expand, () => { vFull = true; applyFull?.Invoke(menuOpen); }, "Layar penuh");
        Border(fsBtn, 1, cLine);

        var actRow = Row();
        if (isPortrait) { Fill(detail, 1); Fill(vLockNow, 1.3f); }
        detail.style.marginLeft = 6; vLockNow.style.marginLeft = 6;
        actRow.Add(fsBtn); actRow.Add(detail); actRow.Add(vLockNow);
        row1.Add(actRow);
        bottom.Add(row1);
        app.Add(bottom);

        // Menu terbuka ATAU layar penuh = HUD disembunyikan. Layar penuh menyisakan chip akurasi mini + tombol keluar.
        AddMenu(full => applyFull?.Invoke(full));
        // kartu atas masuk dari atas, kontrol dari bawah; saat layar penuh keluar ke arah yang sama
        var drawers = new[] { new Drawer(topLeft, -16f), new Drawer(accCard, -16f), new Drawer(bottom, 20f) };

        // Chip akurasi mini (layar penuh): angka mm + KATA status + warna. Selalu tampil, jadi peringatan tidak hilang.
        vMini = new VisualElement();
        vMini.style.position = Position.Absolute; vMini.style.left = HudEdge; vMini.style.top = 16;
        vMini.style.height = 44; vMini.style.justifyContent = Justify.Center;
        Radius(vMini, 12); Pad(vMini, 14, 0);
        vMiniTxt = Num("–", 14, cText); if (fMed != null) vMiniTxt.style.unityFont = fMed;
        vMini.Add(vMiniTxt);
        app.Add(vMini);

        var exitFs = Btn("Keluar layar penuh", () => { vFull = false; applyFull?.Invoke(menuOpen); }, BtnKind.Secondary);
        exitFs.style.position = Position.Absolute; exitFs.style.right = HudEdge; exitFs.style.top = 16;
        app.Add(exitFs);

        // Ketuk area kamera = tampil/sembunyi HUD. Ditambah paling awal supaya semua HUD ada di atasnya.
        var tap = new VisualElement();
        Cover(tap);
        tap.RegisterCallback<ClickEvent>(_ => { if (menuOpen) return; vFull = !vFull; applyFull?.Invoke(menuOpen); });
        app.Insert(0, tap);

        applyFull = menu =>
        {
            bool hide = menu || vFull;
            foreach (var d in drawers) d.Set(!hide);
            vToastBox.style.display = hide ? DisplayStyle.None : DisplayStyle.Flex;
            bool mini = vFull && !menu;
            if (mini && vMini.style.display.value == DisplayStyle.None) { Enter(vMini, 0, 0f, -10f); Enter(exitFs, 60, 0f, -10f); }
            vMini.style.display = mini ? DisplayStyle.Flex : DisplayStyle.None;
            exitFs.style.display = mini ? DisplayStyle.Flex : DisplayStyle.None;
            if (menuBtn != null) menuBtn.style.display = vFull ? DisplayStyle.None : DisplayStyle.Flex;
            if (hide) vDetailBox.style.display = DisplayStyle.None;
            SetImmersive(vFull);
            SyncMini();
        };
        vMini.style.display = DisplayStyle.None;
        applyFull(menuOpen);

        vWasLocked = localizer != null && localizer.IsLocked;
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
        motion = false;   // gambar diambil dalam keadaan akhir, bukan di tengah animasi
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
        vFull = keepFull; menuOpen = keepMenu; SetImmersive(false); motion = animasi;
        cur = keepPage == Page.Home ? null : proj;
        Show(keepPage);
        Debug.Log("[ARCons] UI diekspor ke: " + dir);
    }

    // Salin angka/kata/warna kartu akurasi ke chip mini (layar penuh)
    void SyncMini()
    {
        if (vMini == null || vAccVal == null) return;
        vMiniTxt.text = $"{vAccVal.text} mm · {vAccLabel.text}";
        vMini.style.backgroundColor = vAccBadge.style.backgroundColor.value;
        vMiniTxt.style.color = vAccLabel.style.color.value;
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
        void SetStatus(string word, string hint, Color bg, Color fg, float accMm)
        {
            // angka tampil apa adanya (tanpa animasi); hanya lencana yang berdenyut sekali saat statusnya berganti
            if (vAccLabel.text != word) { vAccLabel.text = word; Pop(vAccBadge, 0, 0.8f); }
            vAccLabel.style.color = fg;
            vAccBadge.style.backgroundColor = bg;
            vAccHint.text = hint;
            // skala 0 .. 1,4 x batas kuning: batas Ta dan faktor x Ta selalu kelihatan
            vRuler.Set(accMm, localizer.goodMm, localizer.warnMm, localizer.warnMm * 1.4f, Fmt(warnFactor, 1) + " Ta", 0.18f);
        }
        // sedang mengunci: lencana berkedip pelan sampai selesai
        vAccBadge.style.opacity = motion && localizer.IsLockPending && Mathf.FloorToInt(Time.unscaledTime * 2.5f) % 2 == 1 ? 0.55f : 1f;
        if (localizer.IsLockPending)
        {
            vSubTitle.text = "Membuat anchor...";
            vAccVal.text = "…";
            SetStatus("Mengunci", "Tahan perangkat diam sebentar", cRaised, cText, float.NaN);
        }
        else if (!locked)
        {
            vSubTitle.text = $"Siap {localizer.ReadyMarkerCount}/{localizer.MarkerCount} marker · jarak maks {Fmt(localizer.maxCameraDistance, 1)} m";
            vAccVal.text = "–";
            SetStatus("Belum terkunci", "Arahkan kamera ke marker, lalu tekan Kunci", cRaised, cText, float.NaN);
        }
        else
        {
            float acc = localizer.CurrentAccuracyMm(out bool live);
            Color col; string word, hint;
            if (float.IsNaN(acc)) { col = cRaised; word = "Belum terukur"; hint = "Akurasi belum bisa dihitung"; }
            else if (acc <= localizer.goodMm) { col = cGood; word = "Baik"; hint = "Layak patokan (≤ Ta)"; }
            else if (acc <= localizer.warnMm) { col = cWarn; word = "Waspada"; hint = "Hanya visualisasi, di atas Ta"; }
            else { col = cBad; word = "Buruk"; hint = "Kunci ulang lewat menu"; }

            vSubTitle.text = $"{localizer.LockNote} · RMS {Fmt(localizer.LockRmsMm, 1)} mm · {(live ? "drift marker terlihat" : "residu saat kunci")}";
            vAccVal.text = float.IsNaN(acc) ? "–" : "±" + Fmt(acc, acc < 10f ? 1 : 0);
            SetStatus(word, hint, col, float.IsNaN(acc) ? cText : cOnStatus, acc);
            if (!vWasLocked) FlashBorder(vAccCard, col);   // baru saja terkunci
        }
        vWasLocked = locked;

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
        SetPrimaryEnabled(vLockNow, locked || (!localizer.IsLockPending && localizer.ReadyMarkerCount > 0));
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
            b.style.backgroundColor = on ? (light ? Color.white : cHover) : Color.clear;
            b.style.color = on ? cText : cMuted;
        }
    }

    // ================================================================= 7. VERIFIKASI AS-BUILT
    void BuildVerify()
    {
        var main = Frame($"{cur.name} · Ta {Fmt(cur.toleranceMm, 1)} mm", "Verifikasi as-built");

        if (cur.points.Count == 0)
        {
            Blocked(main, "Belum ada titik desain", "", "Ke Desain", Page.Design);
            return;
        }

        foreach (var p in cur.points)
            if (!cur.asBuilt.Any(r => r.pointId == p.id)) cur.asBuilt.Add(new AsBuiltRow { pointId = p.id });

        var cols = SplitBox();

        // ---------- Panel 1: ringkasan statistik galat
        var left = Pane(cols, 0.85f, true);
        var sum = Panel(); if (!isPortrait) Fill(sum, 1);
        left.Add(sum);
        var sumBody = isPortrait ? new VisualElement() : (VisualElement)VScroll();
        if (!isPortrait) FillScroll(sumBody);
        sum.Add(sumBody);

        // Angka penentu = galat maks (dibandingkan dengan Ta). Susunannya sama dengan kartu akurasi Viewer.
        var headRow = Row(); headRow.style.justifyContent = Justify.SpaceBetween;
        headRow.Add(L("Galat maks", 12, false, cMuted));
        headRow.Add(Num($"Ta {Fmt(cur.toleranceMm, 1)} mm", 12, cMuted));
        sumBody.Add(headRow);
        var vRow = Row(); vRow.style.justifyContent = Justify.SpaceBetween; vRow.style.marginTop = 2; vRow.style.marginBottom = 4;
        var sMax = BigNum(vRow, 38f, 14f);
        var verdictBadge = new VisualElement();
        Radius(verdictBadge, 7); Pad(verdictBadge, 12, 4); verdictBadge.style.flexShrink = 0;
        var verdict = L("", 15, true, cText); verdict.style.whiteSpace = WhiteSpace.NoWrap;
        verdictBadge.Add(verdict);
        vRow.Add(verdictBadge);
        sumBody.Add(vRow);
        var ruler = new TaRuler(cGood, cWarn, cBad, cText, cMuted);
        sumBody.Add(ruler);
        var verdictNote = L("", 12, false, cMuted); verdictNote.style.marginTop = 2;
        sumBody.Add(verdictNote);

        // statistik lengkap galat (jarak 2D per titik): n, rata-rata, SD, RMSE (maks dan Ta sudah di atas)
        var grid = Row(); grid.style.marginTop = 12; grid.style.paddingTop = 12; TopLine(grid);
        grid.style.justifyContent = Justify.SpaceBetween; grid.style.alignItems = Align.FlexEnd;
        Label StatCell(string name, bool mm)
        {
            var c = new VisualElement();
            c.Add(L(name, 12, false, cMuted));
            var line = Row(); line.style.marginTop = 1;
            var v = BigNum(line, 19f, mm ? 12f : 0f);
            c.Add(line); grid.Add(c);
            return v;
        }
        var sN = StatCell("n titik", false); var sMean = StatCell("Rata-rata", true); var sSd = StatCell("SD", true); var sRmse = StatCell("RMSE", true);
        sumBody.Add(grid);

        var counts = Row(); counts.style.marginTop = 12;
        Label Count(string sub, float left0)
        {
            var v = Num("0", 13, cText); if (fMed != null) v.style.unityFont = fMed; v.style.marginLeft = left0;
            var s = L(sub, 12, false, cMuted); s.style.marginLeft = 5; s.style.whiteSpace = WhiteSpace.NoWrap;
            counts.Add(v); counts.Add(s);
            return v;
        }
        var numPass = Count("lolos Ta", 0); var numFail = Count("melebihi", 16);
        sumBody.Add(counts);
        if (cur.isExample)
        {
            var exNote = L("Angka berasal dari data CONTOH, bukan hasil uji proyek.", 12, false, cWarn);
            exNote.style.marginTop = 8;
            sumBody.Add(exNote);
        }

        // ---------- Panel 2: hasil ukur (meter)
        var right = Pane(cols, 1.15f, false);
        var tp = Panel(); tp.style.paddingBottom = 8; tp.style.paddingTop = 10; if (!isPortrait) Fill(tp, 1);
        right.Add(tp);
        tp.Add(Hd("Hasil ukur (meter)"));
        const float wPt = 38, wPlan = 78;
        var hdr = TableHead(); hdr.style.marginTop = 4;
        hdr.Add(Fix(Cell("Titik", true), wPt)); var hp = Fix(Cell("Rencana", true), wPlan); hp.style.unityTextAlign = TextAnchor.MiddleRight; hdr.Add(hp);
        hdr.Add(InHead("X ukur")); hdr.Add(InHead("Y ukur")); var hg = NumHead("Galat (mm)"); hg.style.flexGrow = 1.2f; hdr.Add(hg);
        tp.Add(hdr);

        var sc = isPortrait ? new VisualElement() : (VisualElement)VScroll();
        if (!isPortrait) FillScroll(sc);
        var dLabels = new List<Label>();
        var statusBoxes = new List<VisualElement>();
        Action RefreshVerify = null;

        foreach (var p in cur.points)
        {
            var m = cur.asBuilt.First(a => a.pointId == p.id);
            var row = TableRow();
            var ptCell = Row(); Fix(ptCell, wPt);
            var stBox = new VisualElement(); stBox.style.width = 16; stBox.style.height = 16; stBox.style.marginRight = 7; stBox.style.flexShrink = 0;
            statusBoxes.Add(stBox);
            ptCell.Add(stBox); ptCell.Add(L(p.id, 14, true, cText));
            row.Add(ptCell);
            // X dan Y rencana di kolom sendiri supaya komanya segaris
            var plan = Fix(Row(), wPlan);
            var px = NumText(Fmt(p.x, 2), cMuted); Fill(px, 1); var py = NumText(Fmt(p.y, 2), cMuted); Fill(py, 1);
            plan.Add(px); plan.Add(py);
            row.Add(plan);

            bool hasX = m.filled, hasY = m.filled;
            row.Add(NumCell(OptNumField(m.filled, m.xM, (has, v) => { hasX = has; m.xM = v; m.filled = hasX && hasY; RefreshVerify(); })));
            row.Add(NumCell(OptNumField(m.filled, m.yM, (has, v) => { hasY = has; m.yM = v; m.filled = hasX && hasY; RefreshVerify(); })));

            var d = NumText("–", cDim, true); dLabels.Add(d); var dc = NumCell(d); dc.style.flexGrow = 1.2f; row.Add(dc);
            sc.Add(row);
        }
        tp.Add(sc);
        var help = L("Ekspor CSV menyimpan file .csv di perangkat. Salin CSV menyalin isinya ke clipboard untuk ditempel (WhatsApp/Excel).", 12, false, cDim);
        help.style.marginTop = 8;
        sc.Add(help);

        // Lokasi file setelah ekspor: tepat di atas tombol supaya langsung terlihat
        var pathBox = new VisualElement();
        pathBox.style.display = DisplayStyle.None; pathBox.style.flexShrink = 0;
        pathBox.style.backgroundColor = cRaised; Radius(pathBox, 8); Pad(pathBox, 12, 8);
        if (isPortrait) pathBox.style.marginBottom = 8; else pathBox.style.marginTop = 8;
        pathBox.style.flexDirection = FlexDirection.Row; pathBox.style.alignItems = Align.Center;
        var pathLabel = L("", 12, false, cText);
        pathLabel.style.flexGrow = 1; pathLabel.style.flexShrink = 1; pathLabel.style.minWidth = 0;
        pathLabel.selection.isSelectable = true;   // path bisa disalin
        string exportedDir = null;
        // ponytail: OpenURL file:// jalan di Windows/Mac/Linux & Editor; di HP pakai Salin CSV (persistentDataPath tidak bisa dibuka)
        var openDir = Btn("Buka folder", () => { if (exportedDir != null) Application.OpenURL("file:///" + exportedDir.Replace('\\', '/')); }, BtnKind.Ghost);
        openDir.style.color = cLink; openDir.style.marginTop = -8; openDir.style.marginBottom = -8; openDir.style.marginRight = -8;
        pathBox.Add(pathLabel); pathBox.Add(openDir);
        FootHost(right).Add(pathBox);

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
        var copyBtn = Btn("Salin CSV", () =>
        {
            ProjectStore.Save(cur);
            GUIUtility.systemCopyBuffer = CsvExport.BuildVerificationCsv(cur, AccuracyStats.Compute(cur));
            Toast("CSV disalin ke clipboard (siap tempel ke WhatsApp/Excel).");
        }, BtnKind.Secondary);
        Actions(right, copyBtn, Btn("Ekspor CSV", doExport, BtnKind.Primary));
        main.Add(cols);

        bool first = true; int lastVerdict = -1;
        var seen = new int[cur.points.Count];   // status terakhir tiap titik: 0 kosong, 1 lolos, 2 melebihi
        RefreshVerify = () =>
        {
            // baru masuk layar: angka menghitung naik. Saat mengisi: bergerak singkat ke nilai baru. Tema/rotasi: langsung.
            float sec = !first ? 0.22f : pageMoved ? 0.6f : 0f;
            var s = AccuracyStats.Compute(cur);
            int passCount = 0, failCount = 0;
            for (int i = 0; i < s.rows.Count && i < dLabels.Count; i++)
            {
                float d = s.rows[i].dMm;
                statusBoxes[i].Clear();
                if (float.IsNaN(d))
                {
                    dLabels[i].text = "–"; dLabels[i].style.color = cDim;
                    statusBoxes[i].Add(StatusSquare(cLineHi, false, false));
                    seen[i] = 0;
                    continue;
                }
                bool ok = d <= s.taMm;
                if (ok) passCount++; else failCount++;
                dLabels[i].text = Fmt(d, 1);
                dLabels[i].style.color = ok ? cText : cBad;
                statusBoxes[i].Add(StatusSquare(ok ? cGood : cBad, ok, !ok));
                int now = ok ? 1 : 2;
                if (first ? pageMoved : seen[i] != now) Pop(statusBoxes[i], first ? 220 + 70 * i : 0, 0.3f);
                seen[i] = now;
            }

            numPass.text = passCount.ToString(CultureInfo.InvariantCulture);
            numFail.text = failCount.ToString(CultureInfo.InvariantCulture);
            numPass.style.color = passCount > 0 ? cGood : cText; numFail.style.color = failCount > 0 ? cBad : cText;

            sN.text = s.n.ToString(CultureInfo.InvariantCulture);
            CountTo(sMean, s.meanMm, 1, sec); CountTo(sSd, s.sdMm, 1, sec);
            CountTo(sMax, s.maxMm, 1, sec); CountTo(sRmse, s.rmseMm, 1, sec);

            float scale = s.n == 0 ? s.taMm * 1.5f : Mathf.Max(s.taMm * 1.5f, s.maxMm * 1.05f);   // skala: sampai 1,5 x Ta atau sedikit di atas maks
            ruler.Set(s.n == 0 ? float.NaN : s.maxMm, s.taMm, float.NaN, scale, null, sec);
            if (s.n == 0)
            {
                verdict.style.fontSize = 13; verdict.text = "Belum ada data"; verdict.style.color = cText; verdictBadge.style.backgroundColor = cRaised;
                verdictNote.text = "Isi X/Y ukur minimal satu titik.";
            }
            else
            {
                bool pass = s.Pass;
                verdict.style.fontSize = 15; verdict.text = pass ? "PASS" : "FAIL"; verdict.style.color = cOnStatus; verdictBadge.style.backgroundColor = pass ? cGood : cBad;
                verdictNote.text = pass ? "Galat maks tidak melebihi Ta." : "Galat maks melebihi Ta.";
            }
            int verdictNow = s.n == 0 ? 0 : s.Pass ? 1 : 2;
            if (first ? pageMoved && verdictNow > 0 : verdictNow != lastVerdict) Pop(verdictBadge, first ? 160 : 0, 0.8f);
            lastVerdict = verdictNow; first = false;
        };
        RefreshVerify();
    }

    // ================================================================= komponen UI
    static Color Hex(string h, float a = 1f)
    {
        ColorUtility.TryParseHtmlString(h, out var c);
        c.a = a;
        return c;
    }

    // Hanken Grotesk. Medium untuk label & tombol, SemiBold untuk judul (>= 15). Bila berkas tidak ada: Jost Bold lama.
    static Font fReg, fMed, fSemi;
    static Label L(string t, float size, bool strong, Color color)
    {
        var l = new Label(t);
        var f = !strong ? null : size >= 15f ? fSemi : fMed;
        if (f != null) l.style.unityFont = f;
        l.style.fontSize = size;
        l.style.color = color;
        l.style.unityFontStyleAndWeight = strong && f == null ? FontStyle.Bold : FontStyle.Normal;
        l.style.whiteSpace = WhiteSpace.Normal;
        l.style.marginLeft = 0; l.style.marginRight = 0; l.style.marginTop = 0; l.style.marginBottom = 0;
        Pad(l, 0, 0);
        return l;
    }

    // Angka: tidak pernah terpotong ke baris baru
    static Label Num(string t, float size, Color color)
    {
        var l = L(t, size, false, color);
        l.style.whiteSpace = WhiteSpace.NoWrap;
        return l;
    }

    // Angka besar + satuan kecil sejajar garis dasar. Mengembalikan label angkanya.
    static Label BigNum(VisualElement parent, float size, float unitSize)
    {
        var r = Row(); r.style.alignItems = Align.FlexEnd; r.style.flexShrink = 0;
        var v = Num("–", size, cText);
        if (fMed != null) v.style.unityFont = fMed;
        v.style.letterSpacing = size >= 30f ? -0.8f : -0.2f;
        r.Add(v);
        if (unitSize > 0f)
        {
            var u = L("mm", unitSize, false, cMuted);
            u.style.marginLeft = size >= 30f ? 5 : 3; u.style.marginBottom = (size - unitSize) * 0.24f;
            r.Add(u);
        }
        parent.Add(r);
        return v;
    }

    // Judul kelompok
    static Label Hd(string t) { var l = L(t, 13, true, cText); l.style.whiteSpace = WhiteSpace.NoWrap; l.style.flexShrink = 0; return l; }

    // Penanda data CONTOH: teks kuning beroutline tipis
    static VisualElement Chip(string text)
    {
        var c = new VisualElement();
        Border(c, 1, new Color(cWarn.r, cWarn.g, cWarn.b, 0.5f)); Radius(c, 5); Pad(c, 6, 0); c.style.flexShrink = 0;
        var l = L(text, 12, false, cWarn); l.style.whiteSpace = WhiteSpace.NoWrap;
        c.Add(l);
        return c;
    }

    // Status = titik warna + kata
    static VisualElement StatusText(string word, Color col)
    {
        var r = Row(); r.style.flexShrink = 0;
        var d = new VisualElement(); d.style.width = 7; d.style.height = 7; Radius(d, 3.5f); d.style.backgroundColor = col; d.style.marginRight = 6; d.style.marginTop = 2;   // sejajar tengah huruf
        var l = L(word, 12, true, cText); l.style.whiteSpace = WhiteSpace.NoWrap;
        r.Add(d); r.Add(l);
        return r;
    }

    static VisualElement Segments(int n)
    {
        var r = Row();
        for (int i = 0; i < n; i++)
        {
            var s = new VisualElement(); s.style.height = 3; Fill(s, 1); Radius(s, 1.5f);
            if (i > 0) s.style.marginLeft = 2;
            r.Add(s);
        }
        return r;
    }

    // ---------- tabel: kolom teks lebar tetap, kolom angka berbagi sisa lebar dan rata kanan
    static VisualElement TableHead()
    {
        var r = Row(); r.style.flexShrink = 0; r.style.height = 21;
        return r;
    }

    static VisualElement TableRow()
    {
        var r = Row(); r.style.flexShrink = 0; r.style.height = 38; TopLine(r);
        return r;
    }

    static Label Cell(string t, bool header, Color? col = null, bool medium = false)
    {
        var l = L(t, header ? 12 : 13, medium, col ?? (header ? cDim : cText));
        l.style.whiteSpace = WhiteSpace.NoWrap; l.style.unityTextAlign = TextAnchor.MiddleLeft;
        return l;
    }

    const float NumPad = 8f;   // jarak dalam kolom angka hitungan dan kotak isian
    static Label NumText(string t, Color col, bool medium = false)
    {
        var l = Num(t, 13, col);
        if (medium && fMed != null) l.style.unityFont = fMed;
        l.style.unityTextAlign = TextAnchor.MiddleRight;
        return l;
    }
    static VisualElement NumHead(string t)
    {
        var l = Cell(t, true); l.style.unityTextAlign = TextAnchor.MiddleRight;
        return NumCell(l);
    }
    // Judul kolom isian: di tengah, segaris dengan angka di kotaknya
    static VisualElement InHead(string t)
    {
        var l = Cell(t, true); l.style.unityTextAlign = TextAnchor.MiddleCenter;
        var c = NumCell(l); c.style.paddingRight = 0;
        return c;
    }
    static VisualElement NumCell(VisualElement content)
    {
        var c = new VisualElement(); Fill(c, 1); c.style.marginLeft = 6; c.style.justifyContent = Justify.Center;
        if (!(content is TextField)) c.style.paddingRight = NumPad;
        c.Add(content);
        return c;
    }
    static T Fix<T>(T e, float w) where T : VisualElement { e.style.width = w; e.style.flexShrink = 0; return e; }
    static void Fill(VisualElement e, float grow) { e.style.flexGrow = grow; e.style.flexShrink = 1; e.style.flexBasis = 0; e.style.minWidth = 0; }
    static void FillScroll(VisualElement e) { Fill(e, 1); e.style.minHeight = 0; }

    // ---------- dasar
    static VisualElement Row()
    {
        var r = new VisualElement();
        r.style.flexDirection = FlexDirection.Row;
        r.style.alignItems = Align.Center;
        return r;
    }

    static void Cover(VisualElement e)
    {
        e.style.position = Position.Absolute;
        e.style.left = 0; e.style.right = 0; e.style.top = 0; e.style.bottom = 0;
    }

    static void TopLine(VisualElement e) { e.style.borderTopWidth = 1; e.style.borderTopColor = cLine; }

    static ScrollView VScroll()
    {
        var sv = new ScrollView(ScrollViewMode.Vertical);
        sv.verticalScrollerVisibility = ScrollerVisibility.Auto;
        sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        var vs = sv.verticalScroller;
        // melayang di atas isi: lebar isi tidak berubah saat muncul, jadi kolom tetap segaris dengan header tabel
        vs.style.position = Position.Absolute; vs.style.right = 0; vs.style.top = 0; vs.style.bottom = 0;
        vs.style.width = 10;
        vs.lowButton.style.display = DisplayStyle.None; vs.highButton.style.display = DisplayStyle.None;
        var tk = vs.Q("unity-tracker"); if (tk != null) { tk.style.backgroundColor = Color.clear; NoBorder(tk); }
        var dg = vs.Q("unity-dragger"); if (dg != null) { dg.style.backgroundColor = cLineHi; dg.style.width = 4; dg.style.marginLeft = 5; Radius(dg, 2); NoBorder(dg); }
        return sv;
    }

    static VisualElement Panel(float pad = 1f)
    {
        var c = new VisualElement();
        c.style.backgroundColor = cPanel;
        Radius(c, 14); Border(c, 1, cLine);
        if (pad > 0f) Pad(c, 16, 14);
        return c;
    }

    // Panel di atas gambar kamera
    static VisualElement HudCard()
    {
        var c = new VisualElement();
        c.style.position = Position.Absolute;
        c.style.backgroundColor = cHud; Radius(c, 14); Border(c, 1, cLine);
        return c;
    }

    static VisualElement FieldBox(string label, VisualElement input)
    {
        var c = new VisualElement();
        var lbl = L(label, 12, false, cMuted); lbl.style.marginBottom = 3;
        c.Add(lbl); c.Add(input);
        return c;
    }

    static VisualElement Brand(Action onClick)
    {
        var p = Row();
        p.style.height = 44; p.style.flexShrink = 0;
        if (onClick != null) { p.RegisterCallback<ClickEvent>(_ => onClick()); Tap(p); }
        p.Add(new ArIcon(IconKind.Logo, 16, cText));
        var l = L("ARCons", 14, true, cText); l.style.marginLeft = 7; l.style.whiteSpace = WhiteSpace.NoWrap; l.pickingMode = PickingMode.Ignore;
        p.Add(l);
        return p;
    }

    static Button Btn(string text, Action onClick, BtnKind kind)
    {
        var b = new Button(onClick) { text = text };
        ZeroMargin(b); Pad(b, 16, 0); Radius(b, 8);
        b.style.height = 44;   // target sentuh
        b.style.flexShrink = 0;
        b.style.fontSize = 13; b.style.whiteSpace = WhiteSpace.NoWrap;
        b.style.unityTextAlign = TextAnchor.MiddleCenter;
        if (fMed != null) b.style.unityFont = fMed;
        b.style.unityFontStyleAndWeight = fMed == null ? FontStyle.Bold : FontStyle.Normal;
        b.style.color = kind == BtnKind.Primary ? cOnPrimary : kind == BtnKind.Danger ? cOnStatus : cText;
        if (kind == BtnKind.Secondary) Border(b, 1, cLine); else NoBorder(b);
        Color rest = kind == BtnKind.Primary ? cPrimary : kind == BtnKind.Danger ? cBad : kind == BtnKind.Secondary ? cRaised : Color.clear;
        Color hot = kind == BtnKind.Primary ? cPrimaryHover : kind == BtnKind.Danger ? cBad : kind == BtnKind.Secondary ? cHover : cRaised;
        Press(b, rest, hot, kind == BtnKind.Primary ? new Color(cOnPrimary.r, cOnPrimary.g, cOnPrimary.b, 0.16f) : (Color?)null);
        return b;
    }

    // Tombol ikon 44 x 44 tanpa latar
    static Button IconBtn(IconKind icon, Action onClick, string tip)
    {
        var b = Btn("", onClick, BtnKind.Ghost);
        b.tooltip = tip; b.style.width = 44; Pad(b, 0, 0);
        b.style.alignItems = Align.Center; b.style.justifyContent = Justify.Center;
        b.Add(new ArIcon(icon, 18, cMuted));
        return b;
    }

    // Umpan balik: hover = satu langkah warna, tekan = mengecil sedikit + riak dari titik sentuh
    static void Press(VisualElement e, Color rest, Color hot, Color? ink = null)
    {
        e.style.backgroundColor = rest;
        e.style.overflow = Overflow.Hidden;   // riak mengikuti sudut tombol
        Color wave = ink ?? new Color(cText.r, cText.g, cText.b, 0.18f);
        Tap(e, 0.97f);
        e.RegisterCallback<PointerDownEvent>(ev => Ripple(e, ev.localPosition, wave), TrickleDown.TrickleDown);
        e.RegisterCallback<PointerEnterEvent>(_ => e.style.backgroundColor = hot);
        e.RegisterCallback<PointerLeaveEvent>(_ => e.style.backgroundColor = rest);
    }

    // Mengecil selama ditekan. Dilepas, digeser keluar, atau diambil alih gulir = kembali ke ukuran semula.
    static void Tap(VisualElement e, float small = 0.95f)
    {
        AnimMs(e, 0.12f, "background-color", "scale");
        void To(float s) => e.style.scale = new Scale(new Vector3(s, s, 1f));
        e.RegisterCallback<PointerDownEvent>(_ => { if (motion) To(small); }, TrickleDown.TrickleDown);
        e.RegisterCallback<PointerUpEvent>(_ => To(1f), TrickleDown.TrickleDown);
        e.RegisterCallback<PointerLeaveEvent>(_ => To(1f));
        e.RegisterCallback<PointerCancelEvent>(_ => To(1f));
        e.RegisterCallback<PointerCaptureOutEvent>(_ => To(1f));
    }

    static void Ripple(VisualElement e, Vector2 at, Color ink)
    {
        float w = e.layout.width, h = e.layout.height;
        if (!motion || float.IsNaN(w) || w <= 0f || h <= 0f) return;
        float r = new Vector2(Mathf.Max(at.x, w - at.x), Mathf.Max(at.y, h - at.y)).magnitude;   // sampai sudut terjauh
        var c = new VisualElement { pickingMode = PickingMode.Ignore };
        c.style.position = Position.Absolute; c.style.width = 2f * r; c.style.height = 2f * r;
        c.style.left = at.x - r; c.style.top = at.y - r;
        Radius(c, r); c.style.backgroundColor = ink;
        c.style.scale = new Scale(new Vector3(0.1f, 0.1f, 1f));
        // Tombol berteks tidak boleh diberi anak: UI Toolkit berhenti mengukur teksnya dan tombol menciut.
        // Riaknya ditaruh di bingkai terpisah tepat di atas tombol.
        VisualElement host = c;
        if (e is TextElement te && !string.IsNullOrEmpty(te.text) && e.parent != null)
        {
            host = new VisualElement { pickingMode = PickingMode.Ignore };
            host.style.position = Position.Absolute; host.style.overflow = Overflow.Hidden;
            host.style.left = e.layout.x; host.style.top = e.layout.y; host.style.width = w; host.style.height = h;
            host.style.borderTopLeftRadius = e.style.borderTopLeftRadius; host.style.borderTopRightRadius = e.style.borderTopRightRadius;
            host.style.borderBottomLeftRadius = e.style.borderBottomLeftRadius; host.style.borderBottomRightRadius = e.style.borderBottomRightRadius;
            host.Add(c); e.parent.Add(host);
        }
        else e.Add(c);
        Tween(c, 0.42f, k =>
        {
            float s = 0.1f + 0.9f * k;
            c.style.scale = new Scale(new Vector3(s, s, 1f)); c.style.opacity = 1f - k * k;
            if (k >= 1f) host.RemoveFromHierarchy();
        });
    }

    // ---------- gerak
    static bool motion = true;   // diisi dari kolom "Animasi" di Inspector

    // Jalankan f(0..1) tiap frame selama sec detik, melambat di akhir, lalu berhenti sendiri. f(1) selalu dipanggil sekali.
    // Bila elemennya keluar dari layar (ganti halaman), geraknya ikut berhenti.
    public static IVisualElementScheduledItem Tween(VisualElement host, float sec, Action<float> f, long delayMs = 0, bool linear = false)
    {
        if (!motion || sec <= 0f) { f(1f); return null; }
        long t0 = -1; bool done = false;
        return host.schedule.Execute((TimerState t) =>
        {
            if (t0 < 0) t0 = t.now;
            float k = Mathf.Clamp01((t.now - t0) / (sec * 1000f));
            done = k >= 1f;
            f(done ? 1f : linear ? k : EaseOut(k));
        }).StartingIn(delayMs).Every(0).Until(() => done);
    }
    public static float EaseOut(float k) { k = 1f - Mathf.Clamp01(k); return 1f - k * k * k; }

    // Muncul sebentar lebih kecil lalu pas (lewat sedikit dari 100%): untuk status yang baru berubah
    static void Pop(VisualElement e, long delayMs, float from)
    {
        if (!motion) return;
        void To(float s) => e.style.scale = new Scale(new Vector3(s, s, 1f));
        To(from);
        Tween(e, 0.28f, k => { float b = k - 1f; To(k >= 1f ? 1f : Mathf.LerpUnclamped(from, 1f, 1f + 2.4f * b * b * b + 1.4f * b * b)); }, delayMs, true);
    }

    // Tombol membesar sedikit satu kali (dipakai saat tombol baru bisa ditekan)
    static void Nudge(VisualElement e)
    {
        if (!motion) return;
        e.style.scale = new Scale(new Vector3(1.04f, 1.04f, 1f));
        e.schedule.Execute(() => e.style.scale = new Scale(Vector3.one)).StartingIn(150);
    }

    // Sorotan latar yang memudar: baris yang baru ditambahkan
    static void Flash(VisualElement e)
    {
        if (!motion) return;
        Tween(e, 0.9f, k => e.style.backgroundColor = new Color(cFocus.r, cFocus.g, cFocus.b, 0.28f * (1f - k)), 0, true);
    }

    static void FlashBorder(VisualElement e, Color c)
    {
        if (motion && e != null) Tween(e, 0.9f, k => Border(e, 1, Color.Lerp(c, cLine, k)), 0, true);
    }

    // Memudar ke kiri, lalu jalankan then (mis. bangun ulang tabel). Data sudah dihapus lebih dulu, ini hanya tampilannya.
    static void Leave(VisualElement e, Action then)
    {
        e.SetEnabled(false);   // tombol di baris yang sudah dihapus tidak bisa ditekan lagi
        Tween(e, 0.16f, k => { e.style.opacity = 1f - k; e.style.translate = new Translate(-14f * k, 0); if (k >= 1f) then(); });
    }

    // Angka bergerak dari nilai yang sedang tampil ke nilai baru; selalu berakhir tepat di nilai aslinya
    class Counter { public float shown; public IVisualElementScheduledItem run; }
    static void CountTo(Label l, float to, int dec, float sec)
    {
        var c = l.userData as Counter ?? new Counter(); l.userData = c;
        c.run?.Pause(); c.run = null;
        bool none = float.IsNaN(to) || float.IsInfinity(to);
        l.style.color = none ? cDim : cText;
        float from = c.shown;
        if (none) { l.text = Fmt(to, dec); c.shown = 0f; return; }
        c.run = Tween(l, Fmt(from, dec) == Fmt(to, dec) ? 0f : sec, k => { c.shown = k >= 1f ? to : Mathf.Lerp(from, to, k); l.text = Fmt(c.shown, dec); });
    }

    // Bagian HUD Viewer yang keluar/masuk layar. Aman diketuk berulang: selalu lanjut dari posisi terakhir.
    class Drawer
    {
        readonly VisualElement e; readonly float dy;
        float at; IVisualElementScheduledItem run;
        public Drawer(VisualElement el, float hiddenY) { e = el; dy = hiddenY; Put(motion ? 0f : 1f); }
        void Put(float k) { at = k; e.style.opacity = k; e.style.translate = new Translate(0, (1f - k) * dy); }
        public void Set(bool show)
        {
            run?.Pause();
            if (show) e.style.display = DisplayStyle.Flex;
            float a = at, b = show ? 1f : 0f;
            run = Tween(e, show ? 0.26f : 0.16f, k =>
            {
                Put(Mathf.Lerp(a, b, k));
                if (k >= 1f && !show) e.style.display = DisplayStyle.None;
            });
        }
    }

    static void AnimMs(VisualElement e, float sec, params string[] props)
    {
        if (!motion) return;
        var l = new List<StylePropertyName>();
        foreach (var p in props) l.Add(new StylePropertyName(p));
        e.style.transitionProperty = l;
        e.style.transitionDuration = new List<TimeValue> { new TimeValue(sec, TimeUnit.Second) };
        e.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOutCubic) };
    }

    // Pop up konfirmasi
    void Popup(string title, string msg, string okText, Action onOk)
    {
        var scrim = new VisualElement();
        Cover(scrim);
        scrim.style.backgroundColor = cScrim;
        scrim.style.alignItems = Align.Center; scrim.style.justifyContent = Justify.Center;
        scrim.style.opacity = 0f;
        AnimMs(scrim, 0.18f, "opacity");

        var card = Panel(); card.style.backgroundColor = cPop; Pad(card, 20, 16); Border(card, 1, cLineHi);
        card.style.width = 320; card.style.maxWidth = Length.Percent(90);
        card.style.translate = new Translate(0, 10); card.style.scale = new Scale(new Vector3(0.96f, 0.96f, 1f));
        AnimMs(card, 0.2f, "translate", "scale");
        card.Add(L(title, 16, true, cText));
        var m = L(msg, 12, false, cMuted); m.style.marginTop = 4; m.style.marginBottom = 16;
        card.Add(m);

        Action close = () =>
        {
            scrim.style.opacity = 0f; card.style.scale = new Scale(new Vector3(0.98f, 0.98f, 1f));
            scrim.schedule.Execute(() => scrim.RemoveFromHierarchy()).StartingIn(200);
        };
        var row = Row(); row.style.justifyContent = Justify.FlexEnd;
        var no = Btn("Batal", close, BtnKind.Secondary);
        var ok = Btn(okText, () => { close(); onOk(); }, BtnKind.Danger);
        ok.style.marginLeft = 8;
        row.Add(no); row.Add(ok); card.Add(row);
        scrim.Add(card);
        scrim.RegisterCallback<ClickEvent>(e => { if (e.target == scrim) close(); });
        app.Add(scrim);
        scrim.schedule.Execute(() => { scrim.style.opacity = 1f; card.style.translate = new Translate(0, 0); card.style.scale = new Scale(Vector3.one); }).StartingIn(30);
    }

    // Muncul halus: memudar masuk sambil bergeser dari (dx, dy) ke tempatnya
    static void Enter(VisualElement e, long delayMs, float dx = 0f, float dy = 8f)
    {
        if (!motion) return;
        void Put(float k) { e.style.opacity = k; e.style.translate = new Translate((1f - k) * dx, (1f - k) * dy); }
        Put(0f);
        Tween(e, 0.28f, Put, delayMs);
    }

    static VisualElement StatusSquare(Color col, bool check, bool alert)
    {
        var d = new VisualElement();
        // lolos = centang tipis (tenang), melebihi = kotak berisi tanda seru (menonjol), kosong = bingkai
        d.style.width = 16; d.style.height = 16;
        Radius(d, 5);
        d.style.backgroundColor = alert ? col : Color.clear;
        if (!check && !alert) Border(d, 1.5f, col);
        d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center;
        if (check) d.Add(new ArIcon(IconKind.Check, 16, col));
        else if (alert) d.Add(new ArIcon(IconKind.Alert, 12, cOnStatus));
        return d;
    }

    static VisualElement WarnBox(string msg)
    {
        var r = Row(); r.style.alignItems = Align.FlexStart; r.style.marginTop = 8; r.style.flexShrink = 0;
        var ic = new ArIcon(IconKind.Alert, 14, cWarn); ic.style.marginTop = 1; ic.style.flexShrink = 0;
        var l = L(msg, 12, false, cWarn); l.style.marginLeft = 4; l.style.flexShrink = 1;
        r.Add(ic); r.Add(l);
        return r;
    }

    static void SetPrimaryEnabled(Button b, bool on)
    {
        // nonaktif = warna panel + teks redup (bukan transparan, supaya tetap terbaca di atas gradient)
        b.SetEnabled(on);
        b.style.opacity = 1f;
        b.style.backgroundColor = on ? cPrimary : cRaised;
        b.style.color = on ? cOnPrimary : cDim;
    }

    // ---------- kolom isian: satu gaya, tinggi 32
    static TextField Field(TextAnchor align, bool multi = false)
    {
        var tf = new TextField { multiline = multi };
        tf.style.height = 32; tf.style.fontSize = 13; tf.style.color = cText;
        ZeroMargin(tf); Pad(tf, 0, 0);
        tf.style.backgroundColor = cField; Radius(tf, 7); Border(tf, 1, cFieldLine);
        var lbl = tf.Q<Label>();
        if (lbl != null) lbl.style.display = DisplayStyle.None;
        var inp = tf.Q(TextField.textInputUssName);
        if (inp != null)
        {
            inp.style.backgroundColor = Color.clear;
            NoBorder(inp);
            inp.style.color = cText;
            Pad(inp, NumPad - 1f, 0);
            inp.style.unityTextAlign = align;
        }
        var te = tf.Q<TextElement>();
        if (te != null) { te.style.color = cText; te.style.flexGrow = 1; te.style.unityTextAlign = align; }
        // fokus terlihat: garis tepi terang
        AnimMs(tf, 0.14f, "border-top-color", "border-bottom-color", "border-left-color", "border-right-color");
        tf.RegisterCallback<FocusInEvent>(_ => Border(tf, 1, cFocus));
        tf.RegisterCallback<FocusOutEvent>(_ => Border(tf, 1, cFieldLine));
        return tf;
    }

    static TextField TextIn(string value, Action<string> set)
    {
        var tf = Field(TextAnchor.MiddleLeft); tf.value = value ?? "";
        tf.style.height = 36;
        tf.RegisterValueChangedCallback(e => set(e.newValue));
        return tf;
    }

    static TextField TextInMulti(string value, Action<string> set, float height)
    {
        var tf = Field(TextAnchor.UpperLeft, true); tf.value = value ?? "";
        tf.style.height = height;
        var inp = tf.Q(TextField.textInputUssName);
        if (inp != null) { inp.style.whiteSpace = WhiteSpace.Normal; inp.style.paddingTop = 6; }
        tf.RegisterValueChangedCallback(e => set(e.newValue));
        return tf;
    }

    static TextField MakeNumField()
    {
        var tf = Field(TextAnchor.MiddleCenter);
        tf.keyboardType = TouchScreenKeyboardType.NumbersAndPunctuation;
        return tf;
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
            line.style.height = 3; line.style.marginTop = 8.5f; line.style.backgroundColor = cLineHi;
            line.style.overflow = Overflow.Hidden; Radius(line, 1.5f);
            fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.style.height = 3;
            fill.style.width = Length.Percent(initialPct);
            fill.style.backgroundColor = cText;
            line.Add(fill); tr.Add(line);
            var dc = s.Q("unity-drag-container"); if (dc != null) dc.style.height = 20;
        }
        var dr = s.Q("unity-dragger");
        if (dr != null)
        {
            dr.style.width = 12; dr.style.height = 12; Radius(dr, 6);
            dr.style.backgroundColor = cText;
            NoBorder(dr);
            dr.style.marginTop = 4;
        }
        return fill;
    }

    static TextField NumField(float v, Action<float> set, int dec = 3)
    {
        var tf = MakeNumField();
        tf.value = Fmt(v, dec);
        tf.RegisterValueChangedCallback(e => { if (TryNum(e.newValue, out float x)) set(x); });
        return tf;
    }

    static TextField OptNumField(bool has, float v, Action<bool, float> set, int dec = 3)
    {
        var tf = MakeNumField();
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

    static void ZeroMargin(VisualElement e)
    {
        e.style.marginLeft = 0; e.style.marginRight = 0; e.style.marginTop = 0; e.style.marginBottom = 0;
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

    // di atas panel kontrol Viewer (panelnya lebih tinggi di portrait, dan bila ada keterangan "Model 3D belum dipasang")
    float ViewerToastY => (isPortrait ? 188f : 80f) + (buildingModelPrefab == null ? 28f : 8f);

    void Toast(string msg)
    {
        var l = L(msg, 12, false, cText);
        l.pickingMode = PickingMode.Ignore;
        l.style.position = Position.Absolute;
        // tepat di atas baris aksi. Landscape: di kolom kanan, supaya tidak menutupi denah di kolom kiri
        if (page == Page.Viewer || isPortrait) l.style.alignSelf = Align.Center; else l.style.right = Edge;
        l.style.bottom = page == Page.Viewer ? ViewerToastY : 72;
        l.style.backgroundColor = cPop; Border(l, 1, cLineHi);
        l.style.unityTextAlign = TextAnchor.MiddleCenter;
        Pad(l, 16, 8); Radius(l, 8);
        l.style.opacity = 0f; l.style.translate = new Translate(0, 8);
        AnimMs(l, 0.2f, "opacity", "translate");
        app.Add(l);
        l.schedule.Execute(() => { l.style.opacity = 1f; l.style.translate = new Translate(0, 0); }).StartingIn(30);
        l.schedule.Execute(() => l.style.opacity = 0f).StartingIn(2500);
        l.schedule.Execute(() => l.RemoveFromHierarchy()).StartingIn(2900);
    }

    static ArConsPlanView.Colors PlanColors() => new ArConsPlanView.Colors
    {
        paper = light ? Hex("#F7F8F9") : Hex("#060C1A", 0.40f),
        grid = light ? Hex("#14171A", 0.07f) : Hex("#A9C3FF", 0.07f),
        gridMajor = light ? Hex("#14171A", 0.15f) : Hex("#A9C3FF", 0.15f),
        ink = cText, muted = cDim, line = light ? cPrimary : Hex("#7FA6F5"),
    };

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
            pa.lineWidth = 1.5f;   // satu tebal garis untuk semua ikon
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
                case IconKind.Expand:   // 4 sudut = layar penuh
                    pa.BeginPath();
                    pa.MoveTo(P(0.14f, 0.38f)); pa.LineTo(P(0.14f, 0.14f)); pa.LineTo(P(0.38f, 0.14f));
                    pa.MoveTo(P(0.62f, 0.14f)); pa.LineTo(P(0.86f, 0.14f)); pa.LineTo(P(0.86f, 0.38f));
                    pa.MoveTo(P(0.86f, 0.62f)); pa.LineTo(P(0.86f, 0.86f)); pa.LineTo(P(0.62f, 0.86f));
                    pa.MoveTo(P(0.38f, 0.86f)); pa.LineTo(P(0.14f, 0.86f)); pa.LineTo(P(0.14f, 0.62f));
                    pa.Stroke();
                    break;
            }
        }
    }
}

// ============================================================================ penggaris Ta: posisi galat terhadap batas toleransi
// Zona hijau = 0..Ta, kuning = Ta..warn (bila ada), merah = selebihnya. Jarum = nilai sekarang. Dipakai di Viewer dan Verifikasi.
public class TaRuler : VisualElement
{
    readonly Color cGood, cWarn, cBad, cInk, cMuted;
    readonly Label lZero, lTa, lWarn;
    float val = float.NaN, ta = 10f, warn = float.NaN, max = 15f;
    float needle = float.NaN;              // posisi jarum yang sedang digambar, meluncur ke val
    IVisualElementScheduledItem glide;

    public TaRuler(Color good, Color warnC, Color bad, Color ink, Color muted)
    {
        cGood = good; cWarn = warnC; cBad = bad; cInk = ink; cMuted = muted;
        style.height = 34; style.flexShrink = 0;
        lZero = Mk("0"); lTa = Mk("Ta"); lWarn = Mk("");
        generateVisualContent += Draw;
        RegisterCallback<GeometryChangedEvent>(_ => Place());
    }

    Label Mk(string t)
    {
        var l = new Label(t) { pickingMode = PickingMode.Ignore };
        l.style.position = Position.Absolute; l.style.top = 18; l.style.width = 48; l.style.fontSize = 12; l.style.color = cMuted;
        l.style.unityTextAlign = TextAnchor.UpperCenter;
        l.style.marginLeft = 0; l.style.marginRight = 0; l.style.paddingLeft = 0; l.style.paddingRight = 0; l.style.paddingTop = 0;
        Add(l);
        return l;
    }

    public void Set(float value, float taMm, float warnMm, float maxMm, string warnText, float glideSec = 0f)
    {
        if (value.Equals(val) && taMm == ta && warnMm.Equals(warn) && maxMm == max) return;
        val = value; ta = taMm; warn = warnMm; max = Mathf.Max(maxMm, 0.001f);
        lWarn.text = warnText ?? "";
        Place();
        glide?.Pause(); glide = null;
        float from = float.IsNaN(needle) ? 0f : needle;
        if (float.IsNaN(val)) needle = val;
        else glide = AppUI.Tween(this, glideSec, k => { needle = k >= 1f ? val : Mathf.Lerp(from, val, k); MarkDirtyRepaint(); });
        MarkDirtyRepaint();
    }

    float X(float mm) => Mathf.Clamp01(mm / max) * contentRect.width;

    void Place()
    {
        if (float.IsNaN(contentRect.width) || contentRect.width < 10f) return;
        lZero.style.left = 0; lZero.style.unityTextAlign = TextAnchor.UpperLeft;
        lTa.style.left = X(ta) - 24f;
        lWarn.style.display = float.IsNaN(warn) ? DisplayStyle.None : DisplayStyle.Flex;
        if (!float.IsNaN(warn)) lWarn.style.left = X(warn) - 24f;
    }

    void Draw(MeshGenerationContext mgc)
    {
        float w = contentRect.width;
        if (float.IsNaN(w) || w < 10f) return;
        var pa = mgc.painter2D;
        bool known = !float.IsNaN(val), hasWarn = !float.IsNaN(warn);
        const float y = 8f, h = 4f;

        // zona: yang memuat nilai digambar penuh, lainnya redup
        void Zone(float a, float b, Color c, bool on)
        {
            float x0 = X(a) + (a > 0f ? 1f : 0f), x1 = X(b) - (b < max ? 1f : 0f);
            if (x1 <= x0) return;
            c.a *= on ? 1f : 0.32f;
            pa.fillColor = c;
            pa.BeginPath();
            pa.MoveTo(new Vector2(x0, y)); pa.LineTo(new Vector2(x1, y)); pa.LineTo(new Vector2(x1, y + h)); pa.LineTo(new Vector2(x0, y + h));
            pa.ClosePath(); pa.Fill();
        }
        Zone(0f, ta, cGood, known && val <= ta);
        if (hasWarn) { Zone(ta, warn, cWarn, known && val > ta && val <= warn); Zone(warn, max, cBad, known && val > warn); }
        else Zone(ta, max, cBad, known && val > ta);

        // garis skala: 10 bagian per Ta
        pa.strokeColor = new Color(cMuted.r, cMuted.g, cMuted.b, 0.55f); pa.lineWidth = 1f;
        float step = ta / 10f;
        if (step / max * w < 3f) step = ta / 5f;
        if (step / max * w < 3f) step = ta;
        pa.BeginPath();
        for (int i = 0; i * step <= max + 1e-4f && i < 200; i++)
        {
            float x = Mathf.Clamp(X(i * step), 0.5f, w - 0.5f);
            bool major = Mathf.Abs(i * step / ta - Mathf.Round(i * step / ta)) < 1e-3f;
            pa.MoveTo(new Vector2(x, y + h + 2f)); pa.LineTo(new Vector2(x, y + h + (major ? 7f : 4f)));
        }
        pa.Stroke();

        if (!known || float.IsNaN(needle)) return;
        // jarum nilai (zona warna di atas sudah memakai nilai akhir, jadi status tidak ikut tertunda)
        float nx = Mathf.Clamp(X(needle), 5f, w - 5f);
        pa.fillColor = cInk;
        pa.BeginPath();
        pa.MoveTo(new Vector2(nx - 5f, 0f)); pa.LineTo(new Vector2(nx + 5f, 0f)); pa.LineTo(new Vector2(nx, y));
        pa.ClosePath(); pa.Fill();
        pa.BeginPath();
        pa.MoveTo(new Vector2(nx - 1f, y - 1f)); pa.LineTo(new Vector2(nx + 1f, y - 1f)); pa.LineTo(new Vector2(nx + 1f, y + h)); pa.LineTo(new Vector2(nx - 1f, y + h));
        pa.ClosePath(); pa.Fill();
    }
}

// ============================================================================ denah 2D: grid meter, bangunan, ukuran sisi, marker offset
// Dipakai di layar Titik (penuh), Kalibrasi (dengan garis pasangan berwarna status), dan Beranda (thumb = mini tanpa label).
public class ArConsPlanView : VisualElement
{
    public struct Colors { public Color paper, grid, gridMajor, ink, muted, line; }

    readonly List<Vector2> poly = new List<Vector2>();
    readonly List<Vector2> marks = new List<Vector2>();
    readonly List<Label> labels = new List<Label>();   // urutan: titik, marker, ukuran sisi
    readonly List<(Vector2 a, Vector2 b, Color c)> links = new List<(Vector2 a, Vector2 b, Color c)>();
    readonly Colors k;
    readonly bool thumb;
    readonly Label gridNote;
    float grow = 1f;                      // 0..1: 0-0,5 garis bangunan digambar, 0,45-1 marker keluar dari sudut ke titik offset
    float[] linkGrow = new float[0];      // 0..1 per garis pasangan: memanjang ulang saat statusnya berganti

    public ArConsPlanView(Colors colors, bool asThumb = false)
    {
        k = colors; thumb = asThumb;
        style.backgroundColor = k.paper;
        style.overflow = Overflow.Hidden;
        if (thumb)
        {
            style.borderTopLeftRadius = 5; style.borderTopRightRadius = 5; style.borderBottomLeftRadius = 5; style.borderBottomRightRadius = 5;
        }
        else
        {
            gridNote = MakeLabel("", k.muted, 12);
            gridNote.style.width = StyleKeyword.Auto; gridNote.style.left = 0; gridNote.style.right = 0; gridNote.style.bottom = 5;
        }
        generateVisualContent += Draw;
        RegisterCallback<GeometryChangedEvent>(_ => PlaceLabels());
    }

    // Putar gerak denah dari tahap `from` sampai selesai
    public void Reveal(float from, float sec, long delayMs = 0)
    {
        void Put(float k) { grow = Mathf.Lerp(from, 1f, k); FadeLabels(); MarkDirtyRepaint(); }
        Put(0f);
        AppUI.Tween(this, sec, Put, delayMs, true);
    }

    static float Phase(float t, float a, float b) => AppUI.EaseOut((t - a) / (b - a));
    void FadeLabels() { float a = Phase(grow, 0.55f, 1f); foreach (var l in labels) l.style.opacity = a; }

    Vector2 MarkAt(int i) => marks.Count == poly.Count ? Vector2.Lerp(poly[i], marks[i], Phase(grow, 0.45f, 1f)) : marks[i];

    public void SetData(ArConsProject p, List<(string a, string b, Color c)> pairLines = null)
    {
        var oldLinks = links.ToList();
        poly.Clear(); marks.Clear(); links.Clear();
        foreach (var l in labels) l.RemoveFromHierarchy();
        labels.Clear();
        foreach (var q in p.points) poly.Add(new Vector2(q.x, q.y));
        foreach (var m in p.markers) marks.Add(new Vector2(m.x, m.y));
        if (pairLines != null)
            foreach (var pl in pairLines)
            {
                var a = p.markers.FirstOrDefault(m => m.id == pl.a); var b = p.markers.FirstOrDefault(m => m.id == pl.b);
                if (a != null && b != null) links.Add((new Vector2(a.x, a.y), new Vector2(b.x, b.y), pl.c));
            }
        if (!thumb)
        {
            foreach (var q in p.points) labels.Add(MakeLabel(q.id, k.ink, 12));
            foreach (var m in p.markers) labels.Add(MakeLabel(m.id, k.ink, 12));
            if (links.Count == 0 && poly.Count >= 3)
                for (int i = 0; i < poly.Count; i++)
                    labels.Add(MakeLabel(Vector2.Distance(poly[i], poly[(i + 1) % poly.Count]).ToString("F2", CultureInfo.InvariantCulture).Replace('.', ',') + " m", k.muted, 12));
        }
        if (linkGrow.Length != links.Count) linkGrow = Enumerable.Repeat(1f, links.Count).ToArray();
        for (int i = 0; i < links.Count && oldLinks.Count == links.Count; i++)
            if (oldLinks[i].c != links[i].c) GrowLink(i);
        PlaceLabels(); FadeLabels();
        MarkDirtyRepaint();
    }

    void GrowLink(int i)
    {
        var arr = linkGrow;
        arr[i] = 0f;
        AppUI.Tween(this, 0.35f, k => { arr[i] = k; MarkDirtyRepaint(); });
    }

    Label MakeLabel(string t, Color c, float size)
    {
        var l = new Label(t) { pickingMode = PickingMode.Ignore };
        l.style.position = Position.Absolute;
        l.style.width = 64; l.style.fontSize = size; l.style.color = c;
        l.style.unityTextAlign = TextAnchor.MiddleCenter; l.style.whiteSpace = WhiteSpace.NoWrap;
        l.style.marginLeft = 0; l.style.marginRight = 0; l.style.marginTop = 0; l.style.marginBottom = 0;
        l.style.paddingLeft = 0; l.style.paddingRight = 0; l.style.paddingTop = 0; l.style.paddingBottom = 0;
        Add(l);
        return l;
    }

    bool Mapper(out Vector2 c0, out float s, out Vector2 bc)
    {
        c0 = Vector2.zero; s = 1f; bc = Vector2.zero;
        Rect r = contentRect;
        if (float.IsNaN(r.width) || r.width < 20f || r.height < 20f || poly.Count + marks.Count == 0) return false;
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        foreach (var p in poly.Concat(marks)) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
        Vector2 size = max - min;
        size.x = Mathf.Max(size.x, 0.05f); size.y = Mathf.Max(size.y, 0.05f);
        float mx = thumb ? 7f : 34f, my = thumb ? 7f : 30f;   // ruang label marker di luar gambar
        s = Mathf.Min((r.width - 2f * mx) / size.x, (r.height - 2f * my) / size.y);
        bc = (min + max) * 0.5f;
        c0 = r.center;
        return s > 0f;
    }

    static Vector2 Map(Vector2 p, Vector2 c0, float s, Vector2 bc)
        => new Vector2(c0.x + (p.x - bc.x) * s, c0.y - (p.y - bc.y) * s);

    // Jarak grid "enak" (1-2-5) dalam meter, minimal 14 px di layar
    static float GridStep(float s)
    {
        float dec = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(14f / s)));
        foreach (float m in new[] { 1f, 2f, 5f, 10f }) if (dec * m * s >= 14f) return dec * m;
        return dec * 10f;
    }

    void Draw(MeshGenerationContext mgc)
    {
        Rect r = contentRect;
        var pa = mgc.painter2D;
        if (!Mapper(out var c0, out var s, out var bc)) return;

        if (!thumb)
        {
            // grid meter, sejajar titik asal (0,0); garis ke-5 lebih tegas
            float g = GridStep(s);
            int x0 = Mathf.CeilToInt((bc.x - c0.x / s) / g), x1 = Mathf.FloorToInt((bc.x + (r.width - c0.x) / s) / g);
            int y0 = Mathf.CeilToInt((bc.y - (r.height - c0.y) / s) / g), y1 = Mathf.FloorToInt((bc.y + c0.y / s) / g);
            for (int pass = 0; pass < 2; pass++)
            {
                pa.strokeColor = pass == 0 ? k.grid : k.gridMajor; pa.lineWidth = 1f;
                pa.BeginPath();
                for (int i = x0; i <= x1; i++) if ((i % 5 == 0) == (pass == 1)) { float x = Map(new Vector2(i * g, 0f), c0, s, bc).x; pa.MoveTo(new Vector2(x, 0f)); pa.LineTo(new Vector2(x, r.height)); }
                for (int i = y0; i <= y1; i++) if ((i % 5 == 0) == (pass == 1)) { float y = Map(new Vector2(0f, i * g), c0, s, bc).y; pa.MoveTo(new Vector2(0f, y)); pa.LineTo(new Vector2(r.width, y)); }
                pa.Stroke();
            }
        }

        if (poly.Count >= 2)
        {
            pa.fillColor = new Color(k.line.r, k.line.g, k.line.b, (links.Count > 0 ? 0.07f : 0.13f) * Phase(grow, 0.15f, 0.6f));
            pa.BeginPath(); Outline(pa, c0, s, bc); pa.Fill();
        }

        // garis pasangan marker (Kalibrasi): warna = status pengukuran
        for (int i = 0; i < links.Count; i++)
        {
            var l = links[i];
            Vector2 a = Map(l.a, c0, s, bc), b = Map(l.b, c0, s, bc);
            Vector2 p0 = Toward(a, b, 9f), p1 = Toward(b, a, 9f);
            float t = Phase(grow, 0.55f + 0.03f * i, 1f) * linkGrow[i];
            if (linkGrow[i] < 1f)
            {
                // selama garis berwarna memanjang, jalurnya tetap terlihat samar
                pa.strokeColor = k.gridMajor; pa.lineWidth = 1.5f;
                pa.BeginPath(); pa.MoveTo(p0); pa.LineTo(p1); pa.Stroke();
            }
            if (t <= 0f) continue;
            pa.strokeColor = l.c; pa.lineWidth = 1.5f;
            pa.BeginPath(); pa.MoveTo(p0); pa.LineTo(Vector2.Lerp(p0, p1, t)); pa.Stroke();
        }

        if (!thumb && links.Count == 0)
        {
            pa.strokeColor = new Color(k.ink.r, k.ink.g, k.ink.b, 0.45f); pa.lineWidth = 1f;
            for (int i = 0; i < Mathf.Min(poly.Count, marks.Count); i++)
                DrawDashed(pa, Map(poly[i], c0, s, bc), Toward(Map(MarkAt(i), c0, s, bc), Map(poly[i], c0, s, bc), 10f), 4f, 4f);
        }

        if (poly.Count >= 2)
        {
            pa.strokeColor = links.Count > 0 ? new Color(k.line.r, k.line.g, k.line.b, 0.45f) : k.line; pa.lineWidth = thumb ? 1.2f : links.Count > 0 ? 1f : 1.8f;
            float drawn = Phase(grow, 0f, 0.5f);
            pa.BeginPath();
            if (drawn >= 1f) Outline(pa, c0, s, bc); else PartOutline(pa, c0, s, bc, drawn);
            pa.Stroke();
            if (!thumb && links.Count == 0) foreach (var p in poly) Square(pa, Map(p, c0, s, bc), 3f * drawn, k.line);
        }

        // marker digambar seperti marker cetak: kotak, bingkai dalam, inti
        if (grow <= 0.45f) return;
        for (int i = 0; i < marks.Count; i++)
        {
            var q = Map(MarkAt(i), c0, s, bc);
            if (thumb) { Square(pa, q, 1.8f, k.ink); continue; }
            Ring(pa, q, 5.5f, 2f, k.ink); Square(pa, q, 2.5f, k.ink);
        }
    }

    void Outline(Painter2D pa, Vector2 c0, float s, Vector2 bc)
    {
        pa.MoveTo(Map(poly[0], c0, s, bc));
        for (int i = 1; i < poly.Count; i++) pa.LineTo(Map(poly[i], c0, s, bc));
        pa.ClosePath();
    }

    // sebagian keliling bangunan, mulai dari titik pertama (untuk gerak "digambar")
    void PartOutline(Painter2D pa, Vector2 c0, float s, Vector2 bc, float t)
    {
        float left = 0f;
        for (int i = 0; i < poly.Count; i++) left += Vector2.Distance(poly[i], poly[(i + 1) % poly.Count]);
        left *= t * s;
        pa.MoveTo(Map(poly[0], c0, s, bc));
        for (int i = 0; i < poly.Count && left > 0f; i++)
        {
            Vector2 a = Map(poly[i], c0, s, bc), b = Map(poly[(i + 1) % poly.Count], c0, s, bc);
            float len = Vector2.Distance(a, b);
            pa.LineTo(len <= left || len < 0.01f ? b : Vector2.Lerp(a, b, left / len));
            left -= len;
        }
    }

    static void Ring(Painter2D pa, Vector2 q, float h, float w, Color c)
    {
        pa.strokeColor = c; pa.lineWidth = w;
        pa.BeginPath();
        pa.MoveTo(q + new Vector2(-h, -h)); pa.LineTo(q + new Vector2(h, -h)); pa.LineTo(q + new Vector2(h, h)); pa.LineTo(q + new Vector2(-h, h));
        pa.ClosePath(); pa.Stroke();
    }

    // geser titik a ke arah b sejauh px (garis berhenti sebelum masuk ke gambar marker)
    static Vector2 Toward(Vector2 a, Vector2 b, float px)
    {
        Vector2 d = b - a; float len = d.magnitude;
        return len <= px ? a : a + d * (px / len);
    }

    static void Square(Painter2D pa, Vector2 q, float h, Color c)
    {
        pa.fillColor = c;
        pa.BeginPath();
        pa.MoveTo(q + new Vector2(-h, -h)); pa.LineTo(q + new Vector2(h, -h)); pa.LineTo(q + new Vector2(h, h)); pa.LineTo(q + new Vector2(-h, h));
        pa.ClosePath(); pa.Fill();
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
        if (thumb || !Mapper(out var c0, out var s, out var bc)) return;
        float g = GridStep(s);
        gridNote.text = "Grid " + g.ToString("0.###", CultureInfo.InvariantCulture).Replace('.', ',') + " m";
        Vector2 mid = Vector2.zero;
        foreach (var p in poly) mid += p;
        if (poly.Count > 0) mid = mid / poly.Count;
        Vector2 midPx = Map(mid, c0, s, bc);
        int np = poly.Count, nm = marks.Count;
        for (int i = 0; i < labels.Count; i++)
        {
            Vector2 at; bool show = true;
            if (i < np)
            {
                // huruf titik: di dalam bangunan, menjauh dari garis offset
                var q = Map(poly[i], c0, s, bc); var d = midPx - q;
                at = q + new Vector2(d.x >= 0f ? 11f : -11f, d.y >= 0f ? 10f : -10f);
                show = links.Count == 0;
            }
            else if (i < np + nm)
            {
                // nama marker: di sisi luar gambar (atas atau bawah)
                var q = Map(marks[i - np], c0, s, bc);
                at = q + new Vector2(0f, q.y <= c0.y ? -16f : 16f);
            }
            else
            {
                // ukuran sisi: di tengah sisi, sedikit ke dalam; disembunyikan bila sisinya terlalu pendek di layar
                int e = i - np - nm;
                Vector2 a = Map(poly[e], c0, s, bc), b = Map(poly[(e + 1) % np], c0, s, bc), m = (a + b) * 0.5f, d = midPx - m;
                float len = Vector2.Distance(a, b);
                bool flat = Mathf.Abs(b.x - a.x) >= Mathf.Abs(b.y - a.y);
                show = len >= (flat ? 76f : 48f);
                at = m + (flat ? new Vector2(0f, d.y >= 0f ? 11f : -11f) : new Vector2(d.x >= 0f ? 26f : -26f, 0f));
            }
            labels[i].style.left = at.x - 32f;
            labels[i].style.top = at.y - 8f;
            labels[i].style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
