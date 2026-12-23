using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Puts the modelled art onto the gameplay prefabs. Scripts, colliders and references are left alone. Safe to re-run.</summary>
public static class PrefabDresser
{
    private const string Models = "Assets/Art/Models/";

    public static void Run()
    {
        ArtMaterials.Create();
        FxBuilder.Build();
        Edit("Level/Door", Door);
        Edit("Level/Switch", Switch);
        Edit("Level/ExplosiveBarrel", Barrel);
        Edit("Pickups/HealthPickup", g => Pickup(g, "Items/Pickup_Health", "PickupHealth"));
        Edit("Pickups/InfiniteAmmoPickup", g => Pickup(g, "Items/Pickup_Ammo", "PickupAmmo"));
        Edit("Pickups/InvincibilityPickup", g => Pickup(g, "Items/Pickup_Shield", "PickupShield"));
        Edit("Enemies/Portal", PortalArt);
        Edit("Enemies/MeleeAlien", g => { Alien(g, "Skitter", g.transform, false); g.GetComponent<Enemy>().runClipSpeed = 4.6f;
            // It leans well forward: keep the head over the hit capsule and out of the player's face (it strikes from 1.9 m).
            g.GetComponentInChildren<Animator>().transform.localPosition = new Vector3(0, 0, -.22f); g.GetComponent<UnityEngine.AI.NavMeshAgent>().stoppingDistance = 1.7f; });
        Edit("Enemies/GunAlien", Gunner);
        Edit("Enemies/AlienLeader", Leader);
        Edit("FX/Debris", g => g.GetComponent<MeshFilter>().sharedMesh = Mesh("Items/Shard_A"));
        Edit("FX/Tracer", g => g.GetComponent<LineRenderer>().sharedMaterial = ArtMaterials.Get("FX_Glow"));
        Edit("FX/Projectile", ProjectileArt);
        Edit("Player", PlayerArt);
        WireScene();
        Debug.Log("[ART] prefabs dressed");
    }

