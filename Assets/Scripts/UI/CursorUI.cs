using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CursorUI : MonoBehaviour
{
    [SerializeField, Min(0f)] private float _hideAfterIdleSeconds = 2f;

    private RectTransform _cursorTransform;
    public Canvas CursorCanvas { get; private set; }
    private Graphic _cursorGraphic;
    private int _normalSortingOrder;
    private Vector2 _lastMousePosition;
    private float _idleTime;
    private bool _cursorShown = true;

    private void Awake()
    {
        _cursorTransform = GetComponent<RectTransform>();
        CursorCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
        if (CursorCanvas == null)
        {
            enabled = false;
            return;
        }
        _normalSortingOrder = CursorCanvas.sortingOrder;

        _cursorGraphic = GetComponent<Graphic>();
        if (_cursorGraphic == null)
            _cursorGraphic = GetComponentInChildren<Graphic>(true);
        if (_cursorGraphic != null)
            _cursorGraphic.raycastTarget = false;

        _lastMousePosition = Mouse.current != null
            ? Mouse.current.position.ReadValue()
            : Vector2.zero;
    }

    private void OnEnable()
    {
        Canvas.willRenderCanvases += UpdateCursorPosition;
        Cursor.visible = false;
        _idleTime = 0f;
        _cursorShown = true;
        if (_cursorGraphic != null)
            _cursorGraphic.enabled = true;
    }

    private void OnDisable()
    {
        Canvas.willRenderCanvases -= UpdateCursorPosition;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (Mouse.current == null)
            return;

        var mousePosition = Mouse.current.position.ReadValue();

        if (mousePosition != _lastMousePosition)
        {
            _lastMousePosition = mousePosition;
            _idleTime = 0f;
            SetCursorShown(true);
            return;
        }

        if (IsMenuOrPaused())
        {
            _idleTime = 0f;
            SetCursorShown(true);
            return;
        }

        _idleTime += Time.unscaledDeltaTime;
        if (_idleTime >= _hideAfterIdleSeconds)
            SetCursorShown(false);
    }

    private void UpdateCursorPosition()
    {
        if (Mouse.current == null || CursorCanvas == null) return;

        // CanvasScaler has updated by this point, even if the menu has paused the game.
        var screenPosition = Mouse.current.position.ReadValue();
        var canvasRect = (RectTransform)CursorCanvas.transform;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                canvasRect, screenPosition, null, out var position))
            _cursorTransform.position = position;
    }

    private bool IsMenuOrPaused()
    {
        if (LoadingSceneManager.Instance != null && LoadingSceneManager.Instance.IsInMainMenu())
            return true;

        if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameMode.MainMenu)
            return true;

        return PauseManager.Instance != null && PauseManager.Instance.IsGamePaused;
    }

    private void SetCursorShown(bool shown)
    {
        if (_cursorShown == shown)
            return;

        _cursorShown = shown;
        if (_cursorGraphic != null)
            _cursorGraphic.enabled = shown;
    }

    public void SetAboveModal(bool enabled)
    {
        if (CursorCanvas != null)
            CursorCanvas.sortingOrder = enabled ? short.MaxValue : _normalSortingOrder;
    }
}
