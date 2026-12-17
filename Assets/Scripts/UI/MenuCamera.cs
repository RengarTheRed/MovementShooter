using UnityEngine;

/// <summary>Slow fly-through of the station behind the main menu (shots are set on the Station).</summary>
public class MenuCamera : MonoBehaviour
{
    public Station station;
    public Camera menuCamera;
    public AudioListener listener;
    public float shotLength = 9f;

    private float _t;
    private int _shot;

    public void SetActive(bool active)
    {
        menuCamera.enabled = active;
        listener.enabled = active;
        enabled = active;
        if (active) Apply();
    }

    private void Update()
    {
        _t += Time.unscaledDeltaTime;
        if (_t > shotLength)
        {
            _t = 0f;
            _shot = (_shot + 1) % Mathf.Max(1, station.menuShots.Count);
        }
        Apply();
    }

    private void Apply()
    {
        if (station == null || station.menuShots.Count == 0) return;
        var s = station.menuShots[_shot];
        float k = Mathf.SmoothStep(0f, 1f, _t / shotLength);
        transform.position = Vector3.Lerp(s.from, s.to, k);
        transform.rotation = Quaternion.LookRotation(s.lookAt - transform.position);
    }
}
