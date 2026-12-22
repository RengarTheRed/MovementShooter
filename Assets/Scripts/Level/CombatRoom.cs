using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One enemy in a wave: what to spawn and where (the point's forward is the facing).</summary>
[Serializable]
public struct SpawnSpec
{
    public EnemyType type;
    public Transform point;
}

[Serializable]
public class Wave
{
    public List<SpawnSpec> spawns = new();
}

/// <summary>Waves of enemies arrive through portals; door opens when every wave is dead.</summary>
public class CombatRoom : Room
{
    public List<Wave> waves = new();
    private int _wave = -1;
    private int _alive;
    private int _pending;

    protected override void OnActivated() => NextWave();

    private void NextWave()
    {
        _wave++;
        if (_wave >= waves.Count)
        {
            Complete();
            return;
        }

        if (waves.Count > 1) HUD.Toast($"WAVE {_wave + 1}/{waves.Count}", 1.5f);
        float delay = 0.6f;
        foreach (var spec in waves[_wave].spawns)
        {
            if (spec.point == null) continue;
            _pending++;
            var type = spec.type;
            Vector3 pos = spec.point.position;
            Quaternion rot = Quaternion.Euler(0f, spec.point.eulerAngles.y, 0f);
            Portal.Open(pos, rot, type == EnemyType.Gun ? 2.6f : 2f, delay, () =>
            {
                _pending--;
                var e = EnemyFactory.Create(type, pos, rot);
                if (e != null)
                {
                    _alive++;
                    e.Died += OnEnemyDied;
                }
                else if (_alive <= 0 && _pending <= 0) NextWave();
                ShowCount();
            });
            delay += 0.35f;
        }
        if (_pending == 0) NextWave();
        else ShowCount();
    }

    private void OnEnemyDied(Enemy e)
    {
        _alive--;
        ShowCount();
        if (_alive <= 0 && _pending <= 0) NextWave();
    }

    private void ShowCount()
    {
        if (!IsActive) return;
        string wave = waves.Count > 1 ? $"  WAVE {_wave + 1}/{waves.Count}" : "";
        HUD.SetObjective($"{objective}  [{EnemiesRemaining} LEFT]{wave}");
    }

    public int EnemiesRemaining => _alive + _pending;

    private void OnDrawGizmos()
    {
        for (int w = 0; w < waves.Count; w++)
        foreach (var s in waves[w].spawns)
        {
            if (s.point == null) continue;
            Gizmos.color = s.type == EnemyType.Gun ? new Color(0.6f, 0.3f, 0.9f) : new Color(0.35f, 0.8f, 0.3f);
            Gizmos.DrawWireSphere(s.point.position + Vector3.up, 0.6f + w * 0.15f);
            Gizmos.DrawRay(s.point.position + Vector3.up, s.point.forward);
        }
    }
}
