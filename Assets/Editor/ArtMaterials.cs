using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Creates and updates the materials in Assets/Art/Materials (one palette per room).</summary>
public static class ArtMaterials
{
    public const string Dir = "Assets/Art/Materials/";
    const string Tex = "Assets/Art/Textures/";

    public struct Palette
    {
        public Color a, b, accent, glow, light, floor;
        public float wear, grime;
        public Palette(Color a, Color b, Color accent, Color glow, Color light, Color floor, float wear = 0.8f, float grime = 0.7f)
        { this.a = a; this.b = b; this.accent = accent; this.glow = glow; this.light = light; this.floor = floor; this.wear = wear; this.grime = grime; }
    }

    static Color C(float r, float g, float b) => new(r, g, b, 1);

    public static readonly Dictionary<string, Palette> Rooms = new()
    {
        ["Cryo"] = new(C(.62f, .70f, .75f), C(.13f, .18f, .23f), C(.03f, .40f, .55f), C(.12f, 1.9f, 2.7f), C(3.2f, 4.1f, 4.8f), C(.24f, .28f, .32f), .7f, .55f),
        ["Crew"] = new(C(.68f, .60f, .49f), C(.21f, .18f, .16f), C(.74f, .27f, .04f), C(3.0f, 1.25f, .25f), C(4.8f, 3.7f, 2.5f), C(.27f, .25f, .23f)),
        ["Maintenance"] = new(C(.47f, .43f, .36f), C(.18f, .16f, .14f), C(.82f, .40f, .02f), C(3.2f, 1.1f, .12f), C(5f, 2.9f, 1.3f), C(.23f, .21f, .19f), 1.1f, 1.1f),
        ["Hangar"] = new(C(.60f, .62f, .64f), C(.17f, .18f, .20f), C(.62f, .06f, .04f), C(3.2f, .45f, .2f), C(4.8f, 4.5f, 4.1f), C(.25f, .26f, .28f), .9f, .8f),
        ["Reactor"] = new(C(.40f, .49f, .53f), C(.11f, .15f, .18f), C(.46f, .07f, .42f), C(.12f, 2.1f, 2.7f), C(2.4f, 4.4f, 4.1f), C(.21f, .25f, .28f), .8f, .7f),
        ["Chute"] = new(C(.45f, .33f, .30f), C(.17f, .11f, .10f), C(.65f, .12f, .03f), C(3.6f, .55f, .12f), C(4.6f, 2.6f, 2.2f), C(.22f, .18f, .17f), 1.1f, 1f),
        ["Bridge"] = new(C(.46f, .47f, .50f), C(.115f, .115f, .135f), C(.50f, .025f, .035f), C(3.6f, .28f, .18f), C(4.6f, 4.0f, 3.8f), C(.20f, .20f, .225f), .7f, .8f),
        ["Command"] = new(C(.68f, .72f, .76f), C(.13f, .17f, .22f), C(.05f, .22f, .58f), C(.25f, 1.2f, 3.0f), C(3.3f, 4.0f, 4.8f), C(.24f, .27f, .31f), .5f, .4f),
        ["Hall"] = new(C(.58f, .60f, .62f), C(.17f, .19f, .22f), C(.05f, .36f, .48f), C(.15f, 1.8f, 2.4f), C(4.4f, 4.2f, 3.9f), C(.24f, .26f, .28f)),
        // Moving things and items use object-space detail so the texture doesn't swim.
        ["Item"] = new(C(.62f, .64f, .66f), C(.15f, .17f, .20f), C(.70f, .30f, .03f), C(.15f, 1.9f, 2.6f), C(4, 4, 4), C(.25f, .26f, .28f)),
        ["Door"] = new(C(.50f, .52f, .54f), C(.17f, .19f, .22f), C(.70f, .34f, .03f), C(2.8f, 1.5f, .25f), C(4, 4, 4), C(.25f, .26f, .28f), 1.1f, .9f),
        ["Weapon"] = new(C(.50f, .53f, .56f), C(.10f, .115f, .14f), C(.85f, .30f, .02f), C(.25f, 2.6f, 3.6f), C(4, 4, 4), C(.25f, .26f, .28f), .8f, .5f),
        ["WeaponRail"] = new(C(.42f, .40f, .37f), C(.09f, .09f, .10f), C(.75f, .20f, .02f), C(4.2f, 1.7f, .3f), C(4, 4, 4), C(.25f, .26f, .28f), .8f, .5f),
        ["Glove"] = new(C(.55f, .57f, .60f), C(.13f, .15f, .19f), C(.85f, .30f, .02f), C(.2f, 1.8f, 2.5f), C(4, 4, 4), C(.25f, .26f, .28f), .6f, .5f),
        ["Explosive"] = new(C(.70f, .10f, .03f), C(.45f, .05f, .02f), C(.85f, .40f, .02f), C(4.0f, .8f, .1f), C(4, 4, 4), C(.25f, .26f, .28f), 1f, .8f),
        ["PickupHealth"] = new(C(.75f, .78f, .80f), C(.12f, .20f, .17f), C(.04f, .60f, .20f), C(.3f, 3.6f, .9f), C(1f, 4, 1.6f), C(.25f, .26f, .28f), .4f, .3f),
        ["PickupAmmo"] = new(C(.55f, .60f, .66f), C(.10f, .14f, .20f), C(.05f, .40f, .65f), C(.3f, 2.6f, 3.8f), C(1f, 3f, 4f), C(.25f, .26f, .28f), .4f, .3f),
        ["PickupShield"] = new(C(.75f, .62f, .30f), C(.22f, .16f, .08f), C(.85f, .45f, .04f), C(4.0f, 2.4f, .3f), C(4f, 2.8f, 1f), C(.25f, .26f, .28f), .4f, .3f),
        ["PortalFrame"] = new(C(.25f, .20f, .32f), C(.08f, .06f, .11f), C(.4f, .1f, .5f), C(3.0f, .5f, 4.0f), C(4, 4, 4), C(.25f, .26f, .28f), .4f, .3f),
    };

