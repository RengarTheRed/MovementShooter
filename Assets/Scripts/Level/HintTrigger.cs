using UnityEngine;

/// <summary>Shows a tutorial / story hint once.</summary>
public class HintTrigger : MonoBehaviour
{
    public string text;
    public float duration = 6f;
    private bool _done;

    private void OnTriggerEnter(Collider other)
    {
        if (_done || other.GetComponentInParent<Player>() == null) return;
        _done = true;
        HUD.Hint(text, duration);
    }
}
