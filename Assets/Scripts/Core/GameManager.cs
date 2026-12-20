using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>Game flow: main menu -> playing <-> paused, death/respawn, victory.</summary>
[DefaultExecutionOrder(-1000)]
public class GameManager : MonoBehaviour
{
    [Tooltip("Assets/Input/GameControls (uses its Gameplay map).")]
    public InputActionAsset inputActions;
    public Station station;
    public Player player;
    public Menus menus;
    public MenuCamera menuCamera;

    public enum State { Menu, Playing, Paused, Dead, Victory }

    public static GameManager Instance { get; private set; }

    public State Current { get; private set; }
    public Station Station => station;
    public Player Player => player;
    public float RunTime { get; private set; }
    public int Kills { get; set; }
    public int Deaths { get; private set; }

    /// <summary>True while a combat or boss room is in progress (HUD uses this to fade).</summary>
    public bool InCombat
    {
        get
        {
            foreach (var r in station.rooms)
                if (r.IsActive && (r is CombatRoom || r is BossRoom)) return true;
            return false;
        }
    }

    private Checkpoint _checkpoint;

    private static bool _skipMenuOnLoad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        _skipMenuOnLoad = false;
    }

    private void Awake()
    {
        Instance = this;
        Application.targetFrameRate = -1;
        Time.timeScale = 1f;
        GameSettings.Load();
        GameSettings.Apply();
        GameInput.Init(inputActions);
    }

    private void Start()
    {
        _checkpoint = station.checkpoints.Count > 0 ? station.checkpoints[0] : null;

        if (_skipMenuOnLoad)
        {
            _skipMenuOnLoad = false;
            StartGame();
        }
        else ShowMainMenu();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Current == State.Playing) RunTime += Time.deltaTime;

        if (GameInput.Pause.WasPressedThisFrame())
        {
            switch (Current)
            {
                case State.Playing: Pause(); break;
                case State.Paused:
                    if (!menus.Back()) Resume();
                    break;
                case State.Menu: menus.Back(); break;
            }
        }

        // Clicking back into the game view re-locks the cursor (e.g. after alt-tab in the editor).
        if (Current == State.Playing && Cursor.lockState != CursorLockMode.Locked &&
            GameInput.Fire.WasPressedThisFrame())
            LockCursor(true);

#if UNITY_WEBGL && !UNITY_EDITOR
        // In a browser, Esc / tabbing away releases the mouse lock without Unity seeing a key press: pause.
        if (Current == State.Playing && Cursor.lockState != CursorLockMode.Locked &&
            Time.unscaledTime - _lockRequestedAt > 1f)
            Pause();
#endif
    }

    // ---- flow ---------------------------------------------------------------------------------

    private void ShowMainMenu()
    {
        Current = State.Menu;
        Time.timeScale = 1f;
        Player.SetControls(false);
        Player.SetCameraActive(false);
        menuCamera.SetActive(true);
        HUD.SetVisible(false);
        menus.ShowMain();
        LockCursor(false);
    }

    public void StartGame()
    {
        Current = State.Playing;
        Time.timeScale = 1f;
        menus.HideAll();
        menuCamera.SetActive(false);
        Player.SetCameraActive(true);
        Player.SetControls(true);
        HUD.SetVisible(true);
        LockCursor(true);
        if (station.rooms.Count > 0) station.rooms[0].Activate();
    }

    public void Pause()
    {
        if (Current != State.Playing) return;
        Current = State.Paused;
        Time.timeScale = 0f;
        Player.SetControls(false);
        menus.ShowPause();
        LockCursor(false);
    }

    public void Resume()
    {
        if (Current != State.Paused) return;
        GameSettings.Save();
        Current = State.Playing;
        Time.timeScale = 1f;
        menus.HideAll();
        Player.SetControls(true);
        LockCursor(true);
    }

    public void RestartCheckpoint()
    {
        Resume();
        ReturnToCheckpoint();
    }

    public bool SetCheckpoint(Checkpoint cp)
    {
        if (_checkpoint != null && cp.index <= _checkpoint.index) return false;
        _checkpoint = cp;
        if (cp.index > 0)
        {
            HUD.Toast("CHECKPOINT", 1.5f);
            Sfx.UI(Sfx.Checkpoint, 0.6f);
        }
        return true;
    }

    public void ReturnToCheckpoint()
    {
        if (_checkpoint == null) return;
        Player.Movement.Teleport(_checkpoint.SpawnPosition, _checkpoint.SpawnRotation);
        Player.Look.SetLook(_checkpoint.SpawnRotation.eulerAngles.y, 0f);
    }

    public void OnPlayerDied()
    {
        Deaths++;
        Current = State.Dead;
        HUD.ShowDeath(true);
        StartCoroutine(RespawnAfter(2f));
    }

    private IEnumerator RespawnAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        var pos = _checkpoint != null ? _checkpoint.SpawnPosition : station.playerSpawn.position;
        var rot = _checkpoint != null ? _checkpoint.SpawnRotation : station.playerSpawn.rotation;
        Player.Respawn(pos, rot);
        HUD.ShowDeath(false);
        if (Current == State.Dead)
        {
            Current = State.Playing;
            Player.SetControls(true);
        }
    }

    public void Victory()
    {
        if (Current == State.Victory) return;
        Current = State.Victory;
        Player.SetControls(false);
        Player.Weapons.CancelZoom();
        float best = GameSettings.BestTime;
        bool newBest = best <= 0f || RunTime < best;
        if (newBest)
        {
            GameSettings.BestTime = RunTime;
            best = RunTime;
        }
        Sfx.UI(Sfx.Victory, 0.9f, 0f);
        HUD.SetObjective("");
        menus.ShowVictory(RunTime, best, newBest, Kills, Deaths);
        LockCursor(false);
    }

    public void PlayAgain()
    {
        _skipMenuOnLoad = true;
        ReloadScene();
    }

    public void QuitToMenu()
    {
        _skipMenuOnLoad = false;
        ReloadScene();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void ReloadScene()
    {
        Time.timeScale = 1f;
        var scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
        else SceneManager.LoadScene(scene.name);
    }

    private static float _lockRequestedAt;

    private static void LockCursor(bool locked)
    {
        if (locked) _lockRequestedAt = Time.unscaledTime;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
