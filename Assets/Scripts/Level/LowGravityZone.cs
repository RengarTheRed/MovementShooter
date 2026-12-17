using System.Collections.Generic;
using UnityEngine;

/// <summary>Region with reduced gravity (checked by bounds so respawns/teleports are always correct).</summary>
public class LowGravityZone : MonoBehaviour
{
    private static readonly List<LowGravityZone> Zones = new();
    [Range(0.05f, 1f)] public float scale = 0.35f;
    [Tooltip("World-axis box centred on this object.")]
    public Vector3 size = new(10f, 10f, 10f);
    private Bounds _bounds;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Zones.Clear();

    private void OnEnable()
    {
        _bounds = new Bounds(transform.position, size);
        Zones.Add(this);
    }

    private void OnDisable() => Zones.Remove(this);

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.6f, 0.4f, 1f, 0.6f);
        Gizmos.DrawWireCube(transform.position, size);
    }

    public static float GetScale(Vector3 position)
    {
        foreach (var z in Zones)
            if (z._bounds.Contains(position)) return z.scale;
        return 1f;
    }

    public static bool IsInside(Vector3 position) => GetScale(position) < 1f;
}
