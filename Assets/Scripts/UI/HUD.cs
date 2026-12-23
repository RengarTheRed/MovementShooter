using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Doom-style minimal HUD: health bottom-left, ammo bottom-right, crosshair, momentum meter,
/// objective + hints, toasts, boss bar, damage / low-health vignette, death overlay.
/// Health and ammo fade back when you're out of combat and topped up.
/// </summary>
public class HUD : MonoBehaviour
{
    public static HUD Instance { get; private set; }

    [Header("Groups")]
    public Canvas canvas;
    public CanvasGroup healthGroup;
    public CanvasGroup ammoGroup;
    public RectTransform bossBar;

    [Header("Text")]
    public TextMeshProUGUI hpText;
    public TextMeshProUGUI statusText;
    public TextMeshProUGUI weaponText;
    public TextMeshProUGUI ammoText;
    public TextMeshProUGUI speedText;
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI objectiveText;
    public TextMeshProUGUI hintText;
    public TextMeshProUGUI toastText;
    public TextMeshProUGUI interactText;
    public TextMeshProUGUI bossName;
    public TextMeshProUGUI deathText;
    [Tooltip("Big room name shown when entering a room.")]
    public TextMeshProUGUI roomTitle;
    public TextMeshProUGUI roomNumber;

    [Header("Images")]
    public Image hpFill;
    public Image ammoFill;
    public Image speedFill;
    public Image bossFill;
    public Image vignette;
    public Image deathOverlay;
    [Tooltip("Full-screen black, used to fade respawns.")]
    public Image fadeOverlay;
    public RectTransform titleLine;
    public Image[] crosshair;
    public Image[] hitMarker;
    [Tooltip("Sniper scope overlay.")]
    public CanvasGroup scope;

    private float _hintTimer, _toastTimer, _hitTimer, _damageTimer, _titleTimer, _fade, _killTimer;
    private BossEnemy _boss;
    private bool _deathShown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;

    // ---- static API used by gameplay code (safe to call when no HUD exists) ----------------
    public static void Hint(string text, float seconds = 6f)
    {
        if (!Instance) return;
        Instance.hintText.text = text;
        Instance._hintTimer = seconds;
    }

    public static void Toast(string text, float seconds = 2f)
    {
        if (!Instance) return;
        Instance.toastText.text = text;
        Instance._toastTimer = seconds;
    }

    public static void SetObjective(string text)
    {
        if (!Instance) return;
        Instance.objectiveText.text = string.IsNullOrEmpty(text) ? "" : "> " + text;
    }

    public static void HitMarker()
    {
        if (!Instance) return;
        Instance._hitTimer = 0.12f;
        Sfx.UI(Sfx.Hit, 0.35f, 0.15f);
    }

    /// <summary>Bigger, longer marker + a distinct sound when your hit kills.</summary>
    public static void KillMarker()
    {
        if (!Instance) return;
        Instance._killTimer = 0.25f;
        Instance._hitTimer = 0.25f;
        Sfx.UI(Sfx.Kill, 0.55f, 0.05f);
    }

    public static void RoomTitle(string name, int number)
    {
        if (!Instance || string.IsNullOrEmpty(name)) return;
        Instance.roomTitle.text = name.ToUpperInvariant();
        Instance.roomNumber.text = number > 0 ? $"SECTOR {number:00}" : "";
        Instance._titleTimer = 3.2f;
        Sfx.UI(Sfx.Room, 0.5f, 0f);
    }

    /// <summary>Snaps to black and fades back in (respawns, falling out of the level).</summary>
    public static void Fade(float seconds)
    {
        if (!Instance) return;
        Instance._fade = Mathf.Max(Instance._fade, 1f);
        Instance._fadeSpeed = 1f / Mathf.Max(0.05f, seconds);
    }

    private float _fadeSpeed = 2f;

    public static void DamageFlash(Vector3 direction)
    {
        if (!Instance) return;
        Instance._damageTimer = 0.35f;
    }

    public static void ShowBoss(BossEnemy boss)
    {
        if (!Instance) return;
        Instance._boss = boss;
        Instance.bossBar.gameObject.SetActive(boss != null);
    }

    public static void ShowDeath(bool show)
    {
        if (!Instance) return;
        Instance._deathShown = show;
    }

    public static void SetVisible(bool visible)
    {
        if (!Instance) return;
        Instance.canvas.enabled = visible;
    }

    // ---------------------------------------------------------------------------------------

    private void Awake()
    {
        Instance = this;
        hintText.alpha = 0f;
        toastText.alpha = 0f;
        objectiveText.text = "";
        foreach (var img in hitMarker) img.color = Color.clear;
        bossBar.gameObject.SetActive(false);
        roomTitle.alpha = 0f;
        roomNumber.alpha = 0f;
        if (titleLine) titleLine.localScale = new Vector3(0f, 1f, 1f);
        fadeOverlay.color = Color.clear;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.Player == null) return;
        var p = gm.Player;
        float dt = Time.unscaledDeltaTime;

        // Health.
        float hp01 = p.Health / p.maxHealth;
        hpText.text = Mathf.CeilToInt(p.Health).ToString();
        hpFill.fillAmount = hp01;
        hpFill.color = hp01 < 0.35f ? Mats.Hazard : Mats.Unlocked;
        statusText.text = p.InvincibleTime > 0f ? $"INVINCIBLE {p.InvincibleTime:0.0}" :
            p.Weapons.InfiniteAmmo ? $"INFINITE AMMO {p.Weapons.InfiniteAmmoTime:0.0}" : "";

