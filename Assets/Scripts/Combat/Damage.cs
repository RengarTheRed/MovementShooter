using UnityEngine;

public enum Team { Player, Enemy, Neutral }

public struct DamageInfo
{
    public float Amount;
    public Vector3 Point;
    public Vector3 Direction;
    public Team Source;

    public DamageInfo(float amount, Vector3 point, Vector3 direction, Team source)
    {
        Amount = amount;
        Point = point;
        Direction = direction;
        Source = source;
    }
}

/// <summary>Anything that can be shot: player, enemies, barrels, shootable switches.</summary>
public interface IDamageable
{
    Team Team { get; }
    bool IsAlive { get; }
    void TakeDamage(DamageInfo info);
}

/// <summary>Anything the player can use with the interact key.</summary>
public interface IInteractable
{
    string InteractName { get; }
    bool CanInteract { get; }
    void Interact(Player player);
}

public static class Combat
{
    /// <summary>Finds the damageable owning a collider (searches parents).</summary>
    public static IDamageable Find(Collider col)
    {
        return col == null ? null : col.GetComponentInParent<IDamageable>();
    }

    /// <summary>Applies damage to everything in a radius with linear falloff.</summary>
    public static void Explode(Vector3 center, float radius, float damage, Team source, float playerDamageScale = 0.5f)
    {
        var hits = Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Collide);
        var done = new System.Collections.Generic.HashSet<IDamageable>();
        foreach (var col in hits)
        {
            var target = Find(col);
            if (target == null || !target.IsAlive || !done.Add(target)) continue;
            if (source != Team.Neutral && target.Team == source) continue; // no friendly fire
            var targetPos = ((Component)target).transform.position;
            float falloff = 1f - Mathf.Clamp01(Vector3.Distance(center, targetPos) / radius) * 0.6f;
            float amount = damage * falloff * (target.Team == Team.Player ? playerDamageScale : 1f);
            target.TakeDamage(new DamageInfo(amount, targetPos, (targetPos - center).normalized, source));

            if (target is Player p) p.Movement.AddImpulse((targetPos - center).normalized * 8f + Vector3.up * 5f);
        }
    }
}
