using UnityEngine;

/// <summary>Shared UI colours and formatting.</summary>
public static class UIKit
{
    public static readonly Color PanelColor = new(0.04f, 0.06f, 0.09f, 0.88f);
    public static readonly Color ButtonColor = new(0.08f, 0.11f, 0.15f, 0.92f);
    public static readonly Color ButtonHover = new(0.12f, 0.42f, 0.55f, 1f);
    public static readonly Color TextColor = new(0.88f, 0.94f, 1f);
    public static readonly Color Dim = new(0.6f, 0.68f, 0.75f);

    public static string FormatTime(float seconds)
    {
        int m = Mathf.FloorToInt(seconds / 60f);
        float s = seconds - m * 60f;
        return $"{m:00}:{s:00.00}";
    }
}
