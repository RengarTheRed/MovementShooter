using System.Collections.Generic;
using UnityEngine;

/// <summary>One-shot particle effect: tinted and scaled when spawned, pooled when finished.</summary>
public class FxParticles : MonoBehaviour
{
    public float lifetime = 1f;
    [Tooltip("Optional light that flashes and fades with the effect.")]
    public Light flash;

    private static readonly Dictionary<FxParticles, Stack<FxParticles>> Pools = new();

    private ParticleSystem[] _systems;
    private FxParticles _prefab;
    private float _t, _intensity, _range;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Pools.Clear();

    /// <param name="tint">White keeps the authored colours.</param>
    public static void Play(FxParticles prefab, Vector3 position, Color tint, float scale)
    {
        if (!Pools.TryGetValue(prefab, out var pool)) Pools[prefab] = pool = new Stack<FxParticles>();
        FxParticles fx = null;
        while (pool.Count > 0 && fx == null) fx = pool.Pop();
        if (fx == null)
        {
            fx = Instantiate(prefab);
            fx._prefab = prefab;
            fx._systems = fx.GetComponentsInChildren<ParticleSystem>(true);
            if (fx.flash) { fx._intensity = fx.flash.intensity; fx._range = fx.flash.range; }
        }
        fx.transform.position = position;
        fx.transform.localScale = Vector3.one * scale;
        fx._t = 0f;
        fx.gameObject.SetActive(true);
        foreach (var ps in fx._systems)
        {
            if (tint != Color.white)
            {
                var main = ps.main;
                main.startColor = tint;
            }
            ps.Clear(false);
            ps.Play(false);
        }
        if (fx.flash) fx.flash.range = fx._range * Mathf.Sqrt(scale);
    }

    private void Update()
    {
        _t += Time.deltaTime;
        if (flash)
        {
            float k = Mathf.Clamp01(1f - _t / 0.35f);
            flash.intensity = _intensity * k * k;
            flash.enabled = k > 0f;
        }
        if (_t < lifetime) return;
        gameObject.SetActive(false);
        Pools[_prefab].Push(this);
    }
}