        // Ammo.
        var w = p.Weapons;
        weaponText.text = w.IsThrown ? "THROWN" : w.CurrentDef.name;
        ammoText.text = w.InfiniteAmmo ? "INF" : Mathf.FloorToInt(w.Ammo[w.Current]).ToString();
        ammoFill.fillAmount = w.Ammo[w.Current] / w.CurrentDef.maxAmmo;
        ammoText.color = !w.InfiniteAmmo && w.Ammo[w.Current] < 1f ? Mats.Hazard : UIKit.TextColor;

        // Momentum.
        float m = p.Movement.Momentum01;
        speedFill.fillAmount = Mathf.Clamp01(p.Movement.HorizontalSpeed / 17f);
        speedFill.color = Color.Lerp(UIKit.Dim, Mats.Interact, m);
        speedText.text = m > 0.05f ? $"MOMENTUM  -{Mathf.RoundToInt(m * 40)}% DMG" : $"{p.Movement.HorizontalSpeed:0} m/s";

        // Fade health/ammo when not needed.
        bool combat = gm.InCombat;
        float hpAlpha = combat || hp01 < 0.999f || p.InvincibleTime > 0f ? 1f : 0.35f;
        float ammoAlpha = combat || w.Ammo[w.Current] < w.CurrentDef.maxAmmo - 0.01f || w.InfiniteAmmo ? 1f : 0.35f;
        healthGroup.alpha = Mathf.MoveTowards(healthGroup.alpha, hpAlpha, dt * 2f);
        ammoGroup.alpha = Mathf.MoveTowards(ammoGroup.alpha, ammoAlpha, dt * 2f);

        // Crosshair + hitmarker.
        bool zoom = w.Zoomed;
        foreach (var img in crosshair) img.color = new Color(1f, 1f, 1f, scope && w.Scoped ? 0f : zoom ? 0.35f : 0.9f);
        if (scope) scope.alpha = w.Scoped ? Mathf.MoveTowards(scope.alpha, 1f, dt * 14f) : 0f;
        _hitTimer -= dt;
        _killTimer -= dt;
        bool kill = _killTimer > 0f;
        float spread = kill ? 1f + (0.25f - _killTimer) * 2f : 1f;
        foreach (var img in hitMarker)
        {
            img.color = _hitTimer > 0f ? (kill ? new Color(1f, 0.15f, 0.1f, 1f) : new Color(1f, 1f, 1f, 0.95f)) : Color.clear;
            img.rectTransform.localScale = Vector3.one * (kill ? 1.5f * spread : 1f);
        }

        // Interact.
        interactText.text = p.Focused != null ? $"[{InteractKey()}] Use {p.Focused.InteractName}" : "";

        timerText.text = UIKit.FormatTime(gm.RunTime);

        // Hint / toast fades.
        _hintTimer -= dt;
        hintText.alpha = Mathf.Clamp01(_hintTimer * 2f);
        _toastTimer -= dt;
        toastText.alpha = Mathf.Clamp01(_toastTimer * 3f);

        // Vignette: hit flash + pulsing at low health.
        _damageTimer -= dt;
        float low = hp01 < 0.35f && !p.Dead ? (0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f)) * (1f - hp01 / 0.35f) : 0f;
        float flash = Mathf.Clamp01(_damageTimer / 0.35f) * 0.7f;
        vignette.color = new Color(0.8f, 0f, 0f, Mathf.Max(low, flash));

        // Boss.
        if (_boss != null)
        {
            bossFill.fillAmount = _boss.Health / _boss.maxHealth;
            bossFill.color = _boss.Shielded ? Mats.Accent : Mats.Hazard;
            bossName.text = _boss.Shielded ? "ALIEN LEADER  -  SHIELDED: KILL THE MINIONS" : "ALIEN LEADER";
        }

        // Room title card: slides in, holds, fades.
        _titleTimer -= dt;
        float titleAlpha = Mathf.Clamp01(_titleTimer / 0.6f) * Mathf.Clamp01((3.2f - _titleTimer) / 0.25f);
        roomTitle.alpha = titleAlpha;
        roomNumber.alpha = titleAlpha * 0.8f;
        roomTitle.characterSpacing = Mathf.Lerp(30f, 8f, Mathf.Clamp01((3.2f - _titleTimer) / 0.8f));
        if (titleLine) titleLine.localScale = new Vector3(Mathf.Clamp01((3.2f - _titleTimer) / 0.5f) * titleAlpha, 1f, 1f);

        // Respawn fade.
        _fade = Mathf.MoveTowards(_fade, 0f, dt * _fadeSpeed);
        fadeOverlay.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, _fade));

        // Death overlay.
        float target = _deathShown ? 1f : 0f;
        float a = Mathf.MoveTowards(deathOverlay.color.a / 0.6f, target, dt * 2f);
        deathOverlay.color = new Color(0.25f, 0f, 0f, a * 0.6f);
        deathText.color = new Color(1f, 0.3f, 0.25f, a);
    }

    private static string InteractKey() => GameInput.UsingGamepad ? "X" : "E";
}
