using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>Skins the HUD, menus and door signs: panels, bars, typeface. Layout and wiring stay as authored. Safe to re-run.</summary>
public static class UIDresser
{
    private const string FontDir = "Assets/UI/Fonts/";
    private static readonly Color Accent = new(.20f, .80f, 1f), Panel = new(.025f, .045f, .07f, .72f);
    private static TMP_FontAsset _display, _body;
    private static Material _displayHud, _bodyHud;

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        _body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontDir + "CourierPrime-Bold SDF.asset");
        _display = DisplayFont();
        _displayHud = Shadowed(_display, "StationDisplay HUD"); _bodyHud = Shadowed(_body, "CourierPrime HUD");
        var hud = Object.FindAnyObjectByType<HUD>(FindObjectsInactive.Include).transform;
        var menus = Object.FindAnyObjectByType<Menus>(FindObjectsInactive.Include).transform;
        Hud(hud); Scope(hud.GetComponent<HUD>()); Menu(menus);
        foreach (var t in Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include)) { t.font = _display; t.fontSize = 8.2f; t.characterSpacing = 6; EditorUtility.SetDirty(t); }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("[ART] UI dressed");
    }

    private static TMP_FontAsset DisplayFont()
    {
        string path = FontDir + "StationDisplay SDF.asset";
        var old = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (old) return old;
        var font = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "StationDisplay.ttf");
        var f = TMP_FontAsset.CreateFontAsset(font, 80, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
        f.name = "StationDisplay SDF";
        AssetDatabase.CreateAsset(f, path);
        string chars = new(Enumerable.Range(32, 95).Select(i => (char)i).Concat("–—×°…·’").ToArray());
        f.TryAddCharacters(chars, out string missing);
        f.atlasPopulationMode = AtlasPopulationMode.Static;
        f.atlasTexture.name = "StationDisplay Atlas"; f.material.name = "StationDisplay Material";
        AssetDatabase.AddObjectToAsset(f.atlasTexture, f); AssetDatabase.AddObjectToAsset(f.material, f);
        f.fallbackFontAssetTable = new() { AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontDir + "CourierPrime-Bold SDF.asset") };
        EditorUtility.SetDirty(f); AssetDatabase.SaveAssets();
        if (!string.IsNullOrEmpty(missing)) Debug.Log("[ART] font missing: " + missing);
        return f;
    }

    /// <summary>A soft dark shadow so HUD text reads over bright walls.</summary>
    private static Material Shadowed(TMP_FontAsset font, string name)
    {
        string path = FontDir + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(font.material) { name = name }; AssetDatabase.CreateAsset(m, path); }
        m.EnableKeyword("UNDERLAY_ON"); m.SetColor("_UnderlayColor", new Color(0, .01f, .02f, .85f)); m.SetFloat("_UnderlayOffsetX", .25f); m.SetFloat("_UnderlayOffsetY", -.25f); m.SetFloat("_UnderlayDilate", .35f); m.SetFloat("_UnderlaySoftness", .45f);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Sprite Sprite(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/Textures/{n}.png");
    private static TMP_Text Text(Transform root, string path) => root.Find(path).GetComponentInChildren<TMP_Text>(true);

    private static void Type(TMP_Text t, bool display, float size, float spacing = 0, bool hud = true)
    {
        t.font = display ? _display : _body; t.fontSharedMaterial = hud ? display ? _displayHud : _bodyHud : t.font.material; t.fontSize = size; t.characterSpacing = spacing;
        EditorUtility.SetDirty(t);
    }

    private static Image Image(Transform parent, string name, string sprite, Color color, bool behind = true)
    {
        var old = parent.Find(name); if (old) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject(name, typeof(RectTransform), typeof(Image)) { layer = parent.gameObject.layer };
        go.transform.SetParent(parent, false);
        if (behind) go.transform.SetAsFirstSibling();
        var i = go.GetComponent<Image>(); i.color = color; i.raycastTarget = false;
        if (sprite != null) { i.sprite = Sprite(sprite); if (i.sprite.border != Vector4.zero) { i.type = UnityEngine.UI.Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.4f; } }
        var le = go.AddComponent<LayoutElement>(); le.ignoreLayout = true;
        return i;
    }

    private static void Place(Graphic g, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
    { var r = g.rectTransform; r.anchorMin = min; r.anchorMax = max; r.offsetMin = offMin; r.offsetMax = offMax; }

    private static void Ticks(Transform bar, int count)
    {
        for (int i = 1; i < 20; i++) { var o = bar.Find("Tick" + i); if (o) Object.DestroyImmediate(o.gameObject); }
        for (int i = 1; i < count; i++) { var t = Image(bar, "Tick" + i, null, new Color(0, .01f, .02f, .75f), false); float x = i / (float)count; Place(t, new Vector2(x, 0), new Vector2(x, 1), new Vector2(-1.5f, 0), new Vector2(1.5f, 0)); }
    }

    private static void Hud(Transform h)
    {
        foreach (var (group, label, right) in new[] { ("Health", "Label", false), ("Ammo", "Weapon", true) })
        {
            var g = h.Find(group);
            var back = Image(g, "Back", "UI_Panel", Panel); Place(back, Vector2.zero, Vector2.one, new Vector2(-20, -18), new Vector2(20, 14));
            var line = Image(g, "Edge", null, new Color(Accent.r, Accent.g, Accent.b, .85f)); line.transform.SetSiblingIndex(1);
            Place(line, new Vector2(right ? 1 : 0, 0), new Vector2(right ? 1 : 0, 1), new Vector2(right ? 16 : -20, right ? 6 : -18), new Vector2(right ? 20 : -16, right ? 14 : -10));
            Type(Text(g, label), true, 22, 12); Text(g, label).color = UIKit.Dim;
            Type(Text(g, "Value"), true, 74, 2);
            var bar = g.Find("BarBg"); ((RectTransform)bar).sizeDelta = new Vector2(380, 12); Ticks(bar, 10);
        }
        Type(Text(h, "Health/Status"), true, 24, 8);
        ((RectTransform)h.Find("Health/Status")).anchoredPosition = new Vector2(0, 22);
        Type(Text(h, "Momentum"), true, 20, 10); Ticks(h.Find("Momentum/BarBg"), 6);
        var top = Image(h, "ObjectiveBack", "UI_FadeLeft", new Color(Panel.r, Panel.g, Panel.b, .8f));
        var tr = top.rectTransform; tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(0, 1); tr.anchoredPosition = new Vector2(28, -22); tr.sizeDelta = new Vector2(760, 96);
        var tl = Image(top.transform, "Edge", null, Accent); Place(tl, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(4, 0));
        Type(Text(h, "Timer"), true, 32, 4); Type(Text(h, "Objective"), true, 27, 5);
        Type(Text(h, "Hint"), false, 30); Type(Text(h, "Interact"), true, 32, 5); Type(Text(h, "Toast"), true, 50, 10);
        Type(Text(h, "BossBar"), true, 27, 10);
        var boss = h.Find("BossBar"); var bb = Image(boss, "Back", "UI_Panel", Panel); Place(bb, Vector2.zero, Vector2.one, new Vector2(-24, -16), new Vector2(24, 10)); Ticks(boss.Find("BarBg"), 12);
        Type(Text(h, "RoomTitle/Number"), true, 28, 24); Type(Text(h, "RoomTitle/Name"), true, 96, 8);
        Type(Text(h, "Death"), true, 120, 14);
        ((RectTransform)h.Find("RoomTitle")).anchoredPosition = new Vector2(0, -280);
        ((RectTransform)h.Find("Toast")).anchoredPosition = new Vector2(0, -215); // clear of the room title card
    }

    private static void Scope(HUD hud)
    {
        var old = hud.transform.Find("Scope"); if (old) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject("Scope", typeof(RectTransform), typeof(CanvasGroup)) { layer = hud.gameObject.layer };
        go.transform.SetParent(hud.transform, false); go.transform.SetAsFirstSibling();
        var r = (RectTransform)go.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        var tube = Image(go.transform, "Tube", "UI_Scope", Color.white); var t = tube.rectTransform; t.anchorMin = new Vector2(.5f, 0); t.anchorMax = new Vector2(.5f, 1); t.offsetMin = t.offsetMax = Vector2.zero;
        var fit = tube.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth; fit.aspectRatio = 1;
        foreach (int side in new[] { 0, 1 }) { var bar = Image(tube.transform, side == 0 ? "Left" : "Right", null, Color.black); Place(bar, new Vector2(side, 0), new Vector2(side, 1), new Vector2(side == 0 ? -3000 : -1, 0), new Vector2(side == 0 ? 1 : 3000, 0)); }
        var ret = Image(tube.transform, "Reticle", "UI_Reticle", new Color(1f, .62f, .25f, .95f), false); Place(ret, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var g = go.GetComponent<CanvasGroup>(); g.alpha = 0; g.blocksRaycasts = g.interactable = false;
        hud.scope = g; EditorUtility.SetDirty(hud);
    }

    private static void Menu(Transform m)
    {
        var credits = m.Find("Credits/Panel/Column/Body").GetComponentInChildren<TMP_Text>(true);
        credits.text = "Design & programming\n<color=#9fb0c0>Dave</color>\n\nStation, aliens and weapons\n<color=#9fb0c0>Original models, built in Blender</color>\n\nFonts\n<color=#9fb0c0>Courier Prime (SIL Open Font License)\nStation Display (original)</color>\n\nMade with Unity"; EditorUtility.SetDirty(credits);
        var main = m.Find("MainMenu"); var bg = main.GetComponent<Image>(); bg.sprite = Sprite("UI_FadeLeft"); bg.color = new Color(.012f, .025f, .04f, .94f);
        // The gradient fades to the right, so it is mirrored to melt into the scene on the left.
        bg.enabled = false; var fade = Image(main, "Fade", "UI_FadeLeft", bg.color); Place(fade, Vector2.zero, Vector2.one, new Vector2(-320, 0), Vector2.zero); fade.rectTransform.localScale = new Vector3(-1, 1, 1);
        Type(Text(main, "Column/Title"), true, 57, 0, false); Text(main, "Column/Title").textWrappingMode = TextWrappingModes.NoWrap; Type(Text(main, "Column/Tagline"), false, 23, 0, false); Type(Text(main, "Column/BestTime"), true, 24, 8, false);
        foreach (var name in new[] { "Options", "Credits", "Pause", "Victory" })
        {
            var p = m.Find(name + "/Panel"); var i = p.GetComponent<Image>(); i.sprite = Sprite("UI_Panel"); i.type = UnityEngine.UI.Image.Type.Sliced; i.pixelsPerUnitMultiplier = .7f; i.color = new Color(.02f, .038f, .06f, .95f);
            var o = Image(p, "Outline", "UI_PanelOutline", new Color(Accent.r, Accent.g, Accent.b, .55f)); o.pixelsPerUnitMultiplier = .7f; Place(o, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            m.Find(name).GetComponent<Image>().color = new Color(0, .01f, .02f, .7f);
            var title = Text(p, "Column/Title"); Type(title, true, name == "Victory" ? 62 : 54, 8, false);
        }
        foreach (var t in m.GetComponentsInChildren<TMP_Text>(true))
        {
            string owner = t.transform.parent.name;
            if (owner is "Label" or "Value") Type(t, true, 28, 4, false);
            else if (owner is "Stats") Type(t, true, 32, 4, false);
        }
        foreach (var b in m.GetComponentsInChildren<Button>(true))
        {
            var i = b.GetComponent<Image>(); i.sprite = Sprite("UI_Panel"); i.type = UnityEngine.UI.Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.8f;
            var c = b.colors; c.normalColor = new Color(.055f, .09f, .13f, .92f); c.highlightedColor = c.selectedColor = new Color(.05f, .36f, .50f, 1f); c.pressedColor = new Color(.20f, .75f, .95f, 1f); c.fadeDuration = .08f; b.colors = c;
            var label = b.GetComponentInChildren<TMP_Text>(true); Type(label, true, 32, 5, false);
            var bar = Image(b.transform, "Accent", null, Accent); Place(bar, Vector2.zero, new Vector2(0, 1), new Vector2(0, 0), new Vector2(5, -16)); bar.rectTransform.localScale = new Vector3(1, 0, 1);
            var fx = b.GetComponent<ButtonFx>(); if (!fx) fx = b.gameObject.AddComponent<ButtonFx>();
            fx.label = label.rectTransform; fx.accent = bar.rectTransform; EditorUtility.SetDirty(b);
        }
        foreach (var s in m.GetComponentsInChildren<Slider>(true))
        {
            var row = s.transform.parent.GetComponent<Image>(); row.sprite = Sprite("UI_Panel"); row.type = UnityEngine.UI.Image.Type.Sliced; row.pixelsPerUnitMultiplier = 1.8f; row.color = new Color(.055f, .09f, .13f, .92f);
            Ticks(s.transform.Find("Background"), 10);
        }
    }
}
