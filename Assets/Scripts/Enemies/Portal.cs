using System;
using UnityEngine;

/// <summary>Alien science portal: opens, spits out an enemy, then closes.</summary>
public class Portal : MonoBehaviour
{
    [Tooltip("Spinning outer ring.")]
    public Transform ring;

    private float _t;
    private float _spawnAt;
    private float _size = 1f;
    private Action _onSpawn;
    private bool _spawned;

    /// <param name="size">Portal diameter in metres (the prefab is authored at 1 m).</param>
    public static void Open(Vector3 position, Quaternion facing, float size, float delay, Action onSpawn)
    {
        var prefab = GameAssets.Instance != null ? GameAssets.Instance.portal : null;
        if (prefab == null)
        {
            onSpawn?.Invoke();
            return;
        }

        var p = Instantiate(prefab, position + Vector3.up * size * 0.55f, facing);
        p._size = size;
        p._spawnAt = delay;
        p._onSpawn = onSpawn;
        p.transform.localScale = Vector3.zero;
        Sfx.At(Sfx.Portal, p.transform.position, 0.9f);
    }

    private void Update()
    {
        _t += Time.deltaTime;
        float open = Mathf.Clamp01(_t / 0.35f);
        float close = Mathf.Clamp01((_t - _spawnAt - 0.5f) / 0.35f);
        transform.localScale = Vector3.one * (_size * open * (1f - close));
        if (ring) ring.Rotate(0f, 360f * Time.deltaTime, 0f, Space.Self);

        if (!_spawned && _t >= _spawnAt)
        {
            _spawned = true;
            _onSpawn?.Invoke();
        }
        if (close >= 1f) Destroy(gameObject);
    }
}
