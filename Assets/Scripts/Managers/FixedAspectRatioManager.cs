using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class FixedAspectRatioManager : MonoBehaviour
{
    internal const float TargetAspectRatio = 16f / 9f;

    private Canvas _barsCanvas;
    private Image _firstBar;
    private Image _secondBar;
    private int _screenWidth;
    private int _screenHeight;
    private Rect _viewport;
    private Camera _lastMainCamera;
    private float _nextRefreshTime;
    private readonly HashSet<Canvas> _convertedCanvases = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        if (FindFirstObjectByType<FixedAspectRatioManager>() != null)
            return;

        var manager = new GameObject(nameof(FixedAspectRatioManager));
        DontDestroyOnLoad(manager);
        manager.AddComponent<FixedAspectRatioManager>();
    }

    private void Awake()
    {
        _barsCanvas = gameObject.AddComponent<Canvas>();
        _barsCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _barsCanvas.sortingOrder = short.MaxValue;
        gameObject.AddComponent<GraphicRaycaster>();

        _firstBar = CreateBar("First border");
        _secondBar = CreateBar("Second border");
    }

    private void LateUpdate()
    {
        if (Screen.width <= 0 || Screen.height <= 0)
            return;

        var resolutionChanged = _screenWidth != Screen.width || _screenHeight != Screen.height;
        if (resolutionChanged)
        {
            _screenWidth = Screen.width;
            _screenHeight = Screen.height;
            _viewport = CalculateViewport();
            UpdateBorders();
        }

        var mainCamera = Camera.main;
        if (!resolutionChanged && mainCamera == _lastMainCamera && Time.unscaledTime < _nextRefreshTime)
            return;

        _lastMainCamera = mainCamera;
        _nextRefreshTime = Time.unscaledTime + 0.2f;

        var cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var camera in cameras)
        {
            if (camera.targetTexture == null && camera.targetDisplay == 0 && camera.rect != _viewport)
                camera.rect = _viewport;
        }

        if (mainCamera == null)
            return;

        if (_viewport == new Rect(0f, 0f, 1f, 1f))
        {
            foreach (var convertedCanvas in _convertedCanvases)
            {
                if (convertedCanvas == null)
                    continue;

                convertedCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                convertedCanvas.worldCamera = null;
            }

            _convertedCanvases.Clear();
            return;
        }

        var menuCanvas = PersistentMenuManager.Instance != null ? PersistentMenuManager.Instance.MenuCanvas : null;
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var canvas in canvases)
        {
            if (!canvas.isRootCanvas || canvas == _barsCanvas || canvas.targetDisplay != 0)
                continue;

            if (menuCanvas != null && canvas.transform.IsChildOf(menuCanvas.transform))
                continue;

            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                // The dedicated pointer canvas uses the same screen coordinates as UI input.
                if (canvas.GetComponentInChildren<CursorUI>(true) != null)
                    continue;

                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = mainCamera;
                _convertedCanvases.Add(canvas);
            }
            else if (canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == null)
            {
                canvas.worldCamera = mainCamera;
            }
        }
    }

    private static Rect CalculateViewport()
    {
        var screenAspect = (float)Screen.width / Screen.height;
        if (screenAspect > TargetAspectRatio)
        {
            var width = TargetAspectRatio / screenAspect;
            return new Rect((1f - width) * 0.5f, 0f, width, 1f);
        }

        var height = screenAspect / TargetAspectRatio;
        return new Rect(0f, (1f - height) * 0.5f, 1f, height);
    }

    private Image CreateBar(string name)
    {
        var bar = new GameObject(name, typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(transform, false);
        var image = bar.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = true;
        return image;
    }

    private void UpdateBorders()
    {
        var verticalBorders = _viewport.width < 0.999f;
        _firstBar.gameObject.SetActive(verticalBorders || _viewport.height < 0.999f);
        _secondBar.gameObject.SetActive(_firstBar.gameObject.activeSelf);

        if (verticalBorders)
        {
            SetBar(_firstBar, Vector2.zero, new Vector2(_viewport.xMin, 1f));
            SetBar(_secondBar, new Vector2(_viewport.xMax, 0f), Vector2.one);
        }
        else
        {
            SetBar(_firstBar, Vector2.zero, new Vector2(1f, _viewport.yMin));
            SetBar(_secondBar, new Vector2(0f, _viewport.yMax), Vector2.one);
        }
    }

    private static void SetBar(Image image, Vector2 minimum, Vector2 maximum)
    {
        var rect = image.rectTransform;
        rect.anchorMin = minimum;
        rect.anchorMax = maximum;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
