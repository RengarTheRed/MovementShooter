using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Draws only the rooms the camera can see. The station is a chain of sections joined by doorways, so
/// this walks outwards from the camera's section, narrowing the view to each doorway in turn, and stops
/// at a shut door or once nothing is left in view.
/// </summary>
public class RoomCuller : MonoBehaviour
{
    [Serializable]
    public class Doorway
    {
        public Vector3 centre;
        public Vector2 size = new(4.6f, 4.4f);
        [Tooltip("Blocks the view until it is unlocked. Empty for an open doorway.")]
        public Door door;
    }

    [Tooltip("Rooms and hallways in order along +Z.")]
    public Transform[] sections;
    [Tooltip("doorways[i] joins sections[i] and sections[i + 1].")]
    public Doorway[] doorways;
    public Player player;
    public MenuCamera menuCamera;

    private const float Overlap = 0.8f; // pieces this close to a doorway belong to both sides
    private static readonly Rect Full = new(0f, 0f, 1f, 1f);

    private List<Renderer>[] _own, _shared;
    private bool[] _visible, _was, _sharedWas;

    private void Start()
    {
        int n = sections.Length;
        _own = new List<Renderer>[n];
        _shared = new List<Renderer>[n - 1];
        _visible = new bool[n];
        _was = new bool[n];
        _sharedWas = new bool[n - 1];
        for (int i = 0; i < n - 1; i++) { _shared[i] = new List<Renderer>(); _sharedWas[i] = true; }
        for (int i = 0; i < n; i++)
        {
            _own[i] = new List<Renderer>();
            _was[i] = true;
            foreach (var r in sections[i].GetComponentsInChildren<Renderer>(true))
            {
                int side = i > 0 && Near(r, i - 1) ? i - 1 : i < n - 1 && Near(r, i) ? i : -1;
                (side < 0 ? _own[i] : _shared[side]).Add(r);
            }
        }
    }

    private bool Near(Renderer r, int doorway)
    {
        var b = r.bounds;
        float z = doorways[doorway].centre.z;
        return r.GetComponentInParent<Door>(true) != null
            ? Mathf.Abs(r.transform.position.z - z) < 2f
            : b.min.z < z + Overlap && b.max.z > z - Overlap;
    }

    private void LateUpdate()
    {
        var cam = player.Camera.isActiveAndEnabled ? player.Camera : menuCamera.menuCamera;
        Vector3 eye = cam.transform.position;
        int here = 0;
        while (here < doorways.Length && eye.z > doorways[here].centre.z) here++;

        Array.Clear(_visible, 0, _visible.Length);
        _visible[here] = true;
        Walk(cam, eye, here, 1);
        Walk(cam, eye, here, -1);

        for (int i = 0; i < sections.Length; i++) Show(_own[i], ref _was[i], _visible[i]);
        for (int i = 0; i < _shared.Length; i++) Show(_shared[i], ref _sharedWas[i], _visible[i] || _visible[i + 1]);
    }

    private void Walk(Camera cam, Vector3 eye, int section, int step)
    {
        Rect view = Full;
        while (true)
        {
            int d = step > 0 ? section : section - 1;
            if (d < 0 || d >= doorways.Length) return;
            var way = doorways[d];
            if (way.door != null && !way.door.IsOpen) return;
            view = Clip(view, cam, eye, way);
            if (view.width <= 0f || view.height <= 0f) return;
            section += step;
            _visible[section] = true;
        }
    }

    /// <summary>The part of <paramref name="view"/> (viewport space) that looks through a doorway.</summary>
    private static Rect Clip(Rect view, Camera cam, Vector3 eye, Doorway way)
    {
        if (Mathf.Abs(eye.z - way.centre.z) < 1.5f) return view; // standing in it
        Vector2 min = Vector2.one * 10f, max = Vector2.one * -10f;
        int behind = 0;
        for (int i = 0; i < 4; i++)
        {
            Vector3 corner = way.centre + new Vector3((i & 1) == 0 ? -way.size.x : way.size.x, (i & 2) == 0 ? -way.size.y : way.size.y) * 0.5f;
            Vector3 p = cam.WorldToViewportPoint(corner);
            if (p.z <= 0.01f) { behind++; continue; }
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
        if (behind == 4) return Rect.zero;
        if (behind > 0) return view; // straddles the camera plane: don't try to be clever
        return Rect.MinMaxRect(Mathf.Max(view.xMin, min.x), Mathf.Max(view.yMin, min.y),
            Mathf.Min(view.xMax, max.x), Mathf.Min(view.yMax, max.y));
    }

    private static void Show(List<Renderer> group, ref bool was, bool now)
    {
        if (was == now) return;
        was = now;
        foreach (var r in group) if (r) r.forceRenderingOff = !now;
    }

    private void OnDisable()
    {
        if (_own == null) return;
        for (int i = 0; i < _own.Length; i++) Show(_own[i], ref _was[i], true);
        for (int i = 0; i < _shared.Length; i++) Show(_shared[i], ref _sharedWas[i], true);
    }
}
