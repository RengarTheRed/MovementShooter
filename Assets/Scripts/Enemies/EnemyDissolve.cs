using UnityEngine;

/// <summary>Burns an enemy into view as it leaves its portal, and burns the body away after it dies.</summary>
public class EnemyDissolve : MonoBehaviour
{
    public Enemy enemy;
    public Renderer[] renderers;
    public float appearTime = 0.6f;
    [Tooltip("Seconds after death before the body starts to go (Enemy removes it at 2.5 s).")]
    public float deathDelay = 1.5f;
    public float vanishTime = 0.9f;

    private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");

    private MaterialPropertyBlock _block;
    private float _t, _applied = -1f;
    private bool _dead;

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
        Apply(1f);
        enemy.Died += _ => { _dead = true; _t = 0f; };
    }

    private void LateUpdate()
    {
        _t += Time.deltaTime;
        float amount = _dead ? Mathf.Clamp01((_t - deathDelay) / vanishTime) : 1f - Mathf.Clamp01(_t / appearTime);
        if (amount > 0f || _applied != 0f) Apply(amount);
    }

    private void Apply(float amount)
    {
        _applied = amount;
        foreach (var r in renderers)
        {
            r.GetPropertyBlock(_block); // keep the hit flash / telegraph tint
            _block.SetFloat(DissolveId, amount);
            r.SetPropertyBlock(_block);
        }
    }
}
