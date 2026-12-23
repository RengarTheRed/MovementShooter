using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>The "Station" menu: rebuilds the art over the greybox. See "Art pipeline" in the README.</summary>
public static class StationMenu
{
    // Every tool opens and saves Game.unity, so unsaved changes are offered for saving first.
    private static bool Ready() => EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

    [MenuItem("Station/Dress Prefabs")]
    private static void Prefabs() { if (Ready()) PrefabDresser.Run(); }

    [MenuItem("Station/Dress Level")]
    private static void Level() { if (Ready()) { StationDresser.Run(); StationAmbience.Run(); } }

    [MenuItem("Station/Bake Lighting")]
    private static void Lighting() { if (Ready()) StationLighting.Run(); }

    [MenuItem("Station/Skin UI")]
    private static void Interface() { if (Ready()) UIDresser.Run(); }

    [MenuItem("Station/Rebuild Everything")]
    private static void Everything()
    {
        if (!Ready() || !EditorUtility.DisplayDialog("Rebuild everything?", "This rebuilds all generated art on the prefabs, level and UI, then bakes the lighting. It takes a few minutes, and hand edits inside the Art objects are lost.", "Rebuild", "Cancel")) return;
        PrefabDresser.Run(); StationDresser.Run(); StationAmbience.Run(); UIDresser.Run(); StationLighting.Run();
    }
}
