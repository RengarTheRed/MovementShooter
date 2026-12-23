using UnityEngine;

/// <summary>Shows a tutorial / story hint once.</summary>
public class HintTrigger : MonoBehaviour
{
    public string text;
    public float duration = 6f;
    [Tooltip("Optional: skip the hint if this room is already done.")]
    public Room unlessComplete;
    private bool _done;

    private void OnTriggerEnter(Collider other)
    {
        if (_done || other.GetComponentInParent<Player>() == null) return;
        if (unlessComplete != null && unlessComplete.IsComplete) return;
        _done = true;
        HUD.Hint(text, duration);
    }
}
