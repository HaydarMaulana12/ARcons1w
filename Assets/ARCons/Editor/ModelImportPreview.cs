// ModelImportPreview.cs: menu ARCons > Pasang & Preview Model 3D
// Alur: seret .fbx/.glb/.prefab ke Assets, pilih di jendela ini, cek hierarki, putar/zoom, nyalakan lapisan, lalu Pasang ke AppUI.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class ModelImportPreview : EditorWindow
{
    static readonly string[] Layers = { "Struktur", "Kelistrikan", "BangunanJadi" };
    GameObject src, inst, last;
    PreviewRenderUtility pru;
    Vector2 rot = new Vector2(-25, 35);
    float dist = 1f;
    readonly bool[] on = { true, true, true };

    [MenuItem("ARCons/Pasang & Preview Model 3D")]
    static void Open() => GetWindow<ModelImportPreview>("Model 3D ARCons").minSize = new Vector2(420, 460);

    void OnEnable() { pru = new PreviewRenderUtility(); pru.camera.fieldOfView = 30; pru.camera.nearClipPlane = 0.1f; pru.camera.farClipPlane = 200; }
    void OnDisable() { Clear(); pru.Cleanup(); }
    void Clear() { if (inst) DestroyImmediate(inst); inst = null; }

    void Rebuild()
    {
        Clear(); last = src;
        if (!src) return;
        inst = Instantiate(src);
        inst.hideFlags = HideFlags.HideAndDontSave;
        pru.AddSingleGO(inst);
        var b = Bounds();
        dist = b.extents.magnitude * 3.2f;
    }

    Bounds Bounds()
    {
        var rs = inst.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    void OnGUI()
    {
        src = (GameObject)EditorGUILayout.ObjectField("Model (FBX/GLB/Prefab)", src, typeof(GameObject), false);
        if (src != last) Rebuild();
        if (!inst) { EditorGUILayout.HelpBox("Seret file model ke Assets, lalu pilih di atas.", MessageType.Info); return; }

        // cek kontrak hierarki dengan AppUI
        string miss = "";
        foreach (var n in Layers) if (!inst.transform.Find(n)) miss += n + " ";
        var b = Bounds();
        EditorGUILayout.LabelField($"Ukuran: {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00} m  (X x Y x Z)");
        if (miss != "") EditorGUILayout.HelpBox("Child wajib belum ada: " + miss + "\nMode & slider Progres tidak akan bekerja penuh.", MessageType.Warning);
        else EditorGUILayout.HelpBox("Hierarki OK: Struktur / Kelistrikan / BangunanJadi.", MessageType.None);

        using (new EditorGUILayout.HorizontalScope())
            for (int i = 0; i < 3; i++)
            {
                bool v = GUILayout.Toggle(on[i], Layers[i], "Button");
                if (v != on[i]) { on[i] = v; }
                var t = inst.transform.Find(Layers[i]); if (t) t.gameObject.SetActive(on[i]);
            }

        var rect = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true));
        var e = Event.current;
        if (rect.Contains(e.mousePosition))
        {
            if (e.type == EventType.MouseDrag) { rot += new Vector2(e.delta.y, e.delta.x) * 0.6f; rot.x = Mathf.Clamp(rot.x, -85, 85); Repaint(); }
            if (e.type == EventType.ScrollWheel) { dist = Mathf.Clamp(dist * (1 + e.delta.y * 0.05f), 0.5f, 150); Repaint(); }
        }
        if (e.type == EventType.Repaint)
        {
            pru.BeginPreview(rect, GUIStyle.none);
            var c = Bounds().center;
            pru.camera.transform.position = c + Quaternion.Euler(rot.x, rot.y, 0) * (Vector3.back * dist);
            pru.camera.transform.LookAt(c);
            pru.camera.backgroundColor = new Color(0.04f, 0.07f, 0.16f);
            pru.camera.clearFlags = CameraClearFlags.SolidColor;
            pru.lights[0].intensity = 1.2f; pru.lights[0].transform.rotation = Quaternion.Euler(45, 30, 0);
            pru.camera.Render();
            GUI.DrawTexture(rect, pru.EndPreview(), ScaleMode.StretchToFill, false);
        }
        EditorGUILayout.LabelField("Seret = putar, scroll = zoom", EditorStyles.miniLabel);

        using (new EditorGUI.DisabledScope(miss != "" || !AssetDatabase.Contains(src)))
            if (GUILayout.Button("Pasang ke AppUI.buildingModelPrefab", GUILayout.Height(30)))
            {
                var ui = FindFirstObjectByType<AppUI>(FindObjectsInactive.Include);
                if (!ui) { Debug.LogWarning("[ARCons] AppUI tidak ada di scene aktif."); return; }
                ui.buildingModelPrefab = src;
                EditorUtility.SetDirty(ui);
                EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
                EditorSceneManager.SaveOpenScenes();
                Debug.Log("[ARCons] Model terpasang: " + AssetDatabase.GetAssetPath(src));
            }
    }
}
