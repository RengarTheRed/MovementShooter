using System;
using UnityEngine;

/// <summary>
/// A room on the station. Rooms activate when entered and unlock their exit door when completed.
/// </summary>
public class Room : MonoBehaviour
{
    public string displayName;
    [Tooltip("Shown top-left while the room is active.")]
    public string objective;
    [TextArea] public string activationHint;
    [Tooltip("Unlocked when the room is completed.")]
    public Door exitDoor;
    public bool IsActive { get; private set; }
    public bool IsComplete { get; private set; }
    public event Action<Room> Completed;

    public void Activate()
    {
        if (IsActive || IsComplete) return;
        IsActive = true;
        var gm = GameManager.Instance;
        HUD.RoomTitle(displayName, gm != null ? gm.Station.rooms.IndexOf(this) + 1 : 0);
        HUD.SetObjective(objective);
        if (!string.IsNullOrEmpty(activationHint)) HUD.Hint(activationHint, 8f);
        OnActivated();
    }

    protected virtual void OnActivated() { }

    public void Complete()
    {
        if (IsComplete) return;
        IsComplete = true;
        IsActive = false;
        if (exitDoor != null) exitDoor.Unlock();
        HUD.SetObjective(string.Empty);
        OnCompleted();
        Completed?.Invoke(this);
    }

    protected virtual void OnCompleted() => HUD.Toast("ROOM CLEAR", 2f);
}
