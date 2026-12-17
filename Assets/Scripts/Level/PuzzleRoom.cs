using UnityEngine;

/// <summary>Solve the room by activating N switches / targets (they point at this room).</summary>
public class PuzzleRoom : Room
{
    public int required = 1;
    private int _done;

    /// <summary>Called by a <see cref="Switch"/> or <see cref="ShootTarget"/> that counts towards this room.</summary>
    public void Progress()
    {
        _done++;
        if (required > 1 && _done < required)
        {
            HUD.Toast($"RELAY ONLINE {_done}/{required}", 2f);
            HUD.SetObjective($"{objective} ({_done}/{required})");
        }
        if (_done >= required) Complete();
    }

    protected override void OnActivated()
    {
        if (required > 1) HUD.SetObjective($"{objective} ({_done}/{required})");
    }

    protected override void OnCompleted() => HUD.Toast("DOOR UNLOCKED", 2f);
}
