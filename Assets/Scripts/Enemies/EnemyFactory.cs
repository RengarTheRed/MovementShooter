using UnityEngine;
using UnityEngine.AI;

/// <summary>Spawns enemy prefabs (assigned on the Game object's GameAssets component).</summary>
public static class EnemyFactory
{
    public static Enemy Create(EnemyType type, Vector3 position, Quaternion rotation)
    {
        var prefab = GameAssets.Instance != null ? GameAssets.Instance.EnemyPrefab(type) : null;
        if (prefab == null)
        {
            Debug.LogError($"No prefab assigned for {type} enemies (GameAssets).");
            return null;
        }

        // Snap onto the NavMesh so the agent starts in a valid place.
        if (NavMesh.SamplePosition(position, out var hit, 4f, NavMesh.AllAreas)) position = hit.position;
        return Object.Instantiate(prefab, position, rotation);
    }
}
