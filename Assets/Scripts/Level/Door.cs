using UnityEngine;

/// <summary>Sliding door. Locked doors show red side lights; unlocking slides the panel up.</summary>
public class Door : MonoBehaviour
{
    [Tooltip("The part that slides.")]
    public Transform panel;
    [Tooltip("Side lights: red while locked, green once open.")]
    public Renderer[] lights;
    public Vector3 closedPosition;
    public Vector3 openPosition = new(0f, 5.95f, 0f);
    public float speed = 5f;
    public bool startOpen;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        if (startOpen) Unlock(true);
    }

    public void Unlock(bool silent = false)
    {
        if (IsOpen) return;
        IsOpen = true;
        foreach (var l in lights) Mats.Tint(l, Mats.Unlocked, 2f);
        if (!silent) Sfx.At(Sfx.Door, transform.position + Vector3.up * 2f, 1f, 0f);
    }

    private void Update()
    {
        var target = IsOpen ? openPosition : closedPosition;
        if (panel.localPosition != target)
            panel.localPosition = Vector3.MoveTowards(panel.localPosition, target, speed * Time.deltaTime);
    }
}
