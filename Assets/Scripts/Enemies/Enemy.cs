using System;
using UnityEngine;
using UnityEngine.AI;

public enum EnemyType { Melee, Gun, Boss }

/// <summary>Shared enemy behaviour: health, hit flash, NavMesh movement helpers, death + drops.</summary>
[RequireComponent(typeof(NavMeshAgent))]
public abstract class Enemy : MonoBehaviour, IDamageable
{
    public float maxHealth = 4f;
    [Range(0f, 1f)] public float dropChance = 0.25f;

    [Header("Parts")]
    [Tooltip("Visual root (animated / bobbed by subclasses).")]
    public Transform body;
    [Tooltip("Optional: drives the Moving / Running / Attack / Death parameters.")]
    public Animator animator;
    [Tooltip("Speed (m/s) at which the walk and run clips match the ground.")]
    public float walkClipSpeed = 1.6f, runClipSpeed = 5f;
    [Tooltip("Renderers that flash white when hit.")]
    public Renderer[] flashRenderers;
    [Tooltip("Colour of the chunks it bursts into.")]
    public Color gibColor = Color.green;
    public int gibCount = 8;
    [Tooltip("How far a hit shoves it (metres per point of damage).")]
    public float knockback = 0.12f;

    public float Health { get; protected set; }
    public Team Team => Team.Enemy;
    public bool IsAlive => Health > 0f;
    /// <summary>Incoming damage multiplier (boss shield).</summary>
    public float DamageTakenMultiplier { get; set; } = 1f;
    public event Action<Enemy> Died;

    protected NavMeshAgent Agent;
    protected Player Target;
    protected Animator Animator;
    protected Transform Body;
    protected float RepathTimer;

    private float _flash;
    private bool _telegraph;

    protected virtual void Awake()
    {
        Agent = GetComponent<NavMeshAgent>();
        Animator = animator;
        Body = body;
        Health = maxHealth;
    }

    protected virtual void Start()
    {
        Target = GameManager.Instance != null ? GameManager.Instance.Player : null;
    }

    protected virtual void Update()
    {
        if (!IsAlive) return;

        if (_flash > 0f)
        {
            _flash -= Time.deltaTime;
            if (_flash <= 0f) SetFlash(false);
        }

        if (Target == null || Target.Dead || !Agent.isOnNavMesh)
        {
            if (Agent.isOnNavMesh) Agent.isStopped = true;
            SetMoving(false);
            return;
        }

        Think(Time.deltaTime);
        SetMoving(Agent.velocity.sqrMagnitude > 0.2f);
    }

    protected abstract void Think(float dt);

    public virtual void TakeDamage(DamageInfo info)
    {
        if (!IsAlive) return;
        Health -= info.Amount * DamageTakenMultiplier;
        _flash = 0.08f;
        SetFlash(true);
        Sfx.At(Sfx.EnemyHurt, transform.position + Vector3.up, 0.6f);
        if (Health <= 0f)
        {
            if (info.Source == Team.Player) HUD.KillMarker();
            Die();
        }
        else
        {
            // Shove it back a little along the shot so hits feel like they land.
            if (knockback > 0f && Agent.enabled && Agent.isOnNavMesh)
            {
                Vector3 push = info.Direction;
                push.y = 0f;
                Agent.Move(push.normalized * Mathf.Min(info.Amount * knockback, 0.6f));
            }
            OnHurt(info);
        }
    }

    protected virtual void OnHurt(DamageInfo info) { }

    protected virtual void Die()
    {
        Health = 0f;
        _telegraph = false;
        SetFlash(false);
        Sfx.At(Sfx.EnemyDeath, transform.position + Vector3.up, 0.9f);
        Fx.Burst(transform.position + Vector3.up, Mats.Portal, 1.2f);
        Debris.Spawn(transform.position + Vector3.up * 0.9f, gibColor, gibCount, 7f, 0.22f, 0.4f);
        if (GameManager.Instance != null) GameManager.Instance.HitStop(0.045f);
        if (GameManager.Instance != null) GameManager.Instance.Kills++;

        if (UnityEngine.Random.value < dropChance) Pickup.DropRandom(transform.position + Vector3.up * 0.6f);
        Died?.Invoke(this);

        if (Agent.isOnNavMesh) Agent.isStopped = true;
        Agent.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;

        if (Animator != null)
        {
            Animator.SetTrigger("Death");
            Destroy(gameObject, 2.5f);
        }
        else Destroy(gameObject);
    }

    /// <summary>Kill without drops (e.g. boss dying takes the minions with it).</summary>
    public void Despawn()
    {
        if (!IsAlive) return;
        dropChance = 0f;
        Die();
    }

    private void SetFlash(bool on)
    {
        if (flashRenderers == null) return;
        foreach (var r in flashRenderers)
        {
            if (on) Mats.Tint(r, Color.white, 3f);
            else if (_telegraph) Mats.Tint(r, Mats.Interact, 1.6f);
            else Mats.ClearTint(r);
        }
    }

    /// <summary>Glows hot orange while winding up an attack so the player can read it.</summary>
    protected void SetTelegraph(bool on)
    {
        if (_telegraph == on) return;
        _telegraph = on;
        if (_flash <= 0f) SetFlash(false);
    }

    protected void SetMoving(bool moving)
    {
        if (Animator == null) return;
        Animator.SetBool("Moving", moving);
        bool running = Agent.speed > 4f;
        Animator.SetBool("Running", moving && running);
        Animator.SetFloat("Pace", Mathf.Clamp(Agent.velocity.magnitude / (running ? runClipSpeed : walkClipSpeed), 0.5f, 2f));
    }

    // ---- helpers ------------------------------------------------------------------------

    protected float FlatDistanceToTarget()
    {
        Vector3 d = Target.transform.position - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    protected bool CanSeeTarget(Vector3 eye)
    {
        return !Physics.Linecast(eye, Target.Center, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore);
    }

    protected void FaceTarget(float degreesPerSecond)
    {
        Vector3 d = Target.transform.position - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d),
            degreesPerSecond * Time.deltaTime);
    }

    protected void MoveTo(Vector3 destination, float repathInterval = 0.25f)
    {
        RepathTimer -= Time.deltaTime;
        if (RepathTimer > 0f) return;
        RepathTimer = repathInterval;
        Agent.isStopped = false;
        if (NavMesh.SamplePosition(destination, out var hit, 4f, NavMesh.AllAreas)) Agent.SetDestination(hit.position);
    }

    protected void Stop()
    {
        if (Agent.isOnNavMesh) Agent.isStopped = true;
        RepathTimer = 0f;
    }
}
