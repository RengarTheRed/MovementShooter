using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Main menu, options, credits, pause and victory screens. The panels live under the Menus canvas
/// in the scene; buttons and sliders call the public methods below.
/// </summary>
public class Menus : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainPanel;
    public GameObject optionsPanel;
    public GameObject creditsPanel;
    public GameObject pausePanel;
    public GameObject victoryPanel;

    [Header("Main menu")]
    public TextMeshProUGUI bestTimeText;
    [Tooltip("Hidden in web builds (a browser tab can't quit).")]
    public GameObject quitButton;

    [Header("Options")]
    public Slider sensitivitySlider;
    public TextMeshProUGUI sensitivityValue;
    public Slider fovSlider;
    public TextMeshProUGUI fovValue;
    public Slider volumeSlider;
    public TextMeshProUGUI volumeValue;
    public TextMeshProUGUI difficultyLabel;
    public TextMeshProUGUI invertLabel;
    public TextMeshProUGUI fullscreenLabel;

    [Header("Victory")]
    public TextMeshProUGUI victoryStats;

    private GameObject _optionsReturn;

    public bool OptionsOpen => optionsPanel.activeSelf;
    public bool CreditsOpen => creditsPanel.activeSelf;

    private void Awake()
    {
        float best = GameSettings.BestTime;
        bestTimeText.text = best > 0f ? $"Best time  {UIKit.FormatTime(best)}" : "";
        if (quitButton && Application.platform == RuntimePlatform.WebGLPlayer) quitButton.SetActive(false);
        SyncOptions();
        HideAll();
    }

    // ---- button / slider handlers (hooked up in the inspector) --------------------------------

    public void OnStartGame() { Click(); GameManager.Instance.StartGame(); }
    public void OnOpenOptions() { Click(); OpenOptions(mainPanel); }
    public void OnOpenOptionsFromPause() { Click(); OpenOptions(pausePanel); }
    public void OnOpenCredits() { Click(); Show(creditsPanel); }
    public void OnBackToMain() { Click(); Show(mainPanel); }
    public void OnQuit() { Click(); GameManager.Instance.QuitGame(); }
    public void OnResume() { Click(); GameManager.Instance.Resume(); }
    public void OnRestartCheckpoint() { Click(); GameManager.Instance.RestartCheckpoint(); }
    public void OnQuitToMenu() { Click(); GameManager.Instance.QuitToMenu(); }
    public void OnPlayAgain() { Click(); GameManager.Instance.PlayAgain(); }
    public void OnCloseOptions() { Click(); CloseOptions(); }

    public void OnCycleDifficulty()
    {
        Click();
        GameSettings.Difficulty = (Difficulty)(((int)GameSettings.Difficulty + 1) % 3);
        RefreshOptionLabels();
    }

    public void OnToggleInvertY()
    {
        Click();
        GameSettings.InvertY = !GameSettings.InvertY;
        RefreshOptionLabels();
    }

    public void OnToggleFullscreen()
    {
        Click();
        GameSettings.Fullscreen = !GameSettings.Fullscreen;
        Screen.fullScreen = GameSettings.Fullscreen;
        RefreshOptionLabels();
    }

    public void OnSensitivityChanged(float v)
    {
        GameSettings.Sensitivity = v;
        sensitivityValue.text = v.ToString("0.00");
    }

    public void OnFovChanged(float v)
    {
        GameSettings.FieldOfView = Mathf.Round(v);
        fovValue.text = Mathf.Round(v).ToString("0");
    }

    public void OnVolumeChanged(float v)
    {
        GameSettings.Volume = v;
        AudioListener.volume = v;
        volumeValue.text = Mathf.RoundToInt(v * 100) + "%";
    }

    // ---- navigation -------------------------------------------------------------------------

    public void HideAll()
    {
        foreach (var p in new[] { mainPanel, optionsPanel, creditsPanel, pausePanel, victoryPanel }) p.SetActive(false);
        EventSystem.current?.SetSelectedGameObject(null);
    }

    private void Show(GameObject panel)
    {
        HideAll();
        panel.SetActive(true);
        var first = panel.GetComponentInChildren<Selectable>();
        if (first != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    public void ShowMain() => Show(mainPanel);
    public void ShowPause() => Show(pausePanel);

    public void ShowVictory(float time, float best, bool newBest, int kills, int deaths)
    {
        victoryStats.text =
            $"Time   {UIKit.FormatTime(time)}{(newBest ? "  <color=#5f5>NEW BEST</color>" : "")}\n" +
            $"Best   {UIKit.FormatTime(best)}\n" +
            $"Kills  {kills}\n" +
            $"Deaths {deaths}";
        Show(victoryPanel);
    }

    private void OpenOptions(GameObject returnTo)
    {
        _optionsReturn = returnTo;
        SyncOptions();
        Show(optionsPanel);
    }

    public void CloseOptions()
    {
        GameSettings.Save();
        Show(_optionsReturn != null ? _optionsReturn : mainPanel);
    }

    /// <summary>Escape / Start while a sub-menu is open goes back one level.</summary>
    public bool Back()
    {
        if (OptionsOpen) { CloseOptions(); return true; }
        if (CreditsOpen) { Show(mainPanel); return true; }
        return false;
    }

    private void SyncOptions()
    {
        if (Application.platform == RuntimePlatform.WebGLPlayer) GameSettings.Fullscreen = Screen.fullScreen;
        sensitivitySlider.SetValueWithoutNotify(GameSettings.Sensitivity);
        fovSlider.SetValueWithoutNotify(GameSettings.FieldOfView);
        volumeSlider.SetValueWithoutNotify(GameSettings.Volume);
        sensitivityValue.text = GameSettings.Sensitivity.ToString("0.00");
        fovValue.text = GameSettings.FieldOfView.ToString("0");
        volumeValue.text = Mathf.RoundToInt(GameSettings.Volume * 100) + "%";
        RefreshOptionLabels();
    }

    private void RefreshOptionLabels()
    {
        difficultyLabel.text = $"Difficulty: {GameSettings.Difficulty}";
        invertLabel.text = $"Invert Y: {(GameSettings.InvertY ? "On" : "Off")}";
        fullscreenLabel.text = $"Fullscreen: {(GameSettings.Fullscreen ? "On" : "Off")}";
    }

    private static void Click() => Sfx.UI(Sfx.Click, 0.6f);
}
