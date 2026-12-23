using UnityEngine;

/// <summary>Explodes when shot, damaging everything nearby (including you).</summary>
public class ExplosiveBarrel : MonoBehaviour, IDamageable
{
    public float health = 2f;
    public float radius = 6f;
    public float damage = 8f;

    public Team Team => Team.Neutral;
    public bool IsAlive => health > 0f;

    public void TakeDamage(DamageInfo info)
    {
        if (!IsAlive) return;
        health -= info.Amount;
        if (health > 0f) return;

        Vector3 c = transform.position;
        Fx.Explosion(c, radius);
        Debris.Spawn(c, Mats.Hazard, 10, 10f, 0.25f, 1.5f);
        var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
        if (player != null) player.Look.AddShake(Mathf.Clamp01(1f - Vector3.Distance(player.transform.position, c) / 25f) * 1.5f);
        Sfx.At(Sfx.Explosion, c, 1f);
        gameObject.SetActive(false);
        Combat.Explode(c, radius, damage, Team.Neutral, 0.4f);
        Destroy(gameObject);
    }
}
