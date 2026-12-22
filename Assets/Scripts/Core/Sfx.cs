using UnityEngine;

/// <summary>
/// Sound library + a pool of AudioSources (both set up in the scene on the Game object).
/// Gameplay code plays sounds through the static helpers, e.g. <c>Sfx.At(Sfx.Door, pos)</c>.
/// </summary>
[DefaultExecutionOrder(-900)]
public class Sfx : MonoBehaviour
{
    [Header("Clips")]
    public AudioClip rifleClip;
    public AudioClip sniperClip;
    public AudioClip hitClip;
    public AudioClip enemyHurtClip;
    public AudioClip enemyDeathClip;
    public AudioClip playerHurtClip;
    public AudioClip pickupClip;
    public AudioClip doorClip;
    public AudioClip portalClip;
    public AudioClip chargeClip;
    public AudioClip railClip;
    public AudioClip clickClip;
    public AudioClip emptyClip;
    public AudioClip switchClip;
    public AudioClip explosionClip;
    public AudioClip victoryClip;
    public AudioClip throwClip;
    public AudioClip catchClip;
    public AudioClip swingClip;
    public AudioClip checkpointClip;
    public AudioClip jumpClip;
    public AudioClip landClip;
    public AudioClip footstepClip;
    public AudioClip slideClip;
    public AudioClip mantleClip;
    public AudioClip jumpPadClip;
    public AudioClip killClip;
    public AudioClip roomClip;

    [Header("Voices (round-robin)")]
    public AudioSource[] sources;

    private static Sfx _instance;
    private int _next;

    public static AudioClip Rifle => _instance ? _instance.rifleClip : null;
    public static AudioClip Sniper => _instance ? _instance.sniperClip : null;
    public static AudioClip Hit => _instance ? _instance.hitClip : null;
    public static AudioClip EnemyHurt => _instance ? _instance.enemyHurtClip : null;
    public static AudioClip EnemyDeath => _instance ? _instance.enemyDeathClip : null;
    public static AudioClip PlayerHurt => _instance ? _instance.playerHurtClip : null;
    public static AudioClip Pickup => _instance ? _instance.pickupClip : null;
    public static AudioClip Door => _instance ? _instance.doorClip : null;
    public static AudioClip Portal => _instance ? _instance.portalClip : null;
    public static AudioClip Charge => _instance ? _instance.chargeClip : null;
    public static AudioClip Rail => _instance ? _instance.railClip : null;
    public static AudioClip Click => _instance ? _instance.clickClip : null;
    public static AudioClip Empty => _instance ? _instance.emptyClip : null;
    public static AudioClip Switch => _instance ? _instance.switchClip : null;
    public static AudioClip Explosion => _instance ? _instance.explosionClip : null;
    public static AudioClip Victory => _instance ? _instance.victoryClip : null;
    public static AudioClip Throw => _instance ? _instance.throwClip : null;
    public static AudioClip Catch => _instance ? _instance.catchClip : null;
    public static AudioClip Swing => _instance ? _instance.swingClip : null;
    public static AudioClip Checkpoint => _instance ? _instance.checkpointClip : null;
    public static AudioClip Jump => _instance ? _instance.jumpClip : null;
    public static AudioClip Land => _instance ? _instance.landClip : null;
    public static AudioClip Footstep => _instance ? _instance.footstepClip : null;
    public static AudioClip Slide => _instance ? _instance.slideClip : null;
    public static AudioClip Mantle => _instance ? _instance.mantleClip : null;
    public static AudioClip JumpPad => _instance ? _instance.jumpPadClip : null;
    public static AudioClip Kill => _instance ? _instance.killClip : null;
    public static AudioClip Room => _instance ? _instance.roomClip : null;

    private void Awake() => _instance = this;

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    /// <summary>Plays a clip in 3D at a world position.</summary>
    public static void At(AudioClip clip, Vector3 position, float volume = 1f, float pitchJitter = 0.06f)
    {
        var src = NextSource();
        if (src == null || clip == null) return;
        src.transform.position = position;
        src.spatialBlend = 1f;
        Play(src, clip, volume, pitchJitter);
    }

    /// <summary>Plays a clip without spatialisation (UI / player sounds).</summary>
    public static void UI(AudioClip clip, float volume = 1f, float pitchJitter = 0.04f)
    {
        var src = NextSource();
        if (src == null || clip == null) return;
        src.spatialBlend = 0f;
        Play(src, clip, volume, pitchJitter);
    }

    private static void Play(AudioSource src, AudioClip clip, float volume, float jitter)
    {
        src.Stop();
        src.clip = clip;
        src.volume = volume;
        src.pitch = 1f + Random.Range(-jitter, jitter);
        src.ignoreListenerPause = true;
        src.Play();
    }

    private static AudioSource NextSource()
    {
        if (_instance == null || _instance.sources == null || _instance.sources.Length == 0) return null;
        var src = _instance.sources[_instance._next];
        _instance._next = (_instance._next + 1) % _instance.sources.Length;
        return src;
    }
}
