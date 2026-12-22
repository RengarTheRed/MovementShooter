using UnityEngine;

/// <summary>
/// Two looping music layers that crossfade: a calm ambient bed while exploring and a driving combat
/// track while a combat or boss room is live. Ducks while paused or dead.
/// </summary>
public class Music : MonoBehaviour
{
    public AudioClip ambientClip;
    public AudioClip combatClip;
    public AudioSource ambientSource;
    public AudioSource combatSource;
    [Range(0f, 1f)] public float volume = 0.45f;
    [Tooltip("Seconds to fade between the layers.")]
    public float fadeTime = 1.5f;

    private float _combat;

    private void Start()
    {
        Setup(ambientSource, ambientClip);
        Setup(combatSource, combatClip);
        // Start both together so they stay in sync; fades only change volume.
        ambientSource.Play();
        combatSource.Play();
        combatSource.timeSamples = ambientSource.timeSamples;
    }

    private static void Setup(AudioSource src, AudioClip clip)
    {
        src.clip = clip;
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.volume = 0f;
        src.ignoreListenerPause = true;
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        bool combat = gm != null && gm.Current != GameManager.State.Menu && gm.Current != GameManager.State.Victory && gm.InCombat;
        _combat = Mathf.MoveTowards(_combat, combat ? 1f : 0f, Time.unscaledDeltaTime / fadeTime);

        float duck = 1f;
        if (gm != null && (gm.Current == GameManager.State.Paused || gm.Current == GameManager.State.Dead)) duck = 0.4f;
        float v = volume * duck;
        // Equal-power crossfade.
        ambientSource.volume = Mathf.MoveTowards(ambientSource.volume, v * Mathf.Cos(_combat * Mathf.PI * 0.5f), Time.unscaledDeltaTime);
        combatSource.volume = Mathf.MoveTowards(combatSource.volume, v * Mathf.Sin(_combat * Mathf.PI * 0.5f), Time.unscaledDeltaTime);
    }
}