    public static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

    public static Material Get(string name) => Load<Material>($"{Dir}M_{name}.mat");

    public static Material Make(string name, string shader, System.Action<Material> setup)
    {
        System.IO.Directory.CreateDirectory(Dir);
        var m = Get(name);
        var sh = Shader.Find(shader);
        if (sh == null) throw new System.Exception("missing shader " + shader);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, $"{Dir}M_{name}.mat"); }
        m.shader = sh;
        setup(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Material Surface(string name, Palette p, bool objectSpace, float scale = 1f) => Make(name, "Station/Surface", m =>
    {
        m.SetTexture("_DetailTex", Load<Texture>(Tex + "T_SurfaceDetail.png"));
        m.SetTexture("_DetailNormal", Load<Texture>(Tex + "T_SurfaceNormal.png"));
        m.SetColor("_PaintA", p.a); m.SetColor("_PaintB", p.b); m.SetColor("_Accent", p.accent);
        m.SetColor("_Glow", p.glow); m.SetColor("_LightGlow", p.light); m.SetColor("_FloorTint", p.floor * 1.3f);
        m.SetFloat("_Wear", p.wear); m.SetFloat("_Grime", p.grime);
        m.SetFloat("_ObjectSpace", objectSpace ? 1 : 0); m.SetFloat("_DetailScale", scale);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmission;
        m.enableInstancing = true;
    });

    public static void Create()
    {
        foreach (var kv in Rooms)
        {
            bool weapon = kv.Key is "Weapon" or "WeaponRail" or "Glove", moves = weapon || kv.Key is "Item" or "Door" or "Explosive" or "PortalFrame" || kv.Key.StartsWith("Pickup");
            Surface(kv.Key, kv.Value, moves, weapon ? 5f : kv.Key.StartsWith("Pickup") ? 2.5f : 1f);
        }
        Make("SpaceSky", "Skybox/Cubemap", m => { m.SetTexture("_Tex", Load<Texture>(Tex + "T_SpaceSky.png")); m.SetFloat("_Exposure", 1f); m.SetFloat("_Rotation", 0f); });
        Run("RunForward", 1); Run("RunBack", -1);
        Energy("Plasma", "TUBE", C(.15f, 1.5f, 2.6f), C(1.9f, .35f, 2.6f), .22f, new Vector4(.03f, .22f, -.05f, .34f));
        Energy("PoolHot", "POOL", C(3.4f, 1.0f, .16f), C(.55f, .06f, .015f), .07f, new Vector4(.012f, .02f, -.016f, .011f));
        Energy("PoolCoolant", "POOL", C(.14f, 1.5f, 2.2f), C(.02f, .16f, .42f), .07f, new Vector4(.015f, .025f, -.02f, .014f));
        Energy("Portal", "PORTAL", C(1.9f, .35f, 3.2f), C(.35f, .5f, 3.0f), 1f, Vector4.zero, blend: true);
        Energy("Shield", "SHIELD", C(.2f, 1.5f, 2.6f), C(.2f, .5f, 2.4f), .3f, new Vector4(.05f, .1f, -.08f, .06f), additive: true);
        Energy("Holo", "HOLO", C(.2f, 1.1f, 2.2f), C(0, 0, 0), 1f, Vector4.zero, additive: true);
        Make("Glass", "Station/Glass", m => { m.SetTexture("_DetailTex", Load<Texture>(Tex + "T_SurfaceDetail.png")); m.SetColor("_Tint", new Color(.10f, .22f, .30f, .04f)); m.SetColor("_Rim", new Color(0, 0, 0, 0)); });
        Make("GlassPod", "Station/Glass", m => { m.SetTexture("_DetailTex", Load<Texture>(Tex + "T_SurfaceDetail.png")); m.SetColor("_Tint", new Color(.10f, .55f, .75f, .12f)); m.SetColor("_Rim", new Color(.05f, .5f, .8f, 0)); });
        Alien("Skitter", 2.6f, C(.022f, .085f, .045f), C(.22f, .25f, .12f), C(.55f, .10f, .05f), C(.022f, .05f, .045f), C(.2f, .2f, .2f), C(.10f, .075f, .05f), C(4.5f, 2.6f, .15f), C(.10f, .26f, .12f), .8f, .75f);
        Alien("Trooper", 2.2f, C(.045f, .022f, .075f), C(.17f, .10f, .17f), C(.50f, .05f, .12f), C(.05f, .04f, .08f), C(.13f, .145f, .175f), C(.07f, .06f, .06f), C(3.2f, .16f, .75f), C(.20f, .10f, .30f), .8f, .5f);
        Alien("Overlord", .85f, C(.075f, .012f, .012f), C(.22f, .095f, .055f), C(.60f, .05f, .02f), C(.030f, .026f, .032f), C(.15f, .14f, .14f), C(.11f, .085f, .065f), C(6.0f, 1.7f, .15f), C(.32f, .09f, .05f), .8f, .55f);
        Energy("PlasmaBolt", "BOLT", Color.white, Color.white, 1f, Vector4.zero, additive: true);
        foreach (var fx in new[] { "Flash", "Glow", "Ring", "Spark", "Smoke" }) Fx("FX_" + fx, "FX_" + fx, fx == "Smoke" ? 10 : 1);
        AssetDatabase.SaveAssets();
    }

    static void Alien(string name, float scale, Color skinA, Color skinB, Color flesh, Color shell, Color armor, Color claw, Color glow, Color rim, float bump, float wet) => Make(name, "Station/Alien", m =>
    {
        m.SetTexture("_SkinTex", Load<Texture>(Tex + "T_SkinDetail.png")); m.SetTexture("_SkinNormal", Load<Texture>(Tex + "T_SkinNormal.png"));
        m.SetFloat("_Scale", scale); m.SetFloat("_Bump", bump); m.SetFloat("_Wet", wet);
        m.SetColor("_SkinA", skinA); m.SetColor("_SkinB", skinB); m.SetColor("_Flesh", flesh); m.SetColor("_Shell", shell); m.SetColor("_Armor", armor); m.SetColor("_Claw", claw); m.SetColor("_Glow", glow); m.SetColor("_Rim", rim);
    });

    static void Run(string name, float dir) => Make(name, "Station/RunPanel", m =>
    { m.SetFloat("_Dir", dir); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmission; m.enableInstancing = true; });

    static void Energy(string name, string mode, Color a, Color b, float scale, Vector4 flow, bool blend = false, bool additive = false) => Make(name, "Station/Energy", m =>
    {
        m.SetTexture("_Noise", Load<Texture>(Tex + "T_FxNoise.png"));
        m.SetColor("_ColorA", a); m.SetColor("_ColorB", b); m.SetFloat("_Scale", scale); m.SetVector("_Flow", flow);
        string[] modes = { "TUBE", "POOL", "PORTAL", "SHIELD", "HOLO", "BOLT" };
        foreach (var k in modes) m.DisableKeyword("_MODE_" + k);
        m.EnableKeyword("_MODE_" + mode); m.SetFloat("_Mode", System.Array.IndexOf(modes, mode));
        bool see = blend || additive;
        m.SetFloat("_Src", 1); m.SetFloat("_Dst", additive ? 1 : blend ? 10 : 0); m.SetFloat("_ZW", see ? 0 : 1); m.SetFloat("_Cull", see ? 0 : 2);
        m.renderQueue = see ? 3000 : 2000;
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmission;
    });

    static void Fx(string name, string sprite, float dst) => Make(name, "Station/FxAdditive", m => { m.SetTexture("_BaseMap", Load<Texture>(Tex + sprite + ".png")); m.SetFloat("_Dst", dst); });
}
