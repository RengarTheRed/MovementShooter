using System;
using UnityEngine;

/// <summary>A panel that activates when the player shoots it.</summary>
[RequireComponent(typeof(Renderer))]
public class ShootTarget : MonoBehaviour, IDamageable
{
    [Header("When shot")]
    public Door unlocksDoor;
    public PuzzleRoom countsTowards;
    [TextArea] public string hint;
    public float hintDuration = 6f;

    public event Action Activated;
    private bool _used;

    public Team Team => Team.Neutral;
    public bool IsAlive => !_used;

    public void TakeDamage(DamageInfo info)
    {
        if (_used || info.Source != Team.Player) return;
        _used = true;
        Mats.Tint(GetComponent<Renderer>(), Mats.Unlocked, 2.5f);
        Sfx.At(Sfx.Switch, transform.position, 1f, 0f);
        Fx.Burst(transform.position, Mats.Unlocked, 1f);
        HUD.HitMarker();
        if (unlocksDoor) unlocksDoor.Unlock();
        if (!string.IsNullOrEmpty(hint)) HUD.Hint(hint, hintDuration);
        if (countsTowards) countsTowards.Progress();
        Activated?.Invoke();
    }
}
