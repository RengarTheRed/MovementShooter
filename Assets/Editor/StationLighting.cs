using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Sets up and bakes the station's lighting: area lights behind every ceiling lamp, sunlight through the windows,
/// glow from emissive surfaces, one box-projected reflection probe per room and a light probe grid for moving things.
/// </summary>
public static class StationLighting
{
    /// <summary>Layers that move: they also get the realtime room lights for crisp highlights.</summary>
    private const int Dynamic = 1 << 2 | 1 << 9 | 1 << 10 | 1 << 11 | 1 << 13;

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        Setup();
        Bake();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    /// <summary>Quick low-resolution bake for checking changes.</summary>
    public static void Preview()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        Setup();
        Bake(true);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static void Setup()
    {
        var station = Object.FindAnyObjectByType<Station>().transform;
        var old = GameObject.Find("Lighting");
        if (old) Object.DestroyImmediate(old);
        var root = new GameObject("Lighting").transform;

        RenderSettings.skybox = ArtMaterials.Get("SpaceSky");
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0065f;
        RenderSettings.fogColor = new Color(0.02f, 0.035f, 0.05f);

        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) { cam.clearFlags = CameraClearFlags.Skybox; cam.farClipPlane = Mathf.Max(cam.farClipPlane, 200); }

        // Sun: matches the star painted into the skybox.
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.transform.SetParent(root); sun.type = LightType.Directional; sun.lightmapBakeType = LightmapBakeType.Baked;
        float az = 72 * Mathf.Deg2Rad, el = 28 * Mathf.Deg2Rad;
        sun.transform.rotation = Quaternion.LookRotation(-new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el)));
        sun.color = new Color(1f, .90f, .76f); sun.intensity = 7f; sun.shadows = LightShadows.Soft; sun.bounceIntensity = 1.3f;

        foreach (Transform room in station)
        {
            var wl = room.Find("WallL"); if (!wl) continue;
            var bl = wl.GetComponent<Collider>().bounds; var br = room.Find("WallR").GetComponent<Collider>().bounds;
            var min = new Vector3(bl.max.x, bl.min.y, bl.min.z); var max = new Vector3(br.min.x, bl.max.y, bl.max.z);
            if (room.name == "5_Reactor" || room.name == "3_FirstPuzzle") min.y += .5f;
            var lampColor = new Color(1, .96f, .9f); int lamps = 0;

            foreach (Transform t in room)
            {
                if (t.name == "LightPanel")
                {
                    // Lamp: a downward area light the size of its diffuser.
                    var c = t.position; bool big = t.localScale.x > 1.5f; float grow = room.name is "4_Hangar" or "6_Bridge" ? 1.3f : 1f;
                    var src = room.Cast<Transform>().Where(l => l.GetComponent<Light>() && l.GetComponent<Light>().type == LightType.Point && Vector2.Distance(new Vector2(l.position.x, l.position.z), new Vector2(c.x, c.z)) < .5f && Mathf.Abs(l.position.y - c.y) < 2).Select(l => l.GetComponent<Light>()).FirstOrDefault();
                    if (src) lampColor = src.color;
                    var a = new GameObject("Lamp_" + room.name).AddComponent<Light>();
                    a.transform.SetParent(root); a.transform.SetPositionAndRotation(c + Vector3.down * (big ? .48f : .2f), Quaternion.Euler(90, 0, 0));
                    a.type = LightType.Rectangle; a.areaSize = big ? new Vector2(1.7f, 2.8f) * grow : new Vector2(.9f, 1.6f);
                    a.color = Color.Lerp(lampColor, Color.white, room.name == "6_Bridge" ? .62f : .35f); a.lightmapBakeType = LightmapBakeType.Baked; a.shadows = LightShadows.Soft;
                    a.intensity = LampPower(room.name); a.range = 60; a.bounceIntensity = 1.15f; lamps++;
                }
            }
            foreach (var l in room.GetComponentsInChildren<Light>(true).Where(l => l.type == LightType.Point && !l.transform.IsChildOf(root)))
            {
                bool lamp = room.Cast<Transform>().Any(t => t.name == "LightPanel" && Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(l.transform.position.x, l.transform.position.z)) < .5f && t.position.y - l.transform.position.y is > 0 and < 2);
                if (lamp) { l.lightmapBakeType = LightmapBakeType.Realtime; l.cullingMask = Dynamic; l.enabled = true; }
                else { l.lightmapBakeType = LightmapBakeType.Baked; l.cullingMask = ~0; l.shadows = LightShadows.Soft; }
            }

            // Reflections.
            var rp = new GameObject("Reflection_" + room.name).AddComponent<ReflectionProbe>();
            rp.transform.SetParent(root);
            var centre = (min + max) / 2; float eye = room.name == "5_Reactor" ? 9 : Mathf.Lerp(Mathf.Max(0, min.y), max.y, .45f);
            var pos = new Vector3(centre.x + (room.name == "5_Reactor" ? 6 : 0), eye, centre.z);
            if (room.name == "ExhaustChute") pos = new Vector3(0, 11, 253);
            rp.transform.position = pos; rp.mode = ReflectionProbeMode.Baked; rp.resolution = 128; rp.hdr = true; rp.boxProjection = true; rp.importance = 1;
            rp.size = max - min + new Vector3(.6f, .6f, .6f); rp.center = centre - pos; rp.nearClipPlane = .1f; rp.farClipPlane = 80; rp.blendDistance = .5f;

            // Probe grid for enemies, doors, pickups and the first-person weapons.
            var pg = new GameObject("Probes_" + room.name).AddComponent<LightProbeGroup>();
            pg.transform.SetParent(root);
            var pts = new List<Vector3>(); float dx = Mathf.Min(4f, (max.x - min.x - 1f) / 2f), step = 3.6f;
            int nx = Mathf.Max(2, Mathf.RoundToInt((max.x - min.x - 1) / dx) + 1), nz = Mathf.Max(2, Mathf.RoundToInt((max.z - min.z - .6f) / step) + 1);
            float yLow = min.y < -1 ? min.y + 2f : .35f;
            var ys = new List<float>(); for (float y = yLow; y < max.y - .5f; y += y < 2 ? 1.6f : 2.6f) ys.Add(y);
            for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) foreach (float y in ys)
            {
                var p = new Vector3(Mathf.Lerp(min.x + .5f, max.x - .5f, i / (nx - 1f)), y, Mathf.Lerp(min.z + .3f, max.z - .3f, k / (nz - 1f)));
                if (!Physics.CheckSphere(p, .15f, ~0, QueryTriggerInteraction.Ignore)) pts.Add(p);
            }
            pg.probePositions = pts.ToArray();
        }
    }

    private static float LampPower(string room) => room switch
    {
        "1_CryoBay" => 90f, "2_FirstEncounter" => 110f, "3_FirstPuzzle" => 190f, "4_Hangar" => 85f, "5_Reactor" => 170f, "6_Bridge" => 190f, "7_Command" => 55f, _ => 50f,
    };

    public static void Bake(bool preview = false)
    {
        var s = AssetDatabase.LoadAssetAtPath<LightingSettings>("Assets/Settings/LightingSettings.lighting");
        s.bakedGI = true; s.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        s.lightmapResolution = 9; s.lightmapPadding = 2; s.lightmapMaxSize = 2048; s.lightmapCompression = LightmapCompression.NormalQuality;
        s.directionalityMode = LightmapsMode.NonDirectional; s.ao = false; s.mixedBakeMode = MixedLightingMode.IndirectOnly;
        s.directSampleCount = 32; s.indirectSampleCount = 256; s.environmentSampleCount = 128; s.maxBounces = 4; s.lightProbeSampleCountMultiplier = 4;
        s.filteringMode = LightingSettings.FilterMode.Auto; s.albedoBoost = 1.4f; s.indirectScale = 1.1f;
        if (preview) { s.lightmapResolution = 5; s.directSampleCount = 16; s.indirectSampleCount = 64; s.environmentSampleCount = 32; s.maxBounces = 3; s.lightProbeSampleCountMultiplier = 1; }
        EditorUtility.SetDirty(s);
        Lightmapping.lightingSettings = s;
        var t = System.Diagnostics.Stopwatch.StartNew();
        bool ok = Lightmapping.Bake();
        Debug.Log($"[ART] bake {(ok ? "done" : "FAILED")} in {t.Elapsed.TotalSeconds:0}s, {LightmapSettings.lightmaps.Length} lightmaps, {(LightmapSettings.lightProbes ? LightmapSettings.lightProbes.count : 0)} probes");
    }
}
