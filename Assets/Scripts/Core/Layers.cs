using UnityEngine;

/// <summary>Physics layer lookups (names match ProjectSettings/TagManager).</summary>
public static class Layers
{
    public const int IgnoreRaycast = 2;

    public static int Player => Get("Player", 10);
    public static int Enemy => Get("Enemy", 9);
    public static int Projectile => Get("Projectile", 13);
    public static int Interactable => Get("Interactable", 11);

    /// <summary>Solid level geometry (walls, floors, doors, switches).</summary>
    public static int EnvironmentMask =>
        ~((1 << Player) | (1 << Enemy) | (1 << Projectile) | (1 << IgnoreRaycast));

    /// <summary>Everything a bullet can hit.</summary>
    public static int ShootMask => ~((1 << Projectile) | (1 << IgnoreRaycast));

    private static int Get(string name, int fallback)
    {
        int layer = LayerMask.NameToLayer(name);
        return layer < 0 ? fallback : layer;
    }

    public static void SetRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetRecursive(child.gameObject, layer);
    }
}
