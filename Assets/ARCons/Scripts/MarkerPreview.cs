using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Marker cetak langsung memunculkan model 3D miniatur di atasnya (pratinjau, tanpa menunggu kunci).
// Tidak menyentuh SiteLocalizer. Juga menyalakan depth AR (oklusi) bila HP mendukung.
public class MarkerPreview : MonoBehaviour
{
    const float FootprintM = 0.30f;   // sisi terpanjang miniatur (m)
    GameObject prefab;
    ARTrackedImageManager mgr;
    readonly Dictionary<ARTrackedImage, GameObject> live = new Dictionary<ARTrackedImage, GameObject>();

    public static void Ensure(GameObject modelPrefab)
    {
        var mp = FindFirstObjectByType<MarkerPreview>();
        if (mp == null) mp = new GameObject("MarkerPreview").AddComponent<MarkerPreview>();
        mp.prefab = modelPrefab;
        mp.EnableDepth();
    }

    void OnEnable()
    {
        mgr = FindFirstObjectByType<ARTrackedImageManager>();
        if (mgr != null) mgr.trackablesChanged.AddListener(OnChanged);
    }
    void OnDisable() { if (mgr != null) mgr.trackablesChanged.RemoveListener(OnChanged); }

    void OnChanged(ARTrackablesChangedEventArgs<ARTrackedImage> e)
    {
        foreach (var i in e.added) Show(i);
        foreach (var i in e.updated) Show(i);
        foreach (var kv in e.removed) if (live.TryGetValue(kv.Value, out var g)) { Destroy(g); live.Remove(kv.Value); }
    }

    void Show(ARTrackedImage img)
    {
        if (prefab == null || img == null) return;
        bool on = img.trackingState == TrackingState.Tracking;
        if (!live.TryGetValue(img, out var g) || g == null)
        {
            if (!on) return;
            g = Instantiate(prefab, img.transform, false);
            g.name = "Preview_" + img.referenceImage.name;
            Fit(g);
            live[img] = g;
        }
        g.SetActive(on);
    }

    // skala miniatur ke FootprintM, dasar rata di bidang marker
    static void Fit(GameObject g)
    {
        g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one;
        var rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        float big = Mathf.Max(b.size.x, b.size.z);
        if (big < 1e-4f) return;
        float k = FootprintM / big;
        g.transform.localScale = Vector3.one * k;
        g.transform.position += Vector3.up * 0f + (g.transform.parent.position - new Vector3(b.center.x, b.min.y, b.center.z) * 0f);
        // pusatkan di marker: geser selisih pusat bounds (xz) dan dasar (y)
        rs = g.GetComponentsInChildren<Renderer>();
        b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        Vector3 d = g.transform.parent.position - new Vector3(b.center.x, b.min.y, b.center.z);
        g.transform.position += d;
    }

    void EnableDepth()
    {
        var cam = Camera.main;
        if (cam == null || cam.GetComponent<ARCameraBackground>() == null) return;
        var occ = cam.GetComponent<AROcclusionManager>();
        if (occ == null) occ = cam.gameObject.AddComponent<AROcclusionManager>();
        occ.requestedEnvironmentDepthMode = EnvironmentDepthMode.Best;
        occ.requestedOcclusionPreferenceMode = OcclusionPreferenceMode.PreferEnvironmentOcclusion;
        occ.requestedHumanDepthMode = HumanSegmentationDepthMode.Disabled;
        occ.requestedHumanStencilMode = HumanSegmentationStencilMode.Disabled;
    }
}
