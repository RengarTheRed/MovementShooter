using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds the station's art on top of the greybox. Colliders, triggers, spawns and the NavMesh stay exactly as they
/// are: this only hides greybox renderers and rebuilds one "Art" child per room, so it is safe to run again.
/// </summary>
public static class StationDresser
{
    private const string Kit = "Assets/Art/Models/Kit/";
    private static readonly Dictionary<string, Mesh> Meshes = new();
    private static Transform _art;
    private static Material _mat;
    private static System.Random _rng;
    private static int _count;

    // Greybox detail replaced by the kit. Everything not listed keeps its own renderer.
    private static readonly HashSet<string> Hide = new()
    {
        "Floor", "FloorBlock", "TopFloor", "BottomFloor", "ChuteRamp", "Ceiling", "ChuteCeiling", "TopCeiling", "BottomCeiling",
        "WallL", "WallR", "EndWall", "EndWallL", "EndWallR", "Lintel", "Sill", "Threshold", "DoorPost", "DoorHeader", "DoorHeaderGlow",
        "TrimL", "TrimR", "GlowL", "GlowR", "Rib", "Rail", "RailGlow", "Seam", "PodWallL", "PodWallR", "PodRoof", "PodLight",
        "Barrier", "BarrierStripe", "Bulkhead", "BulkheadEdge", "Debris", "Crate", "CrateBand", "Pod", "PodGlass", "SignBacking", "LightPanel",
        "Edge", "PitFloor", "RunPanelL", "RunPanelR", "RunPanel", "RunPanelStripe", "RunPanelEdge", "RunGuide", "RunWall", "RunWallGlow",
        "ChevronL", "ChevronR", "Pillar", "PillarBase", "Bunk", "BunkPost", "FloorStripe", "Beam", "Catwalk", "CatwalkEdge", "Ramp",
        "HazardStripe", "Dropship", "DropshipCockpit", "BeaconBase", "ReactorCore", "CoreBand", "CoreSeam", "CoreGlow", "Segment",
        "ConsoleL", "ConsoleR", "ScreenL", "ScreenR", "Window", "Star", "Planet", "Dashboard", "DashScreen", "RelayMount",
    };
    // Chevrons under these parents are gameplay signposts and stay visible.
    private static readonly HashSet<string> KeepParents = new() { "Arrows", "FloorArrow" };

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        Dress();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static void Dress()
    {
        ArtMaterials.Create();
        Meshes.Clear(); _count = 0; _rng = new System.Random(7);
        var station = Object.FindAnyObjectByType<Station>().transform;
        foreach (Transform room in station)
        {
            if (room.name == "Decor") continue;
            var old = room.Find("Art");
            if (old) Object.DestroyImmediate(old.gameObject);
            _art = new GameObject("Art").transform;
            _art.SetParent(room, false);
            _mat = ArtMaterials.Get(room.name switch
            {
                "1_CryoBay" or "1b_WallRunCorridor" => "Cryo", "2_FirstEncounter" => "Crew", "3_FirstPuzzle" => "Maintenance", "4_Hangar" => "Hangar",
                "5_Reactor" => "Reactor", "ExhaustChute" => "Chute", "6_Bridge" => "Bridge", "7_Command" => "Command", _ => "Hall",
            });
            HideGreybox(room);
            Structure(room);
            Props(room);
            Decor(room);
        }
        Debug.Log($"[ART] placed {_count} pieces");
    }

    // ---- helpers -------------------------------------------------------------------------------------------------

