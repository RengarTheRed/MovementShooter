using UnityEngine;

/// <summary>Visual effects: tracers, impact sparks and explosions (prefabs in GameAssets).</summary>
public static class Fx
{
    public static void Tracer(Vector3 from, Vector3 to, Color color, float width, float duration)
    {
        var assets = GameAssets.Instance;
        if (assets == null || assets.tracer == null) return;
        var lr = Object.Instantiate(assets.tracer);
        lr.positionCount = 2;
        lr.SetPosition(0, from);
        lr.SetPosition(1, to);
        lr.widthMultiplier = width;
        Mats.Tint(lr, color, 4f);
        Fade(lr.gameObject).Init(duration, lr);
    }

    public static void Burst(Vector3 position, Color color, float size)
    {
        var assets = GameAssets.Instance;
        if (assets != null && assets.impact != null) FxParticles.Play(assets.impact, position, color * 2.5f, size * 1.2f);
        else Ball(position, color, size, 5f, 0.15f, 1.8f);
    }

    public static void Explosion(Vector3 position, float radius)
    {
        var assets = GameAssets.Instance;
        if (assets != null && assets.explosion != null) FxParticles.Play(assets.explosion, position, Color.white, radius * 0.6f);
        else Ball(position, Mats.Hazard, radius * 0.4f, 6f, 0.35f, 2.5f);
    }

    private static void Ball(Vector3 position, Color color, float size, float glow, float duration, float grow)
    {
        var assets = GameAssets.Instance;
        if (assets == null || assets.burst == null) return;
        var r = Object.Instantiate(assets.burst, position, Quaternion.identity);
        r.transform.localScale = Vector3.one * size;
        Mats.Tint(r, color, glow);
        Fade(r.gameObject).Init(duration, null, grow);
    }

    private static FxFade Fade(GameObject go) => go.TryGetComponent<FxFade>(out var f) ? f : go.AddComponent<FxFade>();
}
