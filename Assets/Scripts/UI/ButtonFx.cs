using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Menu button feedback: the label slides over and an accent bar grows while hovered or selected.</summary>
public class ButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public RectTransform label;
    public RectTransform accent;
    public float slide = 16f;

    private bool _hover, _selected;
    private float _t;

    public void OnPointerEnter(PointerEventData e) => _hover = true;
    public void OnPointerExit(PointerEventData e) => _hover = false;
    public void OnSelect(BaseEventData e) => _selected = true;
    public void OnDeselect(BaseEventData e) => _selected = false;

    private void OnDisable()
    {
        _hover = _selected = false;
        _t = 0f;
        Apply();
    }

    private void Update()
    {
        float target = _hover || _selected ? 1f : 0f;
        if (_t == target) return;
        _t = Mathf.MoveTowards(_t, target, Time.unscaledDeltaTime * 8f);
        Apply();
    }

    private void Apply()
    {
        float k = Mathf.SmoothStep(0f, 1f, _t);
        if (label) label.anchoredPosition = new Vector2(slide * k, label.anchoredPosition.y);
        if (accent) accent.localScale = new Vector3(1f, k, 1f);
    }
}
