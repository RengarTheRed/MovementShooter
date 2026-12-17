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
        Sfx.At(Sfx.Explosion, c, 1f);
        gameObject.SetActive(false);
        Combat.Explode(c, radius, damage, Team.Neutral, 0.4f);
        Destroy(gameObject);
    }
}
