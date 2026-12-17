using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Root of the level: the room order, checkpoints, player start and menu camera shots.</summary>
public class Station : MonoBehaviour
{
    /// <summary>A slow camera move shown behind the main menu.</summary>
    [Serializable]
    public struct Shot
    {
        public Vector3 from, to, lookAt;
    }

    [Tooltip("Rooms in play order. The first one activates when the game starts.")]
    public List<Room> rooms = new();
    [Tooltip("Checkpoints in order; the first is the starting respawn point.")]
    public List<Checkpoint> checkpoints = new();
    public Transform playerSpawn;
    public List<Shot> menuShots = new();

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        foreach (var s in menuShots)
        {
            Gizmos.DrawLine(s.from, s.to);
            Gizmos.DrawLine(s.to, s.lookAt);
        }
    }
}
