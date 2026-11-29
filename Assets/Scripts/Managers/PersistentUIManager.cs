using UnityEngine;
using UnityEngine.UI;

public class PersistentMenuManager : Singleton<PersistentMenuManager>
{
    [SerializeField] private GameObject _mainMenuPanel;
    [SerializeField] private GameObject _optionsPanel;
    [SerializeField] private GameObject _loadPanel;

    public GameObject MainMenuPanel => _mainMenuPanel;
    public GameObject OptionsPanel => _optionsPanel;
    public GameObject LoadPanel => _loadPanel;
    public Canvas MenuCanvas { get; private set; }

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this || _mainMenuPanel == null)
            return;

        var canvas = _mainMenuPanel.GetComponentInParent<Canvas>(true);
        MenuCanvas = canvas != null ? canvas.rootCanvas : null;
        if (MenuCanvas == null || MenuCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            return;

        var scaler = MenuCanvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        // Keep the menu on the overlay layer. Lay out its panels inside the same
        // 16:9 area as the world camera, including while timeScale is zero.
        var root = MenuCanvas.transform;
        var panelCount = root.childCount;
        var frame = new GameObject("Menu Viewport", typeof(RectTransform));
        frame.layer = root.gameObject.layer;
        var rect = (RectTransform)frame.transform;
        rect.SetParent(root, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var fitter = frame.AddComponent<AspectRatioFitter>();
        fitter.aspectRatio = FixedAspectRatioManager.TargetAspectRatio;
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        // Moving the original children in order preserves their draw order and
        // all references held by buttons and the pause manager.
        for (var i = 0; i < panelCount; i++)
        {
            var child = root.GetChild(0);
            if (child is RectTransform panel)
            {
                var position = panel.anchoredPosition3D;
                panel.SetParent(rect, false);
                panel.anchoredPosition3D = position;
            }
            else
                child.SetParent(rect, false);
        }
    }
    
    public void HideAllPersistentPanels()
    {
        _mainMenuPanel.SetActive(false);
        _optionsPanel.SetActive(false);
        _loadPanel.SetActive(false);
    }
}
