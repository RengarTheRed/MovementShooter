using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Import rules for everything under Assets/Art, so regenerated files need no manual setup.</summary>
public class ArtImport : AssetPostprocessor
{
    public override uint GetVersion() => 14;

    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/Art/Models/")) return;
        var m = (ModelImporter)assetImporter;
        bool character = assetPath.Contains("/Characters/");
        m.materialImportMode = ModelImporterMaterialImportMode.None;
        m.importBlendShapes = m.importCameras = m.importLights = m.importVisibility = false;
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.None; // the shaders project their detail instead
        m.meshCompression = character || assetPath.Contains("/Kit/") ? ModelImporterMeshCompression.Off : ModelImporterMeshCompression.Low;
        m.isReadable = assetPath.Contains("/Kit/"); // the lightmap UV step below needs CPU access
        m.addCollider = false;
        m.importAnimation = character;
        m.animationType = character ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        m.generateSecondaryUV = false; // level pieces get box-projected lightmap UVs below
    }

    private void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith("Assets/Art/Models/Characters/")) return;
        var m = (ModelImporter)assetImporter;
        var clips = m.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.name = c.name.Substring(c.name.LastIndexOf('|') + 1);
            c.loopTime = c.name is "Idle" or "Walk" or "Run" or "Charge";
        }
        m.clipAnimations = clips;
    }

    private void OnPostprocessModel(GameObject root)
    {
        if (!assetPath.StartsWith("Assets/Art/Models/Kit/")) return;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>()) BoxLightmapUV(mf.sharedMesh);
    }

    private static int Side(Vector3 n)
    {
        float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
        return az >= ax && az >= ay ? (n.z >= 0 ? 0 : 1) : ay >= ax ? (n.y >= 0 ? 2 : 3) : (n.x >= 0 ? 4 : 5);
    }

    /// <summary>Which triangles have another triangle, facing the same way, close in front of them.</summary>
    private static bool[] Buried(Vector3[] v, int[] tris, int[] split, List<int> side)
    {
        int n = tris.Length / 3; var result = new bool[n]; var a = new Vector2[n * 3]; var depth = new float[n * 3]; var box = new Vector4[n]; var s = new int[n];
        for (int i = 0; i < n * 3; i++)
        {
            var p = v[tris[i]]; int d = side[split[i]]; s[i / 3] = d;
            a[i] = d < 2 ? new Vector2(p.x, p.y) : d < 4 ? new Vector2(p.x, p.z) : new Vector2(p.z, p.y);
            depth[i] = (d < 2 ? p.z : d < 4 ? p.y : p.x) * (d % 2 == 0 ? 1 : -1);
        }
        for (int i = 0; i < n; i++)
        {
            var lo = Vector2.Min(a[i * 3], Vector2.Min(a[i * 3 + 1], a[i * 3 + 2])); var hi = Vector2.Max(a[i * 3], Vector2.Max(a[i * 3 + 1], a[i * 3 + 2]));
            box[i] = new Vector4(lo.x, lo.y, hi.x, hi.y);
        }
        for (int i = 0; i < n; i++)
        {
            var c = (a[i * 3] + a[i * 3 + 1] + a[i * 3 + 2]) / 3f; float z = (depth[i * 3] + depth[i * 3 + 1] + depth[i * 3 + 2]) / 3f;
            for (int j = 0; j < n; j++)
            {
                if (s[j] != s[i] || j == i || c.x < box[j].x || c.y < box[j].y || c.x > box[j].z || c.y > box[j].w) continue;
                Vector2 p0 = a[j * 3], e0 = a[j * 3 + 1] - p0, e1 = a[j * 3 + 2] - p0, q = c - p0; float det = e0.x * e1.y - e0.y * e1.x;
                if (Mathf.Abs(det) < 1e-9f) continue;
                float u = (q.x * e1.y - q.y * e1.x) / det, w = (e0.x * q.y - e0.y * q.x) / det;
                if (u < 0 || w < 0 || u + w > 1) continue;
                float gap = depth[j * 3] + (depth[j * 3 + 1] - depth[j * 3]) * u + (depth[j * 3 + 2] - depth[j * 3]) * w - z;
                if (gap > .002f && gap < .8f) { result[i] = true; break; }
            }
        }
        return result;
    }

    /// <summary>
    /// Lightmap UVs made by flattening the piece onto the six sides of its bounding box. Small bevels and panels
    /// share the texels of the surface they sit on, so a low-resolution lightmap stays free of seams and bleeding.
    /// </summary>
    private static void BoxLightmapUV(Mesh mesh)
    {
        const float margin = 0.14f; // metres between islands (about 1.5 texels)
        var v = mesh.vertices; var n = mesh.normals; var c = mesh.colors32; var uv = mesh.uv; var tris = mesh.triangles;
        // The side most of the piece faces (+Z for walls, +Y for floors). Thin edges and bevels borrow its lighting.
        var area = new float[6];
        for (int t = 0; t < tris.Length; t += 3) { var fn = Vector3.Cross(v[tris[t + 1]] - v[tris[t]], v[tris[t + 2]] - v[tris[t]]); area[Side(fn)] += fn.magnitude; }
        int main = 0; for (int s = 1; s < 6; s++) if (area[s] > area[main] * 1.05f) main = s;
        var mainDir = main < 2 ? Vector3.forward : main < 4 ? Vector3.up : Vector3.right; if (main % 2 == 1) mainDir = -mainDir;
        var remap = new Dictionary<long, int>();
        var src = new List<int>(); var side = new List<int>(); var outTris = new int[tris.Length];
        for (int t = 0; t < tris.Length; t += 3)
        {
            var fn = Vector3.Cross(v[tris[t + 1]] - v[tris[t]], v[tris[t + 2]] - v[tris[t]]);
            int s = Side(fn);
            float d0 = Vector3.Dot(v[tris[t]], mainDir), d1 = Vector3.Dot(v[tris[t + 1]], mainDir), d2 = Vector3.Dot(v[tris[t + 2]], mainDir);
            if (s != main && Vector3.Dot(fn.normalized, mainDir) > -.2f && Mathf.Max(d0, d1, d2) - Mathf.Min(d0, d1, d2) < .13f) s = main;
            for (int k = 0; k < 3; k++)
            {
                long key = (long)tris[t + k] * 6 + s;
                if (!remap.TryGetValue(key, out int id)) { id = src.Count; remap[key] = id; src.Add(tris[t + k]); side.Add(s); }
                outTris[t + k] = id;
            }
        }
        var buried = Buried(v, tris, outTris, side);
        Vector2 Flat(int i) { var p = v[src[i]]; return side[i] < 2 ? new Vector2(p.x, p.y) : side[i] < 4 ? new Vector2(p.x, p.z) : new Vector2(p.z, p.y); }
        var min = new Vector2[6]; var max = new Vector2[6]; var used = new bool[6];
        for (int i = 0; i < src.Count; i++)
        {
            var f = Flat(i); int s = side[i];
            if (!used[s]) { used[s] = true; min[s] = max[s] = f; }
            min[s] = Vector2.Min(min[s], f); max[s] = Vector2.Max(max[s], f);
        }
        var order = new List<int>();
        for (int s = 0; s < 6; s++) if (used[s]) order.Add(s);
        order.Sort((a, b) => (max[b].y - min[b].y).CompareTo(max[a].y - min[a].y));
        // Shelf-pack the sides into the smallest square that fits.
        float size = 0.1f; var at = new Vector2[6];
        foreach (int s in order) size = Mathf.Max(size, max[s].x - min[s].x + margin * 2);
        for (; ; size *= 1.06f)
        {
            float x = margin, y = margin, shelf = 0; bool ok = true;
            foreach (int s in order)
            {
                var d = max[s] - min[s];
                if (x + d.x + margin > size) { x = margin; y += shelf + margin; shelf = 0; }
                at[s] = new Vector2(x, y); x += d.x + margin; shelf = Mathf.Max(shelf, d.y);
                if (y + d.y + margin > size) { ok = false; break; }
            }
            if (ok) break;
        }
        int count = src.Count;
        var nv = new Vector3[count]; var nn = new Vector3[count]; var nc = new Color32[count]; var nuv = new Vector2[count]; var uv2 = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            int o = src[i]; nv[i] = v[o]; nn[i] = n[o]; if (c.Length > 0) nc[i] = c[o]; if (uv.Length > 0) nuv[i] = uv[o];
            uv2[i] = (Flat(i) - min[side[i]] + at[side[i]]) / size;
        }
        // Surfaces hidden behind another panel must not write into the texels of the panel in front: shrink them to a point.
        // Their vertices are shared only with neighbours on the same side, so give them their own copies.
        var ev = new List<Vector3>(nv); var en = new List<Vector3>(nn); var ec = new List<Color32>(nc); var eu = new List<Vector2>(nuv); var e2 = new List<Vector2>(uv2);
        for (int t = 0; t < outTris.Length; t += 3)
        {
            if (!buried[t / 3]) continue;
            var mid = (uv2[outTris[t]] + uv2[outTris[t + 1]] + uv2[outTris[t + 2]]) / 3f;
            for (int k = 0; k < 3; k++)
            {
                int o = outTris[t + k]; ev.Add(nv[o]); en.Add(nn[o]); ec.Add(nc[o]); eu.Add(nuv[o]); e2.Add(mid); outTris[t + k] = ev.Count - 1;
            }
        }
        nv = ev.ToArray(); nn = en.ToArray(); nc = ec.ToArray(); nuv = eu.ToArray(); uv2 = e2.ToArray(); count = nv.Length;

        mesh.indexFormat = count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.vertices = nv; mesh.normals = nn; if (c.Length > 0) mesh.colors32 = nc; mesh.uv = nuv; mesh.uv2 = uv2; mesh.triangles = outTris;
        mesh.RecalculateBounds();

    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Art/Textures/")) return;
        var t = (TextureImporter)assetImporter;
        string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        t.mipmapEnabled = true;
        t.wrapMode = TextureWrapMode.Repeat;
        t.maxTextureSize = 2048;
        if (n.StartsWith("FX_"))
        {
            t.wrapMode = TextureWrapMode.Clamp;
            t.alphaIsTransparency = true;
        }
        else if (n.StartsWith("UI_"))
        {
            t.textureType = TextureImporterType.Sprite;
            t.spriteImportMode = SpriteImportMode.Single;
            t.mipmapEnabled = false;
            t.alphaIsTransparency = true;
            t.wrapMode = TextureWrapMode.Clamp;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            if (n.StartsWith("UI_Panel")) t.spriteBorder = new Vector4(20, 20, 20, 20);
        }
        else if (n == "T_SpaceSky")
        {
            t.textureShape = TextureImporterShape.TextureCube;
            t.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
            t.wrapMode = TextureWrapMode.Clamp;
            t.maxTextureSize = 1024;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
        }
        else if (n.EndsWith("Normal"))
        {
            // The art shaders read these as plain vectors, not Unity's packed normal format.
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = false;
            t.anisoLevel = 4;
        }
        else
        {
            t.sRGBTexture = n.EndsWith("Albedo") || n.EndsWith("Emission");
            t.anisoLevel = 4;
        }
    }
}
