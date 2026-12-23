using UnityEngine;

/// <summary>Set dressing: spins and/or bobs an object, optionally pulsing its glow (reactor rings, fans).</summary>
public class Spinner : MonoBehaviour
{
    public Vector3 degreesPerSecond = new(0f, 30f, 0f);
    public float bobHeight;
    public float bobSpeed = 1f;
    [Tooltip("Optional: glow pulses between these emission strengths.")]
    public Renderer glowRenderer;
    public Color glowColor = Color.cyan;
    public Vector2 glowRange = new(1f, 3f);
    public float glowSpeed = 2f;

    private Vector3 _base;
    private float _phase;

    private void Awake()
    {
        _base = transform.localPosition;
        _phase = transform.position.x * 0.37f + transform.position.y * 0.21f;
    }

    private void Update()
    {
        transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
        if (bobHeight > 0f)
            transform.localPosition = _base + Vector3.up * Mathf.Sin((Time.time + _phase) * bobSpeed) * bobHeight;
        if (glowRenderer != null)
            Mats.Tint(glowRenderer, glowColor,
                Mathf.Lerp(glowRange.x, glowRange.y, 0.5f + 0.5f * Mathf.Sin((Time.time + _phase) * glowSpeed)));
    }
}
