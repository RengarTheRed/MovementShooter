using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The bridge: the boss plus respawning minions. Boss is shielded while minions live.
/// Killing the boss wipes the minions and opens the way to the dashboard.
/// </summary>
public class BossRoom : Room
{
    public Transform bossSpawn;
    [Tooltip("Minions cycle through these points (forward = facing).")]
    public List<Transform> minionSpawns = new();
    public float respawnInterval = 9f;
    public int maxMinions = 4;

    public BossEnemy Boss { get; private set; }
    private readonly List<Enemy> _minions = new();
    private float _respawnTimer;
    private int _spawnIndex;
    private int _pendingMinions;

    protected override void OnActivated()
    {
        Vector3 pos = bossSpawn.position;
        Quaternion rot = Quaternion.Euler(0f, bossSpawn.eulerAngles.y, 0f);
        Portal.Open(pos, rot, 6f, 1.2f, () =>
        {
            Boss = EnemyFactory.Create(EnemyType.Boss, pos, rot) as BossEnemy;
            if (Boss == null) { Complete(); return; }
            Boss.Died += _ => OnBossDied();
            HUD.ShowBoss(Boss);
        });
        SpawnMinion(EnemyType.Melee);
        SpawnMinion(EnemyType.Melee);
        SpawnMinion(EnemyType.Gun);
        _respawnTimer = respawnInterval;
    }

    private void SpawnMinion(EnemyType type)
    {
        if (minionSpawns.Count == 0) return;
        var point = minionSpawns[_spawnIndex++ % minionSpawns.Count];
        Vector3 pos = point.position;
        Quaternion rot = Quaternion.Euler(0f, point.eulerAngles.y, 0f);
        _pendingMinions++;
        Portal.Open(pos, rot, 2.2f, 0.8f, () =>
        {
            _pendingMinions--;
            if (!IsActive) return;
            var e = EnemyFactory.Create(type, pos, rot);
            if (e == null) return;
            e.dropChance = 0.5f; // reward clearing waves with power-ups
            _minions.Add(e);
            e.Died += m => _minions.Remove(m);
        });
    }

    private void Update()
    {
        if (!IsActive || Boss == null || !Boss.IsAlive) return;
        _minions.RemoveAll(m => m == null);
        Boss.SetShielded(_minions.Count > 0 || _pendingMinions > 0);

        _respawnTimer -= Time.deltaTime;
        if (_respawnTimer <= 0f)
        {
            _respawnTimer = respawnInterval;
            if (_minions.Count + _pendingMinions < maxMinions)
                SpawnMinion(UnityEngine.Random.value < 0.6f ? EnemyType.Melee : EnemyType.Gun);
        }
    }

    private void OnBossDied()
    {
        foreach (var m in _minions.ToArray()) if (m != null) m.Despawn();
        _minions.Clear();
        HUD.ShowBoss(null);
        Complete();
    }

    protected override void OnCompleted() => HUD.Toast("ALIEN LEADER DEFEATED", 3f);

    private void OnDrawGizmos()
    {
        if (bossSpawn)
        {
            Gizmos.color = new Color(0.8f, 0.15f, 0.2f);
            Gizmos.DrawWireSphere(bossSpawn.position + Vector3.up * 2.5f, 2f);
        }
        Gizmos.color = new Color(0.35f, 0.8f, 0.3f);
        foreach (var t in minionSpawns) if (t) Gizmos.DrawWireSphere(t.position + Vector3.up, 0.6f);
    }
}
