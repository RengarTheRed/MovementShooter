using UnityEngine;

/// <summary>
/// Launch pad: throws the player in an arc that lands on <see cref="target"/>.
/// Optionally stays offline (red, inert) until a puzzle room is solved.
/// </summary>
[RequireComponent(typeof(Collider))]
public class JumpPad : MonoBehaviour
{
    [Tooltip("Where the arc lands (world space).")]
    public Transform target;
    [Tooltip("How far above the higher end of the arc the apex is.")]
    public float apexHeight = 2.5f;
    [Tooltip("Optional: the pad is offline until this room is complete.")]
    public Room requiresRoom;
    [TextArea] public string onlineHint;
    [TextArea] public string offlineHint;

    [Header("Visuals")]
    public Renderer plate;
    public Renderer[] chevrons;

    private float _cooldown;
    private bool _online;
    private float _pulse;

    private const float Gravity = 24f; // matches PlayerMovement.gravity

    private void Start()
    {
        _online = requiresRoom == null || requiresRoom.IsComplete;
        Refresh();
    }

    private void Update()
    {
        _cooldown -= Time.deltaTime;
        if (!_online && requiresRoom != null && requiresRoom.IsComplete)
        {
            _online = true;
            _pulse = 1f;
            Sfx.At(Sfx.JumpPad, transform.position, 0.8f, 0f);
            if (!string.IsNullOrEmpty(onlineHint)) HUD.Hint(onlineHint, 6f);
        }

        _pulse = Mathf.MoveTowards(_pulse, 0f, Time.deltaTime * 3f);
        Refresh();
    }

    private void Refresh()
    {
        Color c = _online ? Mats.Accent : Mats.Locked;
        float glow = _online ? 1.6f + Mathf.Sin(Time.time * 5f) * 0.5f + _pulse * 4f : 0.5f;
        Mats.Tint(plate, c, glow);
        if (chevrons == null) return;
        for (int i = 0; i < chevrons.Length; i++)
        {
            // Chevrons light up in sequence, pointing the way.
            // (Each chevron is two arms, so pairs share a phase.)
            float wave = _online ? Mathf.Clamp01(Mathf.Sin(Time.time * 6f - (i / 2) * 1.2f)) : 0f;
            Mats.Tint(chevrons[i], c, _online ? 0.8f + wave * 3f : 0.3f);
        }
    }

    private float _offlineHintCooldown;

    private void OnTriggerEnter(Collider other) => TryLaunch(other);
    private void OnTriggerStay(Collider other) => TryLaunch(other);

    private void TryLaunch(Collider other)
    {
        if (_cooldown > 0f || target == null) return;
        var player = other.GetComponentInParent<Player>();
        if (player == null || player.Dead || player.Movement.Velocity.y > 2f) return;
        if (!_online)
        {
            if (Time.time > _offlineHintCooldown && !string.IsNullOrEmpty(offlineHint))
            {
                _offlineHintCooldown = Time.time + 8f;
                HUD.Hint(offlineHint, 5f);
                Sfx.UI(Sfx.Empty, 0.6f);
            }
            return;
        }

        Vector3 from = player.transform.position;
        Vector3 to = target.position;
        float peak = Mathf.Max(from.y, to.y) + apexHeight;
        float up = Mathf.Sqrt(2f * Gravity * (peak - from.y));
        float tUp = up / Gravity;
        float tDown = Mathf.Sqrt(2f * (peak - to.y) / Gravity);
        float flight = tUp + tDown;
        Vector3 flat = to - from;
        flat.y = 0f;
        Vector3 v = flat / flight + Vector3.up * up;

        player.Movement.Launch(v, flight);
        player.Look.AddKick(4f);
        _cooldown = 0.6f;
        _pulse = 1f;
        Sfx.UI(Sfx.JumpPad, 0.8f, 0.05f);
    }

    private void OnDrawGizmos()
    {
        if (target == null) return;
        Gizmos.color = Color.cyan;
        // Simulate the same arc the pad gives the player.
        Vector3 a = transform.position, b = target.position;
        float peak = Mathf.Max(a.y, b.y) + apexHeight;
        float up = Mathf.Sqrt(2f * Gravity * (peak - a.y));
        float flight = up / Gravity + Mathf.Sqrt(2f * (peak - b.y) / Gravity);
        Vector3 flat = b - a;
        flat.y = 0f;
        Vector3 prev = a;
        for (int i = 1; i <= 20; i++)
        {
            float t = flight * i / 20f;
            Vector3 p = a + flat * (t / flight) + Vector3.up * (up * t - 0.5f * Gravity * t * t);
            Gizmos.DrawLine(prev, p);
            prev = p;
        }
        Gizmos.DrawWireSphere(b, 0.4f);
    }
}
