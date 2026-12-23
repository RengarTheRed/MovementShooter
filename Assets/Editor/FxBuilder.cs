using UnityEditor;
using UnityEngine;

/// <summary>Authors the particle effects in Assets/Prefabs/FX from code so they stay consistent.</summary>
public static class FxBuilder
{
    private const string Dir = "Assets/Prefabs/FX/";

    private static ParticleSystem Make(Transform parent, string name, string material, float duration, bool loop, int max,
        ParticleSystemRenderMode mode = ParticleSystemRenderMode.Billboard)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        if (parent) go.layer = parent.gameObject.layer;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.duration = duration; m.loop = loop; m.maxParticles = max; m.playOnAwake = true; m.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = ArtMaterials.Get(material); r.renderMode = mode; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        return ps;
    }

    private static void BurstOf(ParticleSystem ps, int count, float rate = 0)
    {
        var e = ps.emission; e.enabled = true; e.rateOverTime = rate;
        if (count > 0) e.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
    }

    private static void Fade(ParticleSystem ps, float hold = .2f, float fadeIn = 0)
    {
        var c = ps.colorOverLifetime; c.enabled = true; var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            fadeIn > 0 ? new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, fadeIn), new GradientAlphaKey(1, hold), new GradientAlphaKey(0, 1) } : new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, hold), new GradientAlphaKey(0, 1) });
        c.color = g;
    }

    private static void Size(ParticleSystem ps, float from, float to)
    { var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, from, 1, to)); }

    private static void Flipbook(ParticleSystem ps)
    {
        var t = ps.textureSheetAnimation; t.enabled = true; t.numTilesX = 4; t.numTilesY = 4; t.animation = ParticleSystemAnimationType.WholeSheet;
        t.frameOverTime = new ParticleSystem.MinMaxCurve(0, 1); t.startFrame = new ParticleSystem.MinMaxCurve(0, 0); t.cycleCount = 1; t.frameOverTime = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0, 1, 1));
    }

    private static ParticleSystem.MinMaxCurve R(float a, float b) => new(a, b);

    public static void Build()
    {
        System.IO.Directory.CreateDirectory(Dir);
        ArtMaterials.Make("FX_Fire", "Station/FxAdditive", m => { m.SetTexture("_BaseMap", ArtMaterials.Load<Texture>("Assets/Art/Textures/FX_Smoke.png")); m.SetColor("_BaseColor", new Color(3.6f, 1.25f, .28f, 1)); m.SetFloat("_Dst", 1); });
        ArtMaterials.Make("FX_Steam", "Station/FxAdditive", m => { m.SetTexture("_BaseMap", ArtMaterials.Load<Texture>("Assets/Art/Textures/FX_Smoke.png")); m.SetColor("_BaseColor", new Color(.55f, .62f, .68f, .22f)); m.SetFloat("_Dst", 10); });
        Impact(); Explosion();
        AssetDatabase.SaveAssets();
    }

    private static void Save(GameObject g) { PrefabUtility.SaveAsPrefabAsset(g, Dir + g.name + ".prefab"); Object.DestroyImmediate(g); }

    private static void Impact()
    {
        var root = new GameObject("Impact"); var t = root.transform; var fx = root.AddComponent<FxParticles>(); fx.lifetime = .6f;
        var flash = Make(t, "Flash", "FX_Flash", .1f, false, 2); var m = flash.main; m.startLifetime = .09f; m.startSpeed = 0; m.startSize = 1.5f; m.startRotation = R(0, 6.28f); BurstOf(flash, 1); Fade(flash, .1f);
        var glow = Make(t, "Glow", "FX_Glow", .1f, false, 2); m = glow.main; m.startLifetime = .16f; m.startSpeed = 0; m.startSize = 2.2f; BurstOf(glow, 1); Fade(glow, .05f); Size(glow, 1, .3f);
        var ring = Make(t, "Ring", "FX_Ring", .1f, false, 2); m = ring.main; m.startLifetime = .2f; m.startSpeed = 0; m.startSize = 1.6f; BurstOf(ring, 1); Fade(ring, .05f); Size(ring, .15f, 1);
        var sparks = Make(t, "Sparks", "FX_Spark", .1f, false, 20, ParticleSystemRenderMode.Stretch); m = sparks.main; m.startLifetime = R(.15f, .4f); m.startSpeed = R(3, 9); m.startSize = R(.05f, .1f); m.gravityModifier = 1.5f; m.simulationSpace = ParticleSystemSimulationSpace.World; m.scalingMode = ParticleSystemScalingMode.Shape;
        BurstOf(sparks, 9); Fade(sparks, .4f); var sh = sparks.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = .04f; var r = sparks.GetComponent<ParticleSystemRenderer>(); r.velocityScale = .03f; r.lengthScale = 2.5f;
        Save(root);
    }

    private static void Explosion()
    {
        var root = new GameObject("ExplosionFx"); var t = root.transform; var fx = root.AddComponent<FxParticles>(); fx.lifetime = 2.4f; // authored for a 1 m radius
        var glow = Make(t, "Glow", "FX_Glow", .1f, false, 2); var m = glow.main; m.startLifetime = .28f; m.startSpeed = 0; m.startSize = 4.4f; m.startColor = new Color(1f, .55f, .25f); BurstOf(glow, 1); Fade(glow, .1f);
        var flash = Make(t, "Flash", "FX_Flash", .1f, false, 3); m = flash.main; m.startLifetime = .1f; m.startSpeed = 0; m.startSize = R(2.4f, 3.2f); m.startRotation = R(0, 6.28f); m.startColor = new Color(1f, .85f, .6f); BurstOf(flash, 2); Fade(flash, .2f);
        var ring = Make(t, "Shockwave", "FX_Ring", .1f, false, 2, ParticleSystemRenderMode.HorizontalBillboard); m = ring.main; m.startLifetime = .4f; m.startSpeed = 0; m.startSize = 3.6f; m.startColor = new Color(1f, .6f, .3f); BurstOf(ring, 1); Fade(ring, .05f); Size(ring, .08f, 1);
        var smoke = Make(t, "Smoke", "FX_Smoke", .2f, false, 16); m = smoke.main; m.startLifetime = R(1.0f, 2.0f); m.startSpeed = R(.25f, .8f); m.startSize = R(1.0f, 1.7f); m.startRotation = R(0, 6.28f); m.startColor = new Color(.10f, .085f, .08f, .75f); m.gravityModifier = -.04f; BurstOf(smoke, 10); Fade(smoke, .25f, .12f); Flipbook(smoke); var sh = smoke.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = .35f; Size(smoke, .6f, 1.2f); smoke.GetComponent<ParticleSystemRenderer>().sortingFudge = 10;
        var fire = Make(t, "Fire", "FX_Fire", .2f, false, 20); m = fire.main; m.startLifetime = R(.35f, .7f); m.startSpeed = R(.5f, 1.8f); m.startSize = R(.8f, 1.5f); m.startRotation = R(0, 6.28f); BurstOf(fire, 14); Fade(fire, .15f); Flipbook(fire); sh = fire.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = .25f; Size(fire, .5f, 1.1f);
        var sparks = Make(t, "Sparks", "FX_Spark", .1f, false, 60, ParticleSystemRenderMode.Stretch); m = sparks.main; m.startLifetime = R(.4f, 1.1f); m.startSpeed = R(5, 15); m.startSize = R(.06f, .14f); m.startColor = new Color(3f, 1.4f, .5f); m.gravityModifier = 1.4f; m.simulationSpace = ParticleSystemSimulationSpace.World; m.scalingMode = ParticleSystemScalingMode.Shape;
        BurstOf(sparks, 40); Fade(sparks, .5f); sh = sparks.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = .1f; var r = sparks.GetComponent<ParticleSystemRenderer>(); r.velocityScale = .035f; r.lengthScale = 2f;
        var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(t, false); l.type = LightType.Point; l.color = new Color(1f, .5f, .2f); l.intensity = 60; l.range = 14; l.shadows = LightShadows.None;
        fx.flash = l;
        Save(root);
    }

    /// <summary>A soft camera-facing glow. Mats.Tint on the returned renderer recolours it.</summary>
    public static Renderer Glow(Transform parent, string name, float size, Color? color = null)
    {
        var old = parent.Find(name); if (old) Object.DestroyImmediate(old.gameObject);
        var ps = Make(parent, name, "FX_Glow", 1, true, 1); var m = ps.main; m.startLifetime = 100000; m.startSpeed = 0; m.startSize = size; m.prewarm = false; m.startColor = color ?? Color.white;
        BurstOf(ps, 1); var sh = ps.shape; sh.enabled = false;
        return ps.GetComponent<ParticleSystemRenderer>();
    }

    /// <summary>Adds a looping ambient effect under a prefab or scene object.</summary>
    public static ParticleSystem Attach(Transform parent, string kind, Color color, Vector3 pos, float scale = 1)
    {
        var old = parent.Find("Fx_" + kind); if (old) Object.DestroyImmediate(old.gameObject);
        ParticleSystem ps; ParticleSystem.MainModule m; ParticleSystem.ShapeModule sh;
        switch (kind)
        {
            case "Dust": // drifting motes around the player
                ps = Make(parent, "Fx_Dust", "FX_Glow", 8, true, 140); m = ps.main; m.startLifetime = R(5, 9); m.startSpeed = 0; m.startSize = R(.012f, .035f); m.startColor = new Color(color.r, color.g, color.b, .35f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.prewarm = true;
                BurstOf(ps, 0, 18); Fade(ps, .7f, .25f); sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(16, 5, 16);
                var n = ps.noise; n.enabled = true; n.strength = .12f; n.frequency = .3f; n.scrollSpeed = .1f; break;
            case "Swirl": // sparks pulled into the portal
                ps = Make(parent, "Fx_Swirl", "FX_Spark", 1, true, 60, ParticleSystemRenderMode.Stretch); m = ps.main; m.startLifetime = R(.25f, .5f); m.startSpeed = -1.4f; m.startSize = R(.02f, .045f); m.startColor = color;
                BurstOf(ps, 0, 70); Fade(ps, .5f, .2f); sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = .72f; sh.radiusThickness = .1f; var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.velocityScale = .08f; pr.lengthScale = 1.5f; break;
            case "Motes": // rising sparkle over pickups and jump pads
                ps = Make(parent, "Fx_Motes", "FX_Glow", 2, true, 24); m = ps.main; m.startLifetime = R(.9f, 1.6f); m.startSpeed = R(.4f, .9f); m.startSize = R(.03f, .07f); m.startColor = color; m.prewarm = true;
                BurstOf(ps, 0, 9); Fade(ps, .4f, .15f); sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = .42f; sh.rotation = new Vector3(-90, 0, 0); break;
            case "Embers":
                ps = Make(parent, "Fx_Embers", "FX_Glow", 6, true, 160); m = ps.main; m.startLifetime = R(3, 6); m.startSpeed = R(.6f, 1.8f); m.startSize = R(.03f, .10f); m.startColor = color; m.prewarm = true;
                BurstOf(ps, 0, 26); Fade(ps, .5f, .1f); sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.rotation = new Vector3(-90, 0, 0); n = ps.noise; n.enabled = true; n.strength = .5f; n.frequency = .4f; break;
            case "Steam":
                ps = Make(parent, "Fx_Steam", "FX_Steam", 4, true, 24); m = ps.main; m.startLifetime = R(1.2f, 2f); m.startSpeed = R(1.6f, 2.6f); m.startSize = R(.4f, .8f); m.startRotation = R(0, 6.28f); m.startColor = color; m.prewarm = true;
                BurstOf(ps, 0, 9); Fade(ps, .2f, .1f); Flipbook(ps); Size(ps, .35f, 1.5f); sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 9; sh.radius = .04f; break;
            default: // Sparks: electrical arcing from broken panels
                ps = Make(parent, "Fx_Sparks", "FX_Spark", 3.1f, true, 60, ParticleSystemRenderMode.Stretch); m = ps.main; m.startLifetime = R(.25f, .7f); m.startSpeed = R(1.5f, 5f); m.startSize = R(.03f, .06f); m.startColor = color; m.gravityModifier = 1.2f; m.simulationSpace = ParticleSystemSimulationSpace.World;
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(.2f, 14), new ParticleSystem.Burst(.45f, 7), new ParticleSystem.Burst(2.1f, 18) }); Fade(ps, .5f); sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 40; sh.radius = .1f;
                pr = ps.GetComponent<ParticleSystemRenderer>(); pr.velocityScale = .04f; pr.lengthScale = 2f; break;
        }
        ps.transform.localPosition = pos; ps.transform.localScale = Vector3.one * scale;
        return ps;
    }
}
