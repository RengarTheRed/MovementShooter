using UnityEngine;

/// <summary>Greybox colour palette and runtime recolouring helpers.</summary>
public static class Mats
{
    // Palette
    public static readonly Color Floor = new(0.20f, 0.22f, 0.26f);
    public static readonly Color Wall = new(0.40f, 0.43f, 0.48f);
    public static readonly Color Ceiling = new(0.32f, 0.34f, 0.38f);
    public static readonly Color Trim = new(0.15f, 0.16f, 0.18f);
    public static readonly Color Seam = new(0.07f, 0.075f, 0.085f);
    public static readonly Color Cover = new(0.62f, 0.55f, 0.42f);
    public static readonly Color Platform = new(0.5f, 0.52f, 0.56f);
    public static readonly Color RunWall = new(0.22f, 0.42f, 0.85f);
    public static readonly Color Accent = new(0.2f, 0.8f, 1f);
    public static readonly Color Hazard = new(1f, 0.25f, 0.1f);
    public static readonly Color Locked = new(1f, 0.15f, 0.1f);
    public static readonly Color Unlocked = new(0.2f, 1f, 0.35f);
    public static readonly Color Interact = new(1f, 0.75f, 0.1f);
    public static readonly Color Portal = new(0.9f, 0.2f, 1f);
    public static readonly Color PlayerShot = new(0.3f, 0.9f, 1f);
    public static readonly Color EnemyShot = new(1f, 0.45f, 0.05f);
    public static readonly Color MeleeAlien = new(0.35f, 0.8f, 0.3f);
    public static readonly Color GunAlien = new(0.55f, 0.3f, 0.85f);
    public static readonly Color BossAlien = new(0.6f, 0.12f, 0.15f);
    public static readonly Color Gun = new(0.18f, 0.19f, 0.22f);

    // How hot glowing parts look (emission = colour x glow x this). Above ~1 they start to bloom.
    public const float EmissionScale = 1.2f;

    private static MaterialPropertyBlock _block;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissiveColorId = Shader.PropertyToID("_EmissiveColor");
    private static readonly int EmissiveWeightId = Shader.PropertyToID("_EmissiveExposureWeight");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    /// <summary>
    /// Recolours a renderer at runtime without touching its material asset (door lights, switch
    /// buttons, hit flashes, projectile colours).
    /// </summary>
    public static void Tint(Renderer renderer, Color color, float emission = 0f)
    {
        if (renderer == null) return;
        _block ??= new MaterialPropertyBlock();
        _block.Clear();
        Color glow = color * (emission * EmissionScale);
        _block.SetColor(BaseColorId, color);
        _block.SetColor(ColorId, color);
        _block.SetColor(EmissiveColorId, glow);
        _block.SetFloat(EmissiveWeightId, 0f);
        _block.SetColor(EmissionColorId, glow);
        renderer.SetPropertyBlock(_block);
    }

    /// <summary>Removes a <see cref="Tint"/> so the renderer shows its material again.</summary>
    public static void ClearTint(Renderer renderer)
    {
        if (renderer != null) renderer.SetPropertyBlock(null);
    }

    /// <summary>Writes colour + glow into a material (used when authoring the greybox materials).</summary>
    public static void SetColor(Material mat, Color color, float emission = 0f)
    {
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);

        Color glow = color * (emission * EmissionScale);
        if (mat.HasProperty("_EmissiveColor")) // HDRP
        {
            if (mat.HasProperty("_EmissiveExposureWeight")) mat.SetFloat("_EmissiveExposureWeight", 0f);
            mat.SetColor("_EmissiveColor", glow);
        }
        if (mat.HasProperty("_EmissionColor")) // URP / Built-in
        {
            // Emission stays on (black when unused) so runtime tints can make anything glow.
            mat.SetColor("_EmissionColor", glow);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission; // URP keys _EMISSION off this flag
        }
    }
}
