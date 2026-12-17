using UnityEngine;

/// <summary>The bridge dashboard in the final room: using it ends the game.</summary>
public class Dashboard : MonoBehaviour, IInteractable
{
    private bool _used;
    public string InteractName => "the station dashboard";
    public bool CanInteract => !_used;

    public void Interact(Player player)
    {
        if (_used) return;
        _used = true;
        Sfx.UI(Sfx.Switch);
        GameManager.Instance.Victory();
    }
}
