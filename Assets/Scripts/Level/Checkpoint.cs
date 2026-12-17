using UnityEngine;

/// <summary>Respawn point the player activates by walking through it.</summary>
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Checkpoints only count when reached in increasing order.")]
    public int index;
    [Tooltip("Optional floor strip that lights up when reached.")]
    public Renderer marker;

    public Vector3 SpawnPosition => transform.position + Vector3.down * (GetComponent<BoxCollider>().size.y * 0.5f - 0.05f);
    public Quaternion SpawnRotation => transform.rotation;

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<Player>() == null) return;
        if (GameManager.Instance.SetCheckpoint(this) && marker) Mats.Tint(marker, Mats.Accent, 2f);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.8f);
        Gizmos.DrawWireSphere(SpawnPosition, 0.3f);
        Gizmos.DrawRay(SpawnPosition, transform.forward);
    }
}
