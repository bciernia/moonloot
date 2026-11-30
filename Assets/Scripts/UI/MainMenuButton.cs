using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenuButton : Button
{
    private GameObject _focusRim;
    private TMP_Text _label;
    private Color _labelColor;

    protected override void OnEnable()
    {
        if (Application.isPlaying && _focusRim == null)
        {
            _label = GetComponentInChildren<TMP_Text>(true);
            _labelColor = _label.color;
            _focusRim = new GameObject("Focus rim", typeof(RectTransform));
            _focusRim.SetActive(false);
            var rect = (RectTransform)_focusRim.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            // Short edges leave the corners open, like the menu's pixel frames.
            AddEdge(rect, Vector2.zero, Vector2.right, new Vector2(7, 1), new Vector2(-7, 4));
            AddEdge(rect, Vector2.up, Vector2.one, new Vector2(7, -4), new Vector2(-7, -1));
            AddEdge(rect, Vector2.zero, Vector2.up, new Vector2(1, 7), new Vector2(4, -7));
            AddEdge(rect, Vector2.right, Vector2.one, new Vector2(-4, 7), new Vector2(-1, -7));
        }
        base.OnEnable();
    }

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        base.DoStateTransition(state, instant);
        if (_focusRim == null) return;

        _focusRim.SetActive(state == SelectionState.Highlighted || state == SelectionState.Selected);
        _label.color = state == SelectionState.Disabled ? new Color32(156, 162, 167, 255) : _labelColor;
    }

    private static void AddEdge(RectTransform parent, Vector2 from, Vector2 to, Vector2 min, Vector2 max)
    {
        var edge = new GameObject("Edge", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        edge.gameObject.layer = parent.parent.gameObject.layer;
        edge.raycastTarget = false;
        edge.color = new Color32(255, 207, 114, 255);
        var rect = edge.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = from;
        rect.anchorMax = to;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }
}
