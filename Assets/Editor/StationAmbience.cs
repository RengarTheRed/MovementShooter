using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Adds the ambient effects (embers, steam, sparks), looping positional sound and the room culler to the dressed station. Safe to re-run.</summary>
public static class StationAmbience
{
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        Apply();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static void Apply()
    {
        var station = Object.FindAnyObjectByType<Station>();
        var sections = station.transform.Cast<Transform>().Where(t => t.Find("Art")).ToArray();
        Culler(station, sections);
        int count = 0;
        foreach (var room in sections)
        {
            var art = room.Find("Art");
            var old = art.Find("Ambience"); if (old) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("Ambience").transform; root.SetParent(art, false);
            Transform At(Vector3 p, Quaternion? r = null) { var t = new GameObject("Point").transform; t.SetParent(root, false); t.SetPositionAndRotation(p, r ?? Quaternion.identity); count++; return t; }

            foreach (var r in room.GetComponentsInChildren<MeshRenderer>())
            {
                string mat = r.sharedMaterial ? r.sharedMaterial.name : "";
                if (mat is "M_PoolHot" or "M_PoolCoolant")
                {
                    var b = r.bounds;
                    var ps = FxBuilder.Attach(At(b.center), "Embers", mat == "M_PoolHot" ? new Color(3f, .9f, .15f, .9f) : new Color(.4f, 2f, 3f, .7f), Vector3.zero);
                    var s = ps.shape; s.scale = new Vector3(b.size.x * .95f, b.size.z * .95f, .1f);
                    var e = ps.emission; e.rateOverTime = Mathf.Clamp(b.size.x * b.size.z * .12f, 6, 45);
                    Sound(At(b.center + Vector3.up), "Lava", mat == "M_PoolHot" ? .30f : .18f, mat == "M_PoolHot" ? 1f : 1.35f, 5, 26);
                }
            }
            foreach (var pad in room.GetComponentsInChildren<JumpPad>())
            {
                var ps = FxBuilder.Attach(At(new Vector3(pad.transform.position.x, pad.plate.bounds.max.y, pad.transform.position.z)), "Motes", new Color(.35f, 1.9f, 2.6f), Vector3.zero, 1.9f);
                var m = ps.main; m.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.4f); var e = ps.emission; e.rateOverTime = 20; m.maxParticles = 60;
            }
            foreach (var core in art.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Reactor_Core"))) Sound(At(core.bounds.center), "ReactorHum", .32f, 1f, 8, 48);
            foreach (var fan in art.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Fan_Housing"))) Sound(At(fan.bounds.center), "Vent", .22f, 1f, 3, 18);
            // Leaking pipes and shorting cables, spread out so no two sit side by side.
            var random = new System.Random(room.name.Sum(ch => ch) * 31 + 17);
            var placed = new List<Vector3>();
            void Scatter(string model, int max, string kind, Color color, float scale, System.Func<MeshRenderer, (Vector3, Quaternion)> pose)
            {
                int n = 0;
                foreach (var r in art.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith(model)).OrderBy(_ => random.Next()))
                {
                    if (n >= max) break;
                    var (p, q) = pose(r);
                    if (placed.Any(o => (o - p).sqrMagnitude < 100f)) continue;
                    placed.Add(p); n++;
                    var at = At(p, q);
                    FxBuilder.Attach(at, kind, color, Vector3.zero, scale);
                    if (kind == "Sparks") Sound(at, "Buzz", .22f, 1f, 1.5f, 9);
                }
            }
            bool hot = room.name.Contains("Puzzle") || room.name.Contains("Corridor") || room.name.Contains("Reactor") || room.name.Contains("Chute");
            Scatter("Pipe_Run", hot ? 4 : 2, "Steam", new Color(1, 1, 1, .8f), 1f, r => (r.bounds.center, Quaternion.LookRotation(Vector3.Slerp(Inward(r, room), Vector3.down, .35f))));
            Scatter("Cables", 2, "Sparks", new Color(1.2f, 2.4f, 4f), 1f, r => (r.bounds.center + Vector3.down * .15f, Quaternion.LookRotation(Vector3.down)));
        }
        Debug.Log($"[ART] ambience: {count} emitters, {sections.Length} sections");
    }

    // Levels are set to sit just under the music.
    private static void Sound(Transform at, string clip, float volume, float pitch, float near, float far)
    {
        var s = at.gameObject.AddComponent<AudioSource>();
        s.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Ambience/{clip}.wav");
        if (!s.clip) throw new System.Exception("missing ambience clip " + clip);
        s.loop = true; s.playOnAwake = true; s.spatialBlend = 1; s.dopplerLevel = 0; s.volume = volume; s.pitch = pitch;
        s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = near; s.maxDistance = far; s.spread = 60; s.priority = 200;
    }

    private static Vector3 Inward(Renderer r, Transform room) => r.bounds.center.x > 0 ? Vector3.left : Vector3.right;

    private static void Culler(Station station, Transform[] sections)
    {
        var c = station.GetComponent<RoomCuller>(); if (!c) c = station.gameObject.AddComponent<RoomCuller>();
        var posts = station.GetComponentsInChildren<Transform>().Where(t => t.name == "DoorPost" && t.position.x < 0).OrderBy(t => t.position.z).ToArray();
        var doors = station.GetComponentsInChildren<Door>().Where(d => d.name != "PodDoor").ToArray();
        if (posts.Length != sections.Length - 1) throw new System.Exception($"{posts.Length} doorways for {sections.Length} sections");
        c.sections = sections;
        c.doorways = posts.Select(p => new RoomCuller.Doorway
        {
            centre = new Vector3(0, p.position.y, p.position.z),
            door = doors.FirstOrDefault(d => Mathf.Abs(d.transform.position.z - p.position.z) < 1f),
        }).ToArray();
        c.player = Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        c.menuCamera = Object.FindAnyObjectByType<MenuCamera>(FindObjectsInactive.Include);
        EditorUtility.SetDirty(c);
        Debug.Log("[ART] doorways " + string.Join(" ", c.doorways.Select(d => d.centre.z + (d.door ? "D" : ""))));
    }
}
