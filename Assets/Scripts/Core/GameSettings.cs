using UnityEngine;

public enum Difficulty { Easy, Normal, Hard }

/// <summary>Player options, persisted in PlayerPrefs.</summary>
public static class GameSettings
{
    public static float Sensitivity = 1f;      // multiplier, 0.1 - 3
    public static float FieldOfView = 85f;     // 60 - 110
    public static float Volume = 0.8f;         // 0 - 1
    public static bool InvertY;
    public static bool Fullscreen = true;
    public static Difficulty Difficulty = Difficulty.Normal;

    /// <summary>Multiplier applied to damage the player receives.</summary>
    public static float DamageTakenMultiplier => Difficulty switch
    {
        Difficulty.Easy => 0.5f,
        Difficulty.Hard => 1.5f,
        _ => 1f
    };

    public static void Load()
    {
        Sensitivity = PlayerPrefs.GetFloat("opt.sensitivity", 1f);
        FieldOfView = PlayerPrefs.GetFloat("opt.fov", 85f);
        Volume = PlayerPrefs.GetFloat("opt.volume", 0.8f);
        InvertY = PlayerPrefs.GetInt("opt.invertY", 0) == 1;
        Fullscreen = PlayerPrefs.GetInt("opt.fullscreen", 1) == 1;
        Difficulty = (Difficulty)PlayerPrefs.GetInt("opt.difficulty", (int)Difficulty.Normal);
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat("opt.sensitivity", Sensitivity);
        PlayerPrefs.SetFloat("opt.fov", FieldOfView);
        PlayerPrefs.SetFloat("opt.volume", Volume);
        PlayerPrefs.SetInt("opt.invertY", InvertY ? 1 : 0);
        PlayerPrefs.SetInt("opt.fullscreen", Fullscreen ? 1 : 0);
        PlayerPrefs.SetInt("opt.difficulty", (int)Difficulty);
        PlayerPrefs.Save();
    }

    public static void Apply()
    {
        AudioListener.volume = Volume;
        // Browsers only allow fullscreen from a click, so the web build toggles it from the options menu.
        if (!Application.isEditor && Application.platform != RuntimePlatform.WebGLPlayer) Screen.fullScreen = Fullscreen;
    }

    public static float BestTime
    {
        get => PlayerPrefs.GetFloat("stats.bestTime", 0f);
        set { PlayerPrefs.SetFloat("stats.bestTime", value); PlayerPrefs.Save(); }
    }
}
