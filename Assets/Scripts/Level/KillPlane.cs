using UnityEngine;

/// <summary>Bottom of pits: sends the player back to the last checkpoint.</summary>
public class KillPlane : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        var player = other.GetComponentInParent<Player>();
        if (player != null) player.FellOut();
        var enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null) enemy.Despawn();
    }
}
