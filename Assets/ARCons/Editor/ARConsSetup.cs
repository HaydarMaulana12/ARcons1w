// ARConsSetup.cs  —  ARCons: setup scene otomatis lewat menu Unity
// Tujuan file : Assets/ARCons/Editor/ARConsSetup.cs   (WAJIB di dalam folder bernama "Editor")
// Unity 6 (6000.x) + AR Foundation 6.x
//
// Menu "ARCons > 1. Setup Scene" melakukan:
//   1. Mengatur import gambar marker di Assets/ARCons/Markers (M01.png, M02.png, ...).
//   2. Membuat/memperbarui Reference Image Library (Assets/ARCons/ARConsMarkers.asset), ukuran fisik 0,18 m.
//   3. Membuat tema UI Toolkit + Panel Settings (Assets/ARCons/UI/).
//   4. Di scene yang terbuka: memasang ARTrackedImageManager + ARAnchorManager di XR Origin,
//      membuat objek "ARCons Localizer" (SiteLocalizer) dan "ARCons App" (UIDocument + AppUI).
//   5. Mematikan objek "UI" bawaan template (tombol contoh template) agar tidak menutupi UI ARCons.
//   6. Mengisi teks izin kamera iOS (wajib untuk build iPhone).
// Aman dijalankan berulang: objek/aset yang sudah ada dipakai ulang, tidak digandakan.
// Menu "ARCons > 2. Buka folder data" membuka folder tempat JSON project dan CSV ekspor tersimpan.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public static class ARConsSetup
{
    // Ekspor otomatis: bila file UI_Export/.auto ada, begitu Play dimulai UI langsung diekspor sekali (file dihapus).
    [InitializeOnLoadMethod]
    static void HookAutoExport()
    {
        EditorApplication.playModeStateChanged += st =>
        {
            if (st != PlayModeStateChange.EnteredPlayMode) return;
            string flag = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "UI_Export", ".auto");
            if (!File.Exists(flag)) return;
            File.Delete(flag);
            double t0 = EditorApplication.timeSinceStartup;
            EditorApplication.CallbackFunction wait = null;
            wait = () =>
            {
                if (EditorApplication.timeSinceStartup - t0 < 2.0) return;   // beri AppUI waktu membangun UI
                EditorApplication.update -= wait;
                ExportUiPng();
            };
            EditorApplication.update += wait;
        };
    }

    const string Root = "Assets/ARCons";
    const string MarkerDir = Root + "/Markers";
    const string UiDir = Root + "/UI";
    const string LibPath = Root + "/ARConsMarkers.asset";
    const string ThemePath = UiDir + "/ARConsTheme.tss";
    const string PanelPath = UiDir + "/ARConsPanelSettings.asset";
    const string DesignMatPath = Root + "/ARConsDesignMat.mat";

    // Ukuran fisik marker tercetak (sisi kotak hitam luar), meter. Harus sama dengan hasil cetak!
    const float MarkerSizeM = 0.18f;

    [MenuItem("ARCons/1. Setup Scene", priority = 1)]
    public static void SetupScene()
    {
        var log = new StringBuilder();
        EnsureFolder(Root); EnsureFolder(MarkerDir); EnsureFolder(UiDir);

        // ------------------------------------------------ 1-2. marker + Reference Image Library
        var textures = PrepareMarkerTextures(log);
        if (textures.Count == 0)
        {
            EditorUtility.DisplayDialog("ARCons Setup",
                "Tidak ada gambar marker di " + MarkerDir + ".\nSalin M01.png ... M04.png ke folder itu, lalu jalankan menu ini lagi.", "OK");
            return;
        }
        var lib = BuildLibrary(textures, log);

        // ------------------------------------------------ 3. tema, Panel Settings & material desain
        var panel = BuildPanelSettings(log);
        var designMat = BuildDesignMaterial(log);

        // ------------------------------------------------ 4. scene
        var origin = Object.FindFirstObjectByType<XROrigin>(FindObjectsInactive.Include);
        if (origin == null)
        {
            EditorUtility.DisplayDialog("ARCons Setup",
                "XR Origin tidak ditemukan di scene yang terbuka.\nBuka Assets/Scenes/SampleScene (template AR Mobile), lalu jalankan menu ini lagi.", "OK");
            return;
        }

        var imageManager = GetOrAdd<ARTrackedImageManager>(origin.gameObject, log);
        var so = new SerializedObject(imageManager);
        var libProp = so.FindProperty("m_SerializedLibrary");
        if (libProp != null) { libProp.objectReferenceValue = lib; so.ApplyModifiedPropertiesWithoutUndo(); }
        else imageManager.referenceLibrary = lib;
        imageManager.requestedMaxNumberOfMovingImages = Mathf.Max(1, lib.count);
        imageManager.trackedImagePrefab = null;   // konten tidak ditempel ke marker (lihat SiteLocalizer)
        log.AppendLine($"ARTrackedImageManager di '{origin.name}' memakai {Path.GetFileName(LibPath)} ({lib.count} marker).");

        var anchorManager = GetOrAdd<ARAnchorManager>(origin.gameObject, log);
        var cameraManager = origin.Camera != null ? origin.Camera.GetComponent<ARCameraManager>() : null;
        if (cameraManager == null) log.AppendLine("PERINGATAN: ARCameraManager tidak ditemukan di kamera XR Origin.");

        var localizer = Object.FindFirstObjectByType<SiteLocalizer>(FindObjectsInactive.Include);
        if (localizer == null)
        {
            localizer = new GameObject("ARCons Localizer").AddComponent<SiteLocalizer>();
            log.AppendLine("Dibuat: objek 'ARCons Localizer' (SiteLocalizer).");
        }
        localizer.imageManager = imageManager;
        localizer.anchorManager = anchorManager;
        localizer.cameraManager = cameraManager;
        localizer.designMaterialTemplate = designMat;
        localizer.drawIMGUI = false;            // UI dipegang AppUI
        EditorUtility.SetDirty(localizer);

        var arSession = Object.FindFirstObjectByType<ARSession>(FindObjectsInactive.Include);

        var app = Object.FindFirstObjectByType<AppUI>(FindObjectsInactive.Include);
        if (app == null)
        {
            app = new GameObject("ARCons App").AddComponent<AppUI>();   // UIDocument ikut ditambahkan (RequireComponent)
            log.AppendLine("Dibuat: objek 'ARCons App' (UIDocument + AppUI).");
        }
        var doc = app.GetComponent<UIDocument>();
        doc.panelSettings = panel;
        app.localizer = localizer;
        app.arSession = arSession;
        EditorUtility.SetDirty(doc);
        EditorUtility.SetDirty(app);

        // ------------------------------------------------ 5. matikan sisa UI & demo bawaan template
        foreach (var go in origin.gameObject.scene.GetRootGameObjects())
        {
            if (go.name == "UI" && go.activeSelf && go.GetComponentInChildren<Canvas>(true) != null)
            {
                go.SetActive(false);
                log.AppendLine("Dimatikan: objek 'UI' bawaan template.");
            }
            if (go.activeSelf && (go.name == "EventSystem" || go.GetComponent("EventSystem") != null))
            {
                go.SetActive(false);
                log.AppendLine($"Dimatikan: '{go.name}' agar input UI Toolkit tidak bentrok dengan XRUIInputModule.");
            }
        }

        // Matikan ARPlaneManager & Object Spawner bawaan template supaya tidak menggambar plane/kubus contoh di HP
        var planeManager = origin.GetComponent<ARPlaneManager>();
        if (planeManager != null && planeManager.enabled)
        {
            planeManager.enabled = false;
            EditorUtility.SetDirty(planeManager);
            log.AppendLine("Dimatikan: ARPlaneManager bawaan template pada XR Origin.");
        }
        foreach (var tr in origin.GetComponentsInChildren<Transform>(true))
        {
            if (tr.name == "Object Spawner" && tr.gameObject.activeSelf)
            {
                tr.gameObject.SetActive(false);
                EditorUtility.SetDirty(tr.gameObject);
                log.AppendLine("Dimatikan: 'Object Spawner' bawaan template agar sentuhan layar tidak memunculkan objek contoh.");
            }
        }

        // ------------------------------------------------ 6. pengaturan platform (Portrait & Landscape, Android & iOS)
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        log.AppendLine("Diatur: orientasi layar mendukung Portrait dan Landscape (rotasi otomatis).");

        if ((int)PlayerSettings.Android.minSdkVersion > 24 || (int)PlayerSettings.Android.minSdkVersion == 0)
        {
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)24;
            log.AppendLine("Diatur: Android Minimum API Level = 24 (Android 7.0, syarat ARCore).");
        }
        if (PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android) == "com.unity.template.ar_mobile")
        {
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "id.ac.undip.arcons");
            log.AppendLine("Diatur: Android Package Name = id.ac.undip.arcons.");
        }
        if (string.IsNullOrEmpty(PlayerSettings.iOS.cameraUsageDescription))
        {
            PlayerSettings.iOS.cameraUsageDescription = "ARCons memakai kamera untuk menampilkan model bangunan di lokasi (AR).";
            log.AppendLine("Diisi: teks izin kamera iOS (Player Settings).");
        }

        EditorSceneManager.MarkSceneDirty(origin.gameObject.scene);
        EditorSceneManager.SaveScene(origin.gameObject.scene);
        AssetDatabase.SaveAssets();

        log.AppendLine();
        log.AppendLine("Selesai. Tekan Play untuk mencoba layar aplikasi di Editor (AR/kamera baru jalan di HP).");
        Debug.Log("[ARCons Setup]\n" + log);
        EditorUtility.DisplayDialog("ARCons Setup", log.ToString(), "OK");
    }

    [MenuItem("ARCons/2. Buka folder data (JSON & CSV)", priority = 2)]
    public static void OpenDataFolder()
    {
        // CSV hasil ekspor ada di <project>/04_Pengujian; JSON project di persistentDataPath.
        string dir = CsvExport.ExportDir;
        Directory.CreateDirectory(dir);
        EditorUtility.RevealInFinder(dir);
    }

    // Cek kesiapan build Android. Hanya membaca setelan, tidak mengubah apa pun.
    [MenuItem("ARCons/4. Cek kesiapan Android", priority = 4)]
    public static void CheckAndroid()
    {
        bool ok = true;
        var sb = new StringBuilder();
        void C(bool pass, string label, string fix)
        {
            if (!pass) ok = false;
            sb.AppendLine((pass ? "[OK]     " : "[GAGAL]  ") + label + (pass ? "" : "  ->  " + fix));
        }

        var nbt = UnityEditor.Build.NamedBuildTarget.Android;
        C(PlayerSettings.Android.minSdkVersion >= AndroidSdkVersions.AndroidApiLevel24, "Min API level >= 24 (ARCore)", "Player Settings > Android > Minimum API Level 24");
        C((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0, "Arsitektur ARM64", "Player Settings > Android > Target Architectures: ARM64");
        C(PlayerSettings.GetScriptingBackend(nbt) == ScriptingImplementation.IL2CPP, "Scripting backend IL2CPP", "Player Settings > Android > Scripting Backend: IL2CPP");
        C(!string.IsNullOrEmpty(PlayerSettings.GetApplicationIdentifier(nbt)), "Package name: " + PlayerSettings.GetApplicationIdentifier(nbt), "isi Package Name");

        string manifest = File.Exists("Packages/manifest.json") ? File.ReadAllText("Packages/manifest.json") : "";
        C(manifest.Contains("com.unity.xr.arcore"), "Paket ARCore XR Plugin", "Package Manager > ARCore XR Plugin");
        C(manifest.Contains("com.unity.xr.arfoundation"), "Paket AR Foundation", "Package Manager > AR Foundation");

        // ARCore Loader terdaftar di XR General Settings (cek guid di file asset)
        string loaderPath = "Assets/XR/Loaders/AR Core Loader.asset", gsPath = "Assets/XR/XRGeneralSettings.asset";
        bool loader = false;
        if (File.Exists(loaderPath) && File.Exists(gsPath))
        {
            string guid = AssetDatabase.AssetPathToGUID(loaderPath);
            loader = !string.IsNullOrEmpty(guid) && File.ReadAllText(gsPath).Contains(guid);
        }
        C(loader, "ARCore Loader aktif (XR Plug-in Management > Android)", "centang ARCore di tab Android");

        var lib = AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(LibPath);
        C(lib != null && lib.count >= 2, "Reference Image Library (min 2 marker)" + (lib != null ? ": " + lib.count : ""), "jalankan ARCons > 1. Setup Scene");

        var scenes = EditorBuildSettings.scenes.Where(x => x.enabled).ToArray();
        C(scenes.Length > 0, "Scene masuk Build Profiles", "File > Build Profiles > Add Open Scenes");
        C(Object.FindFirstObjectByType<AppUI>(FindObjectsInactive.Include) != null, "Scene terbuka punya ARCons App", "jalankan ARCons > 1. Setup Scene");
        C(Object.FindFirstObjectByType<SiteLocalizer>(FindObjectsInactive.Include) != null, "Scene terbuka punya ARCons Localizer", "jalankan ARCons > 1. Setup Scene");
        C(Object.FindFirstObjectByType<ARTrackedImageManager>(FindObjectsInactive.Include) != null, "Scene terbuka punya ARTrackedImageManager", "jalankan ARCons > 1. Setup Scene");
        C(EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android, "Platform aktif Android (sekarang: " + EditorUserBuildSettings.activeBuildTarget + ")", "File > Build Profiles > Android > Switch Platform");

        sb.AppendLine();
        sb.AppendLine("Catatan: HP harus terdaftar ARCore (developers.google.com/ar/devices). Tidak bisa dicek dari Editor.");
        Debug.Log("[ARCons] Cek kesiapan Android\n" + sb);
        EditorUtility.DisplayDialog(ok ? "Android siap" : "Android belum siap", sb.ToString(), "OK");
    }

    // Syarat: Play mode aktif. Hasil: <folder project>/UI_Export/*.png (ukuran = Game view).
    [MenuItem("ARCons/5. Ekspor semua UI ke PNG", priority = 5)]
    public static void ExportUiPng()
    {
        var app = Application.isPlaying ? Object.FindFirstObjectByType<AppUI>() : null;
        if (app == null) { EditorUtility.DisplayDialog("Ekspor UI", "Tekan Play dulu, atur ukuran Game view (portrait / landscape), lalu jalankan menu ini lagi.", "OK"); return; }
        app.ExportAllPng();
    }

    [MenuItem("ARCons/3. Buka folder JSON project (internal)", priority = 3)]
    public static void OpenJsonFolder()
    {
        Directory.CreateDirectory(Application.persistentDataPath);
        EditorUtility.RevealInFinder(Application.persistentDataPath);
    }

    // ==================================================================== helper
    static List<Texture2D> PrepareMarkerTextures(StringBuilder log)
    {
        var list = new List<Texture2D>();
        var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { MarkerDir })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetFileNameWithoutExtension(p).StartsWith("M"))
            .OrderBy(p => p);
        foreach (var path in paths)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                bool changed = ti.textureType != TextureImporterType.Default || ti.npotScale != TextureImporterNPOTScale.None
                               || ti.mipmapEnabled || !ti.isReadable || ti.textureCompression != TextureImporterCompression.Uncompressed;
                if (changed)
                {
                    ti.textureType = TextureImporterType.Default;
                    ti.npotScale = TextureImporterNPOTScale.None;   // ukuran asli, jangan diubah
                    ti.mipmapEnabled = false;
                    ti.isReadable = true;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.SaveAndReimport();
                }
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) list.Add(tex);
        }
        log.AppendLine($"Marker ditemukan: {string.Join(", ", list.Select(t => t.name))}");
        return list;
    }

    static XRReferenceImageLibrary BuildLibrary(List<Texture2D> textures, StringBuilder log)
    {
        var lib = AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(LibPath);
        if (lib == null)
        {
            lib = ScriptableObject.CreateInstance<XRReferenceImageLibrary>();
            AssetDatabase.CreateAsset(lib, LibPath);
        }
        while (lib.count > 0) lib.RemoveAt(0);   // isi ulang agar sinkron dengan folder Markers
        foreach (var tex in textures)
        {
            lib.Add();
            int i = lib.count - 1;
            lib.SetName(i, tex.name);              // nama = ID marker di aplikasi (M01, M02, ...)
            lib.SetTexture(i, tex, true);
            lib.SetSpecifySize(i, true);
            lib.SetSize(i, new Vector2(MarkerSizeM, MarkerSizeM));
        }
        EditorUtility.SetDirty(lib);
        log.AppendLine($"Reference Image Library: {lib.count} gambar, ukuran fisik {MarkerSizeM * 1000f:0} mm.");
        return lib;
    }

    static Material BuildDesignMaterial(StringBuilder log)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(DesignMatPath);
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (mat == null)
        {
            if (sh == null) { log.AppendLine("PERINGATAN: Shader Unlit tidak ditemukan."); return null; }
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, DesignMatPath);
            log.AppendLine("Dibuat: material desain AR (" + DesignMatPath + ") agar shader Unlit selalu ikut ke build HP.");
        }
        else if (sh != null && mat.shader != sh)
        {
            mat.shader = sh;
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    static PanelSettings BuildPanelSettings(StringBuilder log)
    {
        // pakai tema yang sudah ada di project bila ada; kalau tidak, buat tema default runtime
        ThemeStyleSheet theme = null;
        var themeGuid = AssetDatabase.FindAssets("t:ThemeStyleSheet").FirstOrDefault();
        if (themeGuid != null) theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(AssetDatabase.GUIDToAssetPath(themeGuid));
        if (theme == null)
        {
            File.WriteAllText(ThemePath, "@import url(\"unity-theme://default\");\n");
            AssetDatabase.ImportAsset(ThemePath);
            theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            log.AppendLine("Dibuat: tema UI default (" + ThemePath + ").");
        }

        var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
        if (panel == null)
        {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(panel, PanelPath);
            log.AppendLine("Dibuat: Panel Settings (" + PanelPath + ").");
        }
        panel.themeStyleSheet = theme;
        panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;   // rasio Landscape 852 x 393 (sama dengan AppUI)
        panel.referenceResolution = new Vector2Int(852, 393);
        panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        panel.match = 1f;
        EditorUtility.SetDirty(panel);
        if (theme == null) log.AppendLine("PERINGATAN: tema UI tidak terbaca; tombol & kolom isian mungkin tidak tampil normal.");
        return panel;
    }

    static T GetOrAdd<T>(GameObject go, StringBuilder log) where T : Component
    {
        var c = go.GetComponent<T>();
        if (c != null) return c;
        log.AppendLine($"Ditambahkan: {typeof(T).Name} pada '{go.name}'.");
        return go.AddComponent<T>();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
