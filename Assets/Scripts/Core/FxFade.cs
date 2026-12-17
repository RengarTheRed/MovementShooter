using UnityEngine;

/// <summary>Shrinks/fades an effect out and destroys it.</summary>
public class FxFade : MonoBehaviour
{
    private float _duration = 0.2f, _t, _startWidth, _grow = 1f;
    private LineRenderer _line;
    private Vector3 _startScale;

    public void Init(float duration, LineRenderer line, float grow = 1f)
    {
        _duration = Mathf.Max(0.01f, duration);
        _line = line;
        _grow = grow;
        _startScale = transform.localScale;
        if (_line) _startWidth = _line.widthMultiplier;
    }

    private void Update()
    {
        _t += Time.deltaTime;
        float k = Mathf.Clamp01(_t / _duration);
        if (_line) _line.widthMultiplier = _startWidth * (1f - k);
        else transform.localScale = _startScale * Mathf.Lerp(1f, _grow, k) * (1f - k * k);
        if (k >= 1f) Destroy(gameObject);
    }
}