    private static Mesh GetMesh(string name)
    {
        if (Meshes.TryGetValue(name, out var m)) return m;
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + name + ".fbx");
        m = go ? go.GetComponentInChildren<MeshFilter>().sharedMesh : null;
        if (m == null) Debug.LogError("[ART] missing model " + name);
        return Meshes[name] = m;
    }

    private static GameObject Put(string model, Vector3 pos, Quaternion rot, Vector3? scale = null, Material mat = null, bool isStatic = true, Transform parent = null)
        => PutMesh(model, GetMesh(model), pos, rot, scale ?? Vector3.one, mat ?? _mat, isStatic, parent);

    private static GameObject PutMesh(string name, Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, Material mat, bool isStatic = true, Transform parent = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent ? parent : _art, false);
        go.transform.SetPositionAndRotation(pos, rot);
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        // Not batching-static: combined meshes would multiply the build size, and the SRP batcher handles this well.
        if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
        _count++;
        return go;
    }

    private static Mesh Quad(int slot)
    {
        string path = $"Assets/Art/Models/Quad_{slot}.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m) return m;
        m = new Mesh
        {
            name = "Quad_" + slot,
            vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) },
            normals = Enumerable.Repeat(Vector3.forward, 4).ToArray(),
            uv = Enumerable.Repeat(new Vector2(slot, 0), 4).ToArray(),
            uv2 = new[] { new Vector2(.05f, .05f), new Vector2(.95f, .05f), new Vector2(.95f, .95f), new Vector2(.05f, .95f) },
            colors32 = Enumerable.Repeat(new Color32(255, 0, 128, 255), 4).ToArray(),
            triangles = new[] { 0, 1, 2, 0, 2, 3 },
        };
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static GameObject PutQuad(string name, Vector3 centre, Vector3 facing, float w, float h, Material mat, int slot = 1)
        => PutMesh(name, Quad(slot), centre, Quaternion.LookRotation(facing), new Vector3(w, h, 1), mat);

    private static GameObject NoShadow(GameObject go) { go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return go; }

    private static Bounds B(Transform t)
    {
        var s = t.lossyScale; var e = t.rotation * s;
        return new Bounds(t.position, new Vector3(Mathf.Abs(e.x), Mathf.Abs(e.y), Mathf.Abs(e.z)));
    }

    private static IEnumerable<Transform> All(Transform room, string name) => room.Cast<Transform>().Where(t => t.name == name);
    private static Quaternion Yaw(float y) => Quaternion.Euler(0, y, 0);
    private static readonly Quaternion Flip = Quaternion.Euler(0, 0, 180);

    private static void HideGreybox(Transform room)
    {
        foreach (var r in room.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.transform.IsChildOf(_art) || r.GetComponent<TMPro.TMP_Text>()) continue;
            string n = r.name;
            bool platformTrim = System.Text.RegularExpressions.Regex.IsMatch(n, "^(Platform|SwitchLedge|Ledge|Stone|TopGantry|CoreBridge|ExitPlatform).*(Edge[NSEW]|Underside)$");
            bool platform = GetPlatform(r.transform) != null;
            if (KeepParents.Contains(r.transform.parent.name)) continue;
            if (PrefabUtility.IsPartOfPrefabInstance(r)) continue;
            if (Hide.Contains(n) || platformTrim || platform) r.enabled = false;
        }
    }

    private static string GetPlatform(Transform t)
    {
        if (!t.GetComponent<BoxCollider>()) return null;
        var s = t.localScale;
        string name = string.Format(System.Globalization.CultureInfo.InvariantCulture, "Platform_{0:0.##}x{1:0.##}x{2:0.##}", s.x, s.y, s.z);
        return System.IO.File.Exists(Kit + name + ".fbx") ? name : null;
    }

    // ---- walls, floors, ceilings ---------------------------------------------------------------------------------

    private enum Row { Base, Three, Two, Plain, Top, Window, TwoD, TwoE, Fascia, Skip }

    private static float Height(Row r) => r switch { Row.Three or Row.Window or Row.Fascia => 3, Row.Two or Row.TwoD or Row.TwoE => 2, Row.Skip => 0, _ => 1 };

    /// <summary>Splits a wall height into kit rows.</summary>
    private static List<Row> Stack(float h, bool floor, bool top)
    {
        var rows = new List<Row>();
        float rest = h;
        if (floor && rest >= 1) { rows.Add(Row.Base); rest -= 1; }
        if (top && rest >= 1) rest -= 1; else top = false;
        while (rest >= 2.9f) { rows.Add(Row.Three); rest -= 3; }
        if (rest >= 1.9f) { rows.Add(Row.Two); rest -= 2; }
        if (rest >= 0.5f) { rows.Add(Row.Plain); rest -= 1; }
        if (top) rows.Add(Row.Top);
        return rows;
    }

    private static string Model(Row r, int bay, int row) => r switch
    {
        Row.Base => "Wall_Base_1", Row.Plain => "Wall_Plain_1", Row.Top => "Wall_Top_1", Row.Fascia => "Wall_Fascia_3", Row.Window => "Wall_Window_3",
        Row.TwoD => "Wall_PanelD_2", Row.TwoE => "Wall_PanelE_2",
        Row.Two => (bay + row) % 2 == 0 ? "Wall_PanelD_2" : "Wall_PanelE_2",
        _ => ((bay * 7 + row * 5) % 4) switch { 0 => "Wall_PanelA_3", 1 => "Wall_PanelB_3", 2 => "Wall_PanelA_3", _ => "Wall_PanelC_3" },
    };

    /// <summary>Tiles a flat wall. `origin` is the bottom centre of the wall face, `facing` points into the room.</summary>
    private static void Wall(Vector3 origin, Vector3 facing, float length, float height, List<Row> rows, System.Func<int, int, Row, Row> swap = null, bool hull = false, float hullDepth = 0.5f)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(length / 4f - 0.01f));
        var rot = Quaternion.LookRotation(facing); var right = rot * Vector3.right;
        float sx = length / (4f * n), sy = height / rows.Sum(Height), y = 0;
        for (int j = 0; j < rows.Count; j++)
        {
            for (int i = 0; i < n; i++)
            {
                var row = swap != null ? swap(i, j, rows[j]) : rows[j];
                var p = origin + right * ((i + 0.5f - n / 2f) * 4f * sx) + Vector3.up * y;
                float h = Height(rows[j]) * sy;
                if (row == Row.Skip) { PutQuad("Backing", p + Vector3.up * h / 2 + facing * 0.004f, facing, 4 * sx, h, _mat); if (hull) Hull(p + Vector3.up * h / 2, 4 * sx, h); continue; }
                Put(Model(row, i, j), p, rot, new Vector3(sx, sy, 1));
                if (row == Row.Window) NoShadow(Put("Glass_Window", p, rot, new Vector3(sx, sy, 1), ArtMaterials.Get("Glass")));
                else if (hull) Hull(p + Vector3.up * h / 2, 4 * sx, h);
            }
            y += Height(rows[j]) * sy;
        }
        void Hull(Vector3 c, float w, float h) => PutQuad("Hull", c - facing * hullDepth, -facing, w, h, ArtMaterials.Get("Hall"), 1);
    }

    private static void Floor(float x0, float x1, float z0, float z1, float y, System.Func<int, int, int, int, string> pick, string single = null)
    {
        int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 4f - 0.01f)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / 4f - 0.01f));
        float sx = (x1 - x0) / (4f * nx), sz = (z1 - z0) / (4f * nz);
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                string m = single ?? pick(i, j, nx, nz);
                Put(m, new Vector3(x0 + (i + .5f) * 4 * sx, y, z0 + (j + .5f) * 4 * sz), Yaw(m == "Floor_C_4" || (i + j) % 2 == 0 ? 0 : 180), new Vector3(sx, 1, sz));
            }
    }

    private static string FloorPattern(int i, int j, int nx, int nz)
    {
        if (nx >= 4 && (i == 1 || i == nx - 2)) return "Floor_C_4";
        return (i * 3 + j * 5) % 4 == 0 ? "Floor_B_4" : "Floor_A_4";
    }

    private static void Ceiling(float x0, float x1, float z0, float z1, float y)
    {
        int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 4f - 0.01f)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / 4f - 0.01f));
        float sx = (x1 - x0) / (4f * nx), sz = (z1 - z0) / (4f * nz);
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
                Put(nx > 1 && (i == 0 || i == nx - 1) ? "Ceiling_B_4" : "Ceiling_A_4", new Vector3(x0 + (i + .5f) * 4 * sx, y, z0 + (j + .5f) * 4 * sz),
                    i == 0 ? Flip : Quaternion.Euler(180, 0, 0), new Vector3(sx, 1, sz));
    }

    private static void Structure(Transform room)
    {
        string n = room.name;
        bool chute = n == "ExhaustChute", hall = n == "Hallway", corridor = n == "1b_WallRunCorridor";
        var wl = room.Find("WallL"); var wr = room.Find("WallR");
        var bl = B(wl); var br = B(wr);
        float x0 = bl.max.x, x1 = br.min.x, z0 = bl.min.z, z1 = bl.max.z, y0 = bl.min.y, y1 = bl.max.y;
        if (chute) { Chute(room); Lamps(room, true); return; }

        // Run panels on the walls: keep the wall flat behind them.
        var panels = room.Cast<Transform>().Where(t => t.name is "RunPanelL" or "RunPanelR" or "RunPanel" or "RunGuide").Select(B).ToList();
        bool Covered(bool left, float a, float b, float lo, float hi) => panels.Any(p => (p.center.x < 0) == left && a < p.max.z - .05f && b > p.min.z + .05f && lo < p.max.y - .15f && hi > p.min.y + .15f);

        // Side walls: everything above floor level, then cladding down into the pit.
        var rows = Stack(y1, true, true);
        if (n == "4_Hangar") rows = new List<Row> { Row.Base, Row.TwoD, Row.Three, Row.TwoE, Row.Top };
        foreach (bool left in new[] { true, false })
        {
            var f = left ? Vector3.right : Vector3.left; float x = left ? x0 : x1; float len = z1 - z0, zc = (z0 + z1) / 2;
            int bays = Mathf.Max(1, Mathf.RoundToInt(len / 4f - 0.01f)); float bay = len / bays;
            float Z0(int i) => left ? z1 - (i + 1) * bay : z0 + i * bay; // bay order follows the wall's own right axis
            Row Swap(int i, int j, Row r)
            {
                float a = Z0(i), lo = 0; for (int k = 0; k < j; k++) lo += Height(rows[k]);
                if (Covered(left, a, a + bay, lo, lo + Height(rows[j]))) return Row.Skip;
                int zi = Mathf.RoundToInt((a - z0) / bay);
                return IsWindow(n, left, zi, j) ? Row.Window : r;
            }
            Wall(new Vector3(x, 0, zc), f, len, y1, rows, Swap, hull: true);
            if (y0 < 0) Wall(new Vector3(x, y0, zc), f, len, -y0, PitRows(-y0), (i, j, r) => corridor && Covered(left, Z0(i), Z0(i) + bay, -1.5f, 0) ? r : r, hull: true);
            // Ribs between bays.
            float ribH = hall ? 5 : y1 - Mathf.Min(0, corridor ? 0 : y0);
            string rib = $"Rib_{Mathf.RoundToInt(ribH)}";
            for (int i = 1; i < bays; i++)
            {
                float z = z0 + i * bay;
                if (Covered(left, z - .3f, z + .3f, y0, y1) || (n == "3_FirstPuzzle" && false)) continue;
                if (!System.IO.File.Exists(Kit + rib + ".fbx")) { Debug.LogError("[ART] no rib " + rib); break; }
                Put(rib, new Vector3(x, corridor ? 0 : Mathf.Min(0, y0), z), Quaternion.LookRotation(f));
            }
        }

        // End walls, lintels and sills.
        foreach (var t in room.Cast<Transform>().Where(t => t.name is "EndWall" or "EndWallL" or "EndWallR" or "Lintel" or "Sill"))
        {
            var b = B(t); float a = Mathf.Max(b.min.x, x0), c = Mathf.Min(b.max.x, x1), len = c - a, xc = (a + c) / 2;
            bool front = b.center.z > (z0 + z1) / 2; var f = front ? Vector3.back : Vector3.forward; float z = front ? b.min.z : b.max.z;
            if (n == "6_Bridge" && front)
            {
                if (t.name == "Lintel") Wall(new Vector3(xc, 4, z), f, len, 1, new List<Row> { Row.Plain });
                else Wall(new Vector3(xc, 0, z), f, len, 5, new List<Row> { Row.Base, Row.Three, Row.Plain });
                continue;
            }
            if (n == "7_Command" && t.name == "EndWall") { Wall(new Vector3(xc, 0, z), f, len, 1, new List<Row> { Row.Base }); continue; }
            float lo = b.min.y, hi = b.max.y;
            if (lo < 0)
            {
                Wall(new Vector3(xc, lo, z), f, len, Mathf.Min(0, hi) - lo, PitRows(Mathf.Min(0, hi) - lo));
                lo = 0;
            }
            if (hi > 0.1f) Wall(new Vector3(xc, lo, z), f, len, hi - lo, Stack(hi - lo, lo < .1f, hi > y1 - .1f), hull: true);
        }
        if (n == "6_Bridge")
        {
            Put("Viewport_Bridge", new Vector3(0, 5, 324), Yaw(180)); Wall(new Vector3(0, 13, 324), Vector3.back, 40, 1, new List<Row> { Row.Top });
            NoShadow(PutQuad("Glass", new Vector3(0, 9, 324.25f), Vector3.back, 36, 7, ArtMaterials.Get("Glass")));
        }
        if (n == "7_Command")
        {
            Put("Viewport_Command", new Vector3(0, 1, 342), Yaw(180));
            NoShadow(PutQuad("Glass", new Vector3(0, 3, 342.25f), Vector3.back, 13, 3.4f, ArtMaterials.Get("Glass")));
        }

        // Floors.
        foreach (var t in All(room, "Floor")) { var b = B(t); Floor(b.min.x, b.max.x, b.min.z, b.max.z, b.max.y, FloorPattern, hall ? "Floor_C_4" : null); }
        var pit = room.Find("PitFloor");
        foreach (var t in All(room, "FloorBlock"))
        {
            var b = B(t); Floor(b.min.x, b.max.x, b.min.z, b.max.z, b.max.y, FloorPattern, corridor ? "Floor_B_4" : null);
            bool ahead = pit.position.z > b.center.z; var f = ahead ? Vector3.forward : Vector3.back; float z = ahead ? b.max.z : b.min.z;
            Wall(new Vector3(b.center.x, b.min.y, z), f, b.size.x, b.size.y, PitRows(b.size.y));
            Strip("Edge_4", new Vector3(b.center.x, b.max.y, z - f.z * .14f), f, b.size.x);
        }
        if (pit)
        {
            var b = B(pit);
            var q = NoShadow(PutMesh("Pool", Quad(1), new Vector3(b.center.x, b.max.y + .02f, b.center.z), Quaternion.Euler(-90, 0, 0), new Vector3(b.size.x, b.size.z, 1), ArtMaterials.Get(n == "5_Reactor" ? "PoolCoolant" : "PoolHot")));
        }
        foreach (var t in All(room, "Ceiling")) { var b = B(t); Ceiling(x0, x1, Mathf.Max(z0, b.min.z), Mathf.Min(z1, b.max.z), b.min.y); }
        foreach (var t in All(room, "Threshold")) Put("Sill_4", new Vector3(t.position.x, 0, t.position.z), Quaternion.identity);
        foreach (var t in All(room, "DoorHeader"))
        {
            Put("Door_Frame", new Vector3(t.position.x, t.position.y - 4.25f, t.position.z), Quaternion.identity);
            if (n == "3_FirstPuzzle" || n == "5_Reactor") Put("Sill_4", new Vector3(t.position.x, t.position.y - 4.25f, t.position.z), Quaternion.identity);
            // The corridor side of this doorway has no wall of its own: finish it above and beside the frame.
            bool front = t.position.z > (z0 + z1) / 2; float dz = front ? .25f : -.25f; var f = front ? Vector3.forward : Vector3.back;
            BackOfDoor(new Vector3(0, t.position.y - 4.25f, t.position.z + dz), f, n, front);
        }

        // Wall-run surfaces.
        foreach (var t in room.Cast<Transform>().Where(t => t.name is "RunPanelL" or "RunPanelR" or "RunPanel" or "RunGuide"))
        {
            var b = B(t); bool left = b.center.x < 0; var f = left ? Vector3.right : Vector3.left; float x = left ? x0 : x1;
            bool back = n == "5_Reactor" && !left;
            NoShadow(PutQuad("RunSurface", new Vector3(x + f.x * .07f, b.center.y, b.center.z), f, b.size.z, b.size.y, ArtMaterials.Get(back ? "RunBack" : "RunForward")));
            foreach (float y in new[] { b.min.y - .04f, b.max.y + .04f }) Strip("RunFrame_4", new Vector3(x + f.x * .02f, y, b.center.z), f, b.size.z);
            foreach (float z in new[] { b.min.z, b.max.z }) Put("RunFrame_4", new Vector3(x + f.x * .02f, b.center.y, z), Quaternion.LookRotation(f) * Quaternion.Euler(0, 0, 90), new Vector3((b.size.y + .2f) / 4, 1, 1));
        }
        Lamps(room, hall);
    }

    private static List<Row> PitRows(float h)
    {
        var rows = new List<Row>(); float rest = h;
        while (rest >= 2.9f) { rows.Add(Row.Fascia); rest -= 3; }
        while (rest >= .9f) { rows.Insert(0, Row.Plain); rest -= 1; }
        return rows.Count > 0 ? rows : new List<Row> { Row.Plain };
    }

    private static void Strip(string model, Vector3 centre, Vector3 facing, float length)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(length / 4f - .01f)); float s = length / (4f * n); var rot = Quaternion.LookRotation(facing);
        for (int i = 0; i < n; i++) Put(model, centre + rot * Vector3.right * ((i + .5f - n / 2f) * 4 * s), rot, new Vector3(s, 1, 1));
    }

    private static bool IsWindow(string room, bool left, int bay, int row) => room switch
    {
        "1_CryoBay" => row == 1 && (left ? bay is 5 or 6 : bay is 6 or 7),
        "2_FirstEncounter" => row == 1 && bay is 2 or 4 or 7 && row == 1,
        "4_Hangar" => row == 2 && bay % 2 == 1,
        "5_Reactor" => row == 6 && bay % 3 != 1,
        "6_Bridge" => row == 2 && bay % 4 is 1 or 2 && row == 2,
        "7_Command" => row == 1 && bay == 1,
        _ => false,
    };

    private static void BackOfDoor(Vector3 p, Vector3 f, string room, bool front)
    {
        float half = 2.5f, h = 5;
        if ((room == "1_CryoBay" && front) || (room == "2_FirstEncounter" && !front)) { half = 3; h = 7; }
        else if (room == "5_Reactor" && front || room == "6_Bridge" && !front) h = 5.5f;
        else if (room == "1_CryoBay") return;
        Wall(p + Vector3.up * 4, f, half * 2, h - 4, h > 6 ? new List<Row> { Row.Two, Row.Top } : new List<Row> { Row.Plain });
        foreach (int s in new[] { -1, 1 }) Wall(p + Vector3.right * s * (half + 2) / 2, f, half - 2, 4, new List<Row> { Row.Base, Row.Plain, Row.Plain, Row.Plain });
    }

    private static void Lamps(Transform room, bool hall)
    {
        foreach (var t in All(room, "LightPanel"))
        {
            var b = B(t); float y = b.max.y; bool big = b.size.x > 1.5f;
            NoShadow(Put(big ? "Lamp_Big" : "Lamp_Hall", new Vector3(b.center.x, y - (big ? .06f : .12f), b.center.z), Flip, big && room.name is "4_Hangar" or "6_Bridge" ? new Vector3(1.3f, 1, 1.3f) : Vector3.one));
        }
    }

    private static void Chute(Transform room)
    {
        // Straight landings at each end, plus a sloped tunnel aligned with the ramp.
        foreach (var name in new[] { "TopFloor", "BottomFloor" }) { var b = B(room.Find(name)); Floor(b.min.x, b.max.x, b.min.z, b.max.z, b.max.y, null, "Floor_B_4"); }
        foreach (var name in new[] { "TopCeiling", "BottomCeiling" }) { var b = B(room.Find(name)); Ceiling(-2.5f, 2.5f, b.min.z, b.max.z, b.min.y); }
        var ramp = room.Find("ChuteRamp"); var ceil = room.Find("ChuteCeiling"); float len = ramp.localScale.z; int n = 7; float s = len / (4 * n);
        Vector3 up = ramp.up, fwd = ramp.forward; float gap = Vector3.Dot(ceil.position - ramp.position, up) - .4f;
        for (int i = 0; i < n; i++)
        {
            var c = ramp.position + fwd * ((i + .5f - n / 2f) * 4 * s);
            Put(i % 2 == 0 ? "Floor_A_4" : "Floor_C_4", c + up * .2f, ramp.rotation, new Vector3(1.25f, 1, s));
            Put("Ceiling_A_4", c + up * (.2f + gap), ramp.rotation * Quaternion.Euler(180, 0, 0), new Vector3(1.25f, 1, s));
            foreach (int side in new[] { -1, 1 })
            {
                var rot = Quaternion.LookRotation(Vector3.right * -side, up); float y = .2f;
                foreach (var (m, h) in new[] { ("Wall_Base_1", 1f), (i % 2 == 0 ? "Wall_PanelA_3" : "Wall_PanelB_3", 3f) })
                {
                    Put(m, c + Vector3.right * side * 2.5f + up * y, rot, new Vector3(s, gap / 4, 1)); y += h * gap / 4;
                }
                if (i > 0) { var r = Put("Rib_5", c - fwd * 2 * s + Vector3.right * side * 2.5f + up * .2f, rot, new Vector3(1, gap / 5, .6f)); }
            }
        }
        foreach (int side in new[] { -1, 1 })
        {
            var f = Vector3.right * -side;
            PutQuad("Backing", new Vector3(side * 2.52f, 10.5f, 253.25f), f, 30.5f, 23, _mat); PutQuad("Hull", new Vector3(side * 3f, 10.5f, 253.25f), -f, 30.5f, 23, ArtMaterials.Get("Hall"));
            Wall(new Vector3(side * 2.5f, 16, 240f), f, 3.2f, 5.5f, new List<Row> { Row.Base, Row.Three, Row.Top });
            Wall(new Vector3(side * 2.5f, 0, 266.4f), f, 3.2f, 5.5f, new List<Row> { Row.Base, Row.Three, Row.Top });
        }
    }

    // ---- props ---------------------------------------------------------------------------------------------------

    private static void Props(Transform room)
    {
        string n = room.name;
        foreach (Transform t in room.Cast<Transform>().ToList())
        {
            if (t == _art) continue;
            var p = t.position; var s = t.localScale; string platform = GetPlatform(t);
            if (platform != null) { Put(platform, p, t.rotation); continue; }
            switch (t.name)
            {
                case "Pod": Put("Cryo_Pod", new Vector3(p.x, 0, p.z), Yaw(p.x < 0 ? 90 : -90)); NoShadow(Put("Glass_Pod", new Vector3(p.x, 0, p.z), Yaw(p.x < 0 ? 90 : -90), null, ArtMaterials.Get("GlassPod"))); break;
                case "PodRoof": Put("Player_Pod", Vector3.zero, Quaternion.identity); break;
                case "Barrier": Strip("Barrier_4", new Vector3(0, 0, p.z), Vector3.forward, s.x); break;
                case "Bulkhead": Strip("Bulkhead_4", new Vector3(0, p.y - s.y / 2, p.z), Vector3.forward, s.x); break;
                case "Debris": Put("Crate_M", new Vector3(p.x, p.y - s.y / 2, p.z), t.rotation, new Vector3(s.x / 2, s.y / 1.3f, s.z / 2)); break;
                case "Crate":
                    if (s.x < 1.9f) Put("Crate_S", new Vector3(p.x, p.y - s.y / 2, p.z), t.rotation, s / 1.2f);
                    else Put("Crate_M", new Vector3(p.x, p.y - s.y / 2, p.z), t.rotation * Yaw(_rng.Next(4) * 90), new Vector3(s.x / 2, s.y / 1.3f, s.z / 2));
                    break;
                case "Bunk": if (p.y < 1) Put("Bunk", new Vector3(p.x, 0, p.z), Yaw(p.x < 0 ? 0 : 180)); break;
                case "Pillar": Put($"Pillar_{Mathf.RoundToInt(s.y)}", new Vector3(p.x, p.y - s.y / 2, p.z), Quaternion.identity); break;
                case "Beam": Strip("Beam_4", p, Vector3.forward, s.x); break;
                case "RunWall":
                    Put($"RunWall_{Mathf.RoundToInt(s.z)}x{Mathf.RoundToInt(s.y)}", new Vector3(p.x, p.y - s.y / 2, p.z), t.rotation);
                    foreach (int side in new[] { -1, 1 })
                        NoShadow(PutQuad("RunSurface", new Vector3(p.x + side * .215f, (.42f + s.y - .34f) / 2, p.z), Vector3.right * side, s.z - .6f, s.y - .76f, ArtMaterials.Get("RunForward")));
                    break;
                case "Catwalk":
                {
                    var b = B(t); Floor(b.min.x, b.max.x, b.min.z, b.max.z, b.max.y, null, "Floor_B_4");
                    bool left = p.x < 0; var f = left ? Vector3.right : Vector3.left; float x = left ? b.max.x : b.min.x;
                    Wall(new Vector3(x, 0, p.z), f, s.z, s.y, new List<Row> { Row.Fascia }); Strip("Edge_4", new Vector3(x - f.x * .14f, b.max.y, p.z), f, s.z);
                    Wall(new Vector3(p.x, 0, b.max.z), Vector3.forward, s.x, s.y, new List<Row> { Row.Fascia }); Wall(new Vector3(p.x, 0, b.min.z), Vector3.back, s.x, s.y, new List<Row> { Row.Fascia });
                    break;
                }
                case "Ramp": Put("Ramp_4x8.54", p, t.rotation); Put("Ramp_Skirt", new Vector3(p.x, 0, 178), Quaternion.identity); break;
                case "Dropship": Put("Dropship", p, t.rotation); break;
                case "BeaconBase": Put("Beacon_Base", p, Quaternion.Euler(0, 0, p.x < 0 ? -90 : 90)); break;
                case "ConsoleL": case "ConsoleR": Put("Console_10", new Vector3(p.x, 0, p.z), Yaw(180)); break;
                case "Dashboard": Put("Dashboard", new Vector3(p.x, 0, p.z), Yaw(180)); break;
                case "RelayMount": Put("Target_Housing", p + t.forward * .05f, t.rotation, new Vector3(1.25f, 1.25f, 1)); break;
                case "DamagedPanel": Put("Target_Housing", p + Vector3.forward * .03f, Yaw(180)); break;
                case "ReactorCore":
                    Put("Reactor_Core", p, Quaternion.identity);
                    NoShadow(PutMesh("Plasma", Resources.GetBuiltinResource<Mesh>("New-Cylinder.fbx"), p + Vector3.up * 1.3f, Quaternion.identity, new Vector3(4.7f, 7.0f, 4.7f), ArtMaterials.Get("Plasma"), false));
                    break;
                case "OrbitRing":
                {
                    var old = t.Find("Ring"); if (old) Object.DestroyImmediate(old.gameObject);
                    Put("Reactor_Ring", p, Quaternion.identity, Vector3.one * (p.y > 5 ? .97f : 1f), _mat, false, t).name = "Ring"; break;
                }
                case "SignBacking":
                    Put("Sign_Board", p, Yaw(180), new Vector3(s.x / 4.6f, 1, 1));
                    foreach (Transform sign in room) if (sign.name.StartsWith("Sign_") && Mathf.Abs(sign.position.z - p.z) < 1 && Mathf.Abs(sign.position.y - p.y) < 1) sign.position = new Vector3(sign.position.x, sign.position.y, p.z - .13f);
                    break;
                case "JumpPadA": case "JumpPadB":
                {
                    var bs = t.Find("Base"); var pl = t.Find("Plate");
                    bs.GetComponent<MeshRenderer>().enabled = false;
                    Put("JumpPad_Base", bs.position, Quaternion.identity);
                    pl.GetComponent<MeshFilter>().sharedMesh = GetMesh("JumpPad_Plate"); pl.localScale = new Vector3(2.1f, .1f, 2.1f); pl.position = bs.position + Vector3.up * .1f;
                    break;
                }
            }
            // Shootable panels keep their own renderer (it is tinted when hit) with a proper mesh.
            if (t.name is "DamagedPanel" or "CoreRelay")
            {
                t.GetComponent<MeshFilter>().sharedMesh = GetMesh("Target_Core");
                var ring = t.Find("Ring"); if (ring) ring.GetComponent<MeshRenderer>().enabled = false;
            }
        }
    }

    // ---- set dressing (visual only, kept tight to walls and ceilings) --------------------------------------------

    private static void OnWall(string model, bool left, float wallX, float y, float z, float scale = 1, float off = .06f)
        => Put(model, new Vector3(left ? -wallX + off : wallX - off, y, z), Yaw(left ? 90 : -90), Vector3.one * scale);

    private static void Decor(Transform room)
    {
        switch (room.name)
        {
            case "1_CryoBay":
                foreach (float z in new[] { 2.5f, 6.5f, 12, 24.5f }) for (int s = -1; s <= 1; s += 2) Put("Cables_4", new Vector3(s * 3.4f, 5.7f, z), Yaw(90));
                OnWall("Monitor_Wall", true, 8, 1.3f, 12.2f); OnWall("Monitor_Wall", false, 8, 1.3f, 6.8f);
                foreach (float z in new[] { 17.9f, 19.1f }) OnWall("Locker", true, 8, 0, z);
                Put("Canister", new Vector3(-7.4f, 0, 28.9f), Yaw(20)); Put("Canister", new Vector3(-6.8f, 0, 29.4f), Yaw(80)); Put("Canister", new Vector3(7.5f, 0, 29.3f), Yaw(0));
                break;
            case "2_FirstEncounter":
                foreach (float z in new[] { 63.2f, 64.3f, 65.4f, 73.4f, 74.5f }) for (int s = -1; s <= 1; s += 2) if (z > 70 || z < 66) OnWall("Locker", s < 0, 13, 0, z);
                OnWall("Monitor_Wall", true, 13, 1.4f, 53.8f, 1.1f); OnWall("Monitor_Wall", false, 13, 1.4f, 53.8f, 1.1f);
                foreach (float x in new[] { -8f, 8f }) for (int i = 0; i < 8; i++) if (i % 2 == 0) Put("Cables_4", new Vector3(x, 6.7f, 55 + i * 4), Yaw(90));
                Put("Canister", new Vector3(12.3f, 0, 85), Yaw(10)); Put("Canister", new Vector3(11.7f, 0, 85.4f), Yaw(60)); Put("Crate_S", new Vector3(-12.2f, 0, 85), Yaw(14));
                break;
            case "3_FirstPuzzle":
                for (int i = 0; i < 9; i++) for (int s = -1; s <= 1; s += 2) { OnWall("Pipe_Run_4", s < 0, 10, -2.6f, 96 + i * 4.44f, 1.3f); if (i % 2 == 0) OnWall("Pipe_Run_4", s < 0, 10, 8.6f, 96 + i * 4.44f, 1.4f, .1f); }
                foreach (float z in new[] { 107f, 121f }) for (int s = -1; s <= 1; s += 2) FanAt(new Vector3(s * 9.85f, 5.6f, z), Vector3.right * -s, 1.5f);
                foreach (float z in new[] { 104f, 110f, 118f, 124f }) for (int s = -1; s <= 1; s += 2) Put("Cables_4", new Vector3(s * 6, 11.6f, z), Yaw(70 * s), Vector3.one * 1.5f);
                Put("Canister", new Vector3(8.8f, 0, 95), Yaw(0)); Put("Canister", new Vector3(8.1f, 0, 94.6f), Yaw(50)); Put("Crate_S", new Vector3(-9, 0, 95.2f), Yaw(8)); Put("Locker", new Vector3(9.2f, 0, 134), Yaw(180)); Put("Locker", new Vector3(8.1f, 0, 134), Yaw(180));
                break;
            case "4_Hangar":
                foreach (float z in new[] { 144f, 145.1f, 146.2f }) for (int s = -1; s <= 1; s += 2) OnWall("Locker", s < 0, 16, 0, z);
                for (int s = -1; s <= 1; s += 2) { FanAt(new Vector3(s * 11.5f, 6.2f, 189.8f), Vector3.back, 1.4f); FanAt(new Vector3(s * 11.5f, 6.2f, 142.2f), Vector3.forward, 1.4f); OnWall("Monitor_Wall", s < 0, 16, 1.4f, 187.4f, 1.2f); }
                Put("Canister", new Vector3(-15.3f, 0, 184.6f), Yaw(0)); Put("Canister", new Vector3(-14.7f, 0, 185f), Yaw(40)); Put("Canister", new Vector3(15.3f, 0, 184.8f), Yaw(0));
                break;
            case "5_Reactor":
                foreach (float z in new[] { 204f, 232f }) for (int s = -1; s <= 1; s += 2) OnWall("Pipe_Run_4", s < 0, 11, 13.4f, z, 1.5f, .1f);
                foreach (float z in new[] { 200f, 204f, 208f, 212f, 216f, 220f, 224f, 228f, 232f, 236f }) for (int s = -1; s <= 1; s += 2) OnWall("Pipe_Run_4", s < 0, 11, 1.2f, z, 1f, .1f);
                for (int s = -1; s <= 1; s += 2) { FanAt(new Vector3(s * 7.4f, 9.5f, 198.2f), Vector3.forward, 1.7f); FanAt(new Vector3(s * 7.4f, 11.5f, 237.8f), Vector3.back, 1.7f); }
                foreach (float a in new[] { 0f, 90, 180, 270 }) Put("Cables_4", Quaternion.Euler(0, a + 45, 0) * new Vector3(0, 0, 5.4f) + new Vector3(0, 21.6f, 220), Yaw(a + 135), new Vector3(1.4f, 2, 1.4f));
                break;
            case "6_Bridge":
                Put("Captain_Chair", new Vector3(-5.2f, 0, 317.8f), Yaw(-25), Vector3.one * 1.15f); Put("Captain_Chair", new Vector3(5.2f, 0, 317.8f), Yaw(20), Vector3.one * 1.15f);
                foreach (float z in new[] { 270.5f, 281, 291, 303 }) for (int s = -1; s <= 1; s += 2) OnWall("Monitor_Wall", s < 0, 20, 1.5f, z, 1.4f);
                foreach (float z in new[] { 274f, 286, 298, 310, 320 }) for (int s = -1; s <= 1; s += 2) Put("Cables_4", new Vector3(s * 12, 13.6f, z), Yaw(90 + s * 20), Vector3.one * 1.8f);
                for (int s = -1; s <= 1; s += 2) FanAt(new Vector3(s * 11.5f, 8.2f, 268.2f), Vector3.forward, 2.2f);
                break;
            case "7_Command":
                Put("Captain_Chair", new Vector3(-3.6f, 0, 337.4f), Yaw(20)); Put("Captain_Chair", new Vector3(3.6f, 0, 337.4f), Yaw(-20));
                for (int s = -1; s <= 1; s += 2) { OnWall("Monitor_Wall", s < 0, 7, 1.4f, 332.2f, 1.2f); OnWall("Locker", s < 0, 7, 0, 340.6f); OnWall("Locker", s < 0, 7, 0, 339.5f); }
                break;
            case "Hallway":
            {
                var b = B(room.Find("WallL"));
                for (int s = -1; s <= 1; s += 2) OnWall("Pipe_Run_4", s < 0, 2.5f, 3.4f, b.center.z, .9f, .02f);
                break;
            }
        }
    }

    private static void FanAt(Vector3 p, Vector3 facing, float scale)
    {
        Put("Fan_Housing", p, Quaternion.LookRotation(facing), Vector3.one * scale);
        var f = Put("Fan", p + facing * .1f * scale, Quaternion.LookRotation(facing), Vector3.one * scale, null, false);
        f.AddComponent<Spinner>().degreesPerSecond = new Vector3(0, 0, 140);
    }
}
