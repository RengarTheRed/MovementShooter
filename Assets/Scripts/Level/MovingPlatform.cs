using UnityEngine;

/// <summary>Kinematic platform that ping-pongs between two points. Moves before the player each frame.</summary>
[DefaultExecutionOrder(-100)]
public class MovingPlatform : MonoBehaviour
{
    [Tooltip("End points in the parent's space.")]
    public Vector3 a, b;
    [Tooltip("Seconds for a full there-and-back cycle.")]
    public float period = 6f;
    [Range(0f, 1f)] public float phase;
    public Vector3 Delta { get; private set; }
    private float _t;

    private void Awake() => _t = phase * period;

    private void OnDrawGizmosSelected()
    {
        var p = transform.parent;
        Vector3 wa = p ? p.TransformPoint(a) : a, wb = p ? p.TransformPoint(b) : b;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(wa, wb);
        Gizmos.DrawWireCube(wa, transform.lossyScale);
        Gizmos.DrawWireCube(wb, transform.lossyScale);
    }

    private void Update()
    {
        _t += Time.deltaTime;
        float k = 0.5f - 0.5f * Mathf.Cos(_t / period * Mathf.PI * 2f);
        Vector3 before = transform.position;
        transform.localPosition = Vector3.Lerp(a, b, k);
        Delta = transform.position - before;
        Physics.SyncTransforms(); // so the player's ground checks see the new position this frame
    }
}
