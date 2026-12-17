using System;
using UnityEngine;

/// <summary>
/// Interact-to-use switch (door switches, power relays, the pod release). Can unlock a door,
/// count towards a puzzle room and/or show a hint when used.
/// </summary>
public class Switch : MonoBehaviour, IInteractable
{
    public string label = "switch";
    [Tooltip("Pulsing button that turns green when used.")]
    public Renderer button;

    [Header("When used")]
    public Door unlocksDoor;
    public PuzzleRoom countsTowards;
    [TextArea] public string hint;
    public float hintDuration = 6f;

    public event Action Activated;
    private bool _used;
    private Vector3 _buttonScale;

    public string InteractName => label;
    public bool CanInteract => !_used;

    private void Awake()
    {
        if (button) _buttonScale = button.transform.localScale;
    }

    public void Interact(Player player)
    {
        if (_used) return;
        _used = true;
        Mats.Tint(button, Mats.Unlocked, 2.5f);
        if (button) button.transform.localScale = _buttonScale;
        Sfx.At(Sfx.Switch, transform.position, 1f, 0f);
        if (unlocksDoor) unlocksDoor.Unlock();
        if (!string.IsNullOrEmpty(hint)) HUD.Hint(hint, hintDuration);
        if (countsTowards) countsTowards.Progress();
        Activated?.Invoke();
    }

    private void Update()
    {
        if (!_used && button) // gentle pulse so switches are easy to spot
            button.transform.localScale = _buttonScale * (1f + Mathf.Sin(Time.time * 4f) * 0.08f);
    }
}
