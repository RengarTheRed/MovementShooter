using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pooled, physics-free projectile. Moves with sphere casts so fast orbs never tunnel and can
/// bounce off level geometry (player rifle orbs bounce, enemy shots don't).
/// </summary>
public class Projectile : MonoBehaviour
{
    private static readonly Stack<Projectile> Pool = new();
    private static Transform _poolRoot;

    [Tooltip("Ball renderer (tinted per shot).")]
    public Renderer body;
    [Tooltip("Soft halo around the ball (tinted per shot).")]
    public Renderer halo;
    public TrailRenderer trail;

    private Vector3 _velocity;
    private float _damage;
    private float _radius;
    private float _life;
    private int _bouncesLeft;
    private Team _team;
    private Color _color;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Pool.Clear();
        _poolRoot = null;
    }

    public static Projectile Spawn(Vector3 position, Vector3 velocity, float damage, Team team,
        Color color, float radius = 0.12f, int bounces = 0, float life = 4f)
    {
        Projectile p = null;
        while (Pool.Count > 0 && p == null) p = Pool.Pop();
        if (p == null)
        {
            var prefab = GameAssets.Instance != null ? GameAssets.Instance.projectile : null;
            if (prefab == null) return null;
            if (_poolRoot == null) _poolRoot = new GameObject("ProjectilePool").transform;
            p = Instantiate(prefab, _poolRoot);
        }

        p.transform.position = position;
        p.transform.localScale = Vector3.one * radius * 2f;
        p._velocity = velocity;
        p._damage = damage;
        p._radius = radius;
        p._team = team;
        p._color = color;
        p._bouncesLeft = bounces;
        p._life = life;
        Mats.Tint(p.body, color, 3f);
        Mats.Tint(p.halo, color, 0.5f);
        Mats.Tint(p.trail, color, 2f);
        p.trail.widthMultiplier = radius * 1.5f;
        p.trail.Clear();
        p.gameObject.SetActive(true);
        return p;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        _life -= dt;
        if (_life <= 0f) { Despawn(); return; }

        Vector3 pos = transform.position;
        float distance = _velocity.magnitude * dt;
        Vector3 dir = _velocity.normalized;

        // Up to 2 iterations so a bounce can continue moving in the same frame.
        for (int i = 0; i < 2 && distance > 0f; i++)
        {
            if (!Physics.SphereCast(pos, _radius, dir, out var hit, distance, Layers.ShootMask,
                    QueryTriggerInteraction.Ignore))
            {
                pos += dir * distance;
                break;
            }

            var target = Combat.Find(hit.collider);
            if (target != null)
            {
                if (target.Team == _team) // pass through friendlies
                {
                    pos = hit.point + dir * (_radius + 0.05f);
                    distance -= hit.distance + _radius;
                    continue;
                }
                Fx.Burst(hit.point, _color, _radius * 3f);
                if (target.IsAlive)
                {
                    target.TakeDamage(new DamageInfo(_damage, hit.point, dir, _team));
                    if (_team == Team.Player && target.Team == Team.Enemy) HUD.HitMarker();
                }
                Despawn();
                return;
            }

            if (_bouncesLeft > 0)
            {
                _bouncesLeft--;
                pos += dir * hit.distance + hit.normal * 0.01f;
                distance -= hit.distance;
                dir = Vector3.Reflect(dir, hit.normal);
                _velocity = dir * _velocity.magnitude;
                Fx.Burst(pos, _color, _radius * 2f);
                Sfx.At(Sfx.Click, pos, 0.25f);
                continue;
            }

            Despawn();
            return;
        }

        transform.position = pos;
    }

    private void Despawn()
    {
        gameObject.SetActive(false);
        Pool.Push(this);
    }
}
