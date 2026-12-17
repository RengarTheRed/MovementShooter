using UnityEngine;

/// <summary>Activates a room when the player steps inside.</summary>
public class RoomTrigger : MonoBehaviour
{
    public Room room;

    private void OnTriggerEnter(Collider other)
    {
        if (room != null && other.GetComponentInParent<Player>() != null) room.Activate();
    }
}