    private static void WireScene()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        var a = Object.FindAnyObjectByType<GameAssets>();
        a.impact = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/FX/Impact.prefab").GetComponent<FxParticles>();
        a.explosion = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/FX/ExplosionFx.prefab").GetComponent<FxParticles>();
        EditorUtility.SetDirty(a);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
    }

    private static void Edit(string path, System.Action<GameObject> edit)
    {
        string p = $"Assets/Prefabs/{path}.prefab";
        var root = PrefabUtility.LoadPrefabContents(p);
        try { edit(root); PrefabUtility.SaveAsPrefabAsset(root, p); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    public static Mesh Mesh(string name)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(Models + name + ".fbx");
        if (go == null) throw new System.Exception("missing model " + name);
        return go.GetComponentInChildren<MeshFilter>().sharedMesh;
    }

    /// <summary>Adds (or replaces) a visual child that ignores the parent's scale.</summary>
    public static GameObject Art(Transform parent, string name, Mesh mesh, string material, Vector3 pos = default, Quaternion? rot = null, Vector3? scale = null)
    {
        var old = parent.Find(name);
        if (old) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject(name) { layer = parent.gameObject.layer };
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot ?? Quaternion.identity;
        var ps = parent.lossyScale; var s = scale ?? Vector3.one;
        go.transform.localScale = new Vector3(s.x / ps.x, s.y / ps.y, s.z / ps.z);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = ArtMaterials.Get(material);
        r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.BlendProbes;
        return go;
    }

    private static void Off(Transform t) { if (t && t.TryGetComponent<MeshRenderer>(out var r)) r.enabled = false; }

    private static void Door(GameObject g)
    {
        var panel = g.transform.Find("Panel");
        Off(panel);
        foreach (Transform t in panel) if (t.name == "Stripe") Off(t);
        Art(panel, "Art", Mesh("Kit/Door_Panel"), "Door");
    }

    private static void Switch(GameObject g)
    {
        var plate = g.transform.Find("Plate"); Off(plate);
        Art(plate, "Art", Mesh("Kit/Switch_Panel"), "Item");
        g.transform.Find("Button").GetComponent<MeshFilter>().sharedMesh = Mesh("Kit/Switch_Button");
    }

    private static void Barrel(GameObject g)
    {
        Off(g.transform); Off(g.transform.Find("Band"));
        Art(g.transform, "Art", Mesh("Kit/Barrel"), "Explosive");
    }

    private static void Pickup(GameObject g, string mesh, string material)
    {
        var visual = g.transform.Find("Visual");
        foreach (Transform t in visual.Cast<Transform>().ToList()) if (t.name != "Art") Off(t);
        Art(visual, "Art", Mesh(mesh), material);
        FxBuilder.Attach(g.transform, "Motes", ArtMaterials.Rooms[material].glow, new Vector3(0, .1f, 0));
    }

    /// <summary>Swaps the old body for a rigged creature, driven by a controller built from its clips.</summary>
    private static GameObject Alien(GameObject g, string name, Transform parent, bool additiveAttack)
    {
        string path = Models + "Characters/" + name + ".fbx";
        var enemy = g.GetComponent<Enemy>();
        foreach (Transform t in parent.Cast<Transform>().ToList())
            if (t.name is "Art" or "Model" or "Torso" or "Head" or "Visor" or "Eye" or "Gun" or "GunCell" or "Railgun" or "RailCoils") Object.DestroyImmediate(t.gameObject);
        var art = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
        art.name = "Art"; art.transform.localPosition = Vector3.zero; Layers.SetRecursive(art, g.layer);
        var smr = art.GetComponentInChildren<SkinnedMeshRenderer>();
        smr.sharedMaterial = ArtMaterials.Get(name); smr.quality = SkinQuality.Bone4; smr.updateWhenOffscreen = false;
        var anim = art.GetComponent<Animator>(); if (!anim) anim = art.AddComponent<Animator>();
        anim.runtimeAnimatorController = Controller(name, path, additiveAttack); anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        enemy.animator = anim; enemy.flashRenderers = new Renderer[] { smr };
        if (!enemy.body || enemy.body.name == "Model") enemy.body = art.transform;
        var d = g.GetComponent<EnemyDissolve>(); if (!d) d = g.AddComponent<EnemyDissolve>();
        d.enemy = enemy; d.renderers = enemy.flashRenderers;
        return art;
    }

    private static Transform Bone(GameObject art, string name) => art.GetComponentsInChildren<Transform>().First(t => t.name == name);

    private static UnityEditor.Animations.AnimatorController Controller(string name, string path, bool additiveAttack)
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);
        string file = Models + "Characters/" + name + ".controller";
        AssetDatabase.DeleteAsset(file);
        var c = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(file);
        foreach (var b in new[] { "Moving", "Running", "Charging" }) c.AddParameter(b, AnimatorControllerParameterType.Bool);
        foreach (var t in new[] { "Attack", "Stomp", "Death" }) c.AddParameter(t, AnimatorControllerParameterType.Trigger);
        c.AddParameter(new AnimatorControllerParameter { name = "Pace", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        var sm = c.layers[0].stateMachine;
        UnityEditor.Animations.AnimatorState State(string n, bool paced = false)
        {
            var s = sm.AddState(n); s.motion = clips[n]; s.writeDefaultValues = true;
            if (paced) { s.speedParameterActive = true; s.speedParameter = "Pace"; }
            return s;
        }
        var idle = State("Idle"); var walk = State("Walk", true); var run = State("Run", true); var charge = State("Charge"); var stomp = State("Stomp"); var death = State("Death");
        sm.defaultState = idle;
        void Link(UnityEditor.Animations.AnimatorState from, UnityEditor.Animations.AnimatorState to, float blend, params (string p, bool v)[] when)
        {
            var t = from.AddTransition(to); t.hasExitTime = false; t.duration = blend; t.hasFixedDuration = true;
            foreach (var (p, v) in when) t.AddCondition(v ? UnityEditor.Animations.AnimatorConditionMode.If : UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, p);
        }
        void Any(UnityEditor.Animations.AnimatorState to, float blend, string trigger)
        { var t = sm.AddAnyStateTransition(to); t.hasExitTime = false; t.duration = blend; t.hasFixedDuration = true; t.canTransitionToSelf = false; t.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, trigger); }
        void Done(UnityEditor.Animations.AnimatorState from, float blend) { var t = from.AddTransition(idle); t.hasExitTime = true; t.exitTime = 1f - blend / from.motion.averageDuration; t.duration = blend; t.hasFixedDuration = true; }
        Link(idle, run, .1f, ("Running", true)); Link(idle, walk, .2f, ("Moving", true), ("Running", false));
        Link(run, idle, .12f, ("Moving", false)); Link(walk, idle, .2f, ("Moving", false)); Link(walk, run, .15f, ("Running", true));
        foreach (var s in new[] { idle, walk, run }) Link(s, charge, .35f, ("Charging", true));
        Link(charge, idle, .25f, ("Charging", false));
        Any(stomp, .08f, "Stomp"); Done(stomp, .15f); Any(death, .06f, "Death");
        if (additiveAttack)
        {
            // Recoil plays on top of whatever the legs are doing.
            var kick = Object.Instantiate(clips["Attack"]); kick.name = "Recoil";
            var set = AnimationUtility.GetAnimationClipSettings(kick); set.hasAdditiveReferencePose = true; set.additiveReferencePoseClip = clips["Attack"]; set.additiveReferencePoseTime = 0; AnimationUtility.SetAnimationClipSettings(kick, set);
            AssetDatabase.AddObjectToAsset(kick, c);
            c.AddLayer("Recoil"); var layers = c.layers; layers[1].defaultWeight = 1f; layers[1].blendingMode = UnityEditor.Animations.AnimatorLayerBlendingMode.Additive; c.layers = layers;
            var m2 = c.layers[1].stateMachine; var none = m2.AddState("None"); var k = m2.AddState("Recoil"); k.motion = kick; m2.defaultState = none;
            var t = m2.AddAnyStateTransition(k); t.hasExitTime = false; t.duration = .02f; t.canTransitionToSelf = true; t.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Attack");
            var back = k.AddTransition(none); back.hasExitTime = true; back.exitTime = .95f; back.duration = .02f;
        }
        else { var attack = State("Attack"); Any(attack, .06f, "Attack"); Done(attack, .15f); }
        EditorUtility.SetDirty(c); AssetDatabase.SaveAssets();
        return c;
    }

    private static void Gunner(GameObject g)
    {
        var e = g.GetComponent<GunEnemy>(); var body = g.transform.Find("Body");
        if (e.muzzle) e.muzzle.SetParent(body, false);
        var old = g.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "MuzzleGlow"); if (old) Object.DestroyImmediate(old.gameObject);
        var art = Alien(g, "Trooper", body, true); e.walkClipSpeed = 1.7f;
        e.muzzle.position = g.transform.position + new Vector3(.20f, 1.225f, 1.02f);
        e.muzzle.SetParent(Bone(art, "Gun"), true);
        e.gunGlow = FxBuilder.Glow(e.muzzle, "MuzzleGlow", .55f, new Color(1f, .6f, .35f, .7f));
    }

    private static void Leader(GameObject g)
    {
        var e = g.GetComponent<BossEnemy>(); var body = g.transform.Find("Body");
        e.muzzle.SetParent(body, false);
        var art = Alien(g, "Overlord", body, false); e.walkClipSpeed = 1.7f;
        e.muzzle.position = g.transform.position + new Vector3(1.5f, 2.9f, 2.78f);
        e.muzzle.SetParent(Bone(art, "ForearmR"), true);
        e.laser.sharedMaterial = ArtMaterials.Make("FX_Laser", "Station/FxAdditive", m => { m.SetTexture("_BaseMap", ArtMaterials.Load<Texture>("Assets/Art/Textures/FX_Spark.png")); m.SetColor("_BaseColor", new Color(6f, .9f, .25f)); m.SetFloat("_Dst", 1); m.SetTextureScale("_BaseMap", new Vector2(0, 1)); m.SetTextureOffset("_BaseMap", new Vector2(.5f, 0)); });
        foreach (var orb in e.shieldOrbs)
        {
            orb.GetComponent<MeshFilter>().sharedMesh = Mesh("Items/Shard_A"); orb.localScale = Vector3.one * .55f;
            orb.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/M_Shield.mat");
            FxBuilder.Glow(orb, "Glow", 1.5f, new Color(.25f, 1.6f, 2.8f));
        }
        var bubble = Art(g.transform, "ShieldBubble", Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx"), "Shield", new Vector3(0, 2.6f, .2f), null, new Vector3(6.4f, 6.4f, 6.4f));
        bubble.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; bubble.SetActive(false);
        e.shieldBubble = bubble;
    }

    private static void PortalArt(GameObject g)
    {
        var ring = g.transform.Find("Ring"); Off(ring); Off(g.transform.Find("Core"));
        var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        Art(g.transform, "Disc", quad, "Portal", scale: Vector3.one * .98f);
        ring.localScale = Vector3.one;
        Art(ring, "Frame", Mesh("Kit/Reactor_Ring"), "PortalFrame", scale: Vector3.one * .104f);
        FxBuilder.Attach(g.transform, "Swirl", new Color(2.2f, .5f, 3.6f), Vector3.zero);
    }

    private static void ProjectileArt(GameObject g)
    {
        var p = g.GetComponent<Projectile>();
        p.trail.sharedMaterial = ArtMaterials.Get("FX_Glow");
        p.trail.time = 0.12f;
        p.body.sharedMaterial = ArtMaterials.Get("PlasmaBolt");
        p.halo = FxBuilder.Glow(g.transform, "Halo", 2.7f);
    }

    private static void PlayerArt(GameObject g)
    {
        var w = g.GetComponent<PlayerWeapons>();
        Gun(w.models[0].transform, "Weapons/Rifle", "Weapon", "Weapons/Hand_Left_Rifle", w.muzzles[0], .425f, w.flashes[0].transform, new Color(.9f, 3.4f, 4.5f), .34f);
        Gun(w.models[1].transform, "Weapons/Sniper", "WeaponRail", "Weapons/Hand_Left_Sniper", w.muzzles[1], .615f, w.flashes[1].transform, new Color(5f, 2.4f, .7f), .55f);
        var motes = FxBuilder.Attach(g.transform, "Dust", new Color(.8f, .9f, 1f), new Vector3(0, 1.5f, 0));
        foreach (var r in w.viewRoot.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void Gun(Transform model, string mesh, string material, string leftHand, Transform muzzle, float muzzleZ, Transform flash, Color flashColor, float flashSize)
    {
        foreach (Transform t in model.Cast<Transform>().ToList()) if (t != muzzle && t.name is not ("Art" or "Hands")) Object.DestroyImmediate(t.gameObject);
        Art(model, "Art", Mesh(mesh), material);
        var hands = model.Find("Hands");
        if (hands) Object.DestroyImmediate(hands.gameObject);
        hands = new GameObject("Hands").transform; hands.SetParent(model, false);
        Art(hands, "Right", Mesh("Weapons/Hand_Right"), "Glove"); Art(hands, "Left", Mesh(leftHand), "Glove");
        muzzle.localPosition = new Vector3(0, .01f, muzzleZ);
        // Muzzle flash: one sprite facing the player plus two along the barrel.
        flash.localScale = Vector3.one; Off(flash);
        var mat = ArtMaterials.Make("FX_Muzzle_" + material, "Station/FxAdditive", m => { m.SetTexture("_BaseMap", ArtMaterials.Load<Texture>("Assets/Art/Textures/FX_Flash.png")); m.SetFloat("_NearFade", 0); m.SetColor("_BaseColor", flashColor); m.SetFloat("_Dst", 1); });
        var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        Art(flash, "Face", quad, "FX_Muzzle_" + material, scale: Vector3.one * flashSize);
        Art(flash, "SideA", quad, "FX_Muzzle_" + material, new Vector3(0, 0, flashSize * .35f), Quaternion.Euler(0, 90, 0), new Vector3(flashSize * 1.6f, flashSize * .55f, 1));
        Art(flash, "SideB", quad, "FX_Muzzle_" + material, new Vector3(0, 0, flashSize * .35f), Quaternion.Euler(90, 90, 0), new Vector3(flashSize * 1.6f, flashSize * .55f, 1));
    }
}
