using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class UIManager : MonoBehaviour
{
    private PlayerInput _playerInput;

    [Header("Stats")]
    [SerializeField] private PlayerStatsSO _playerStatsSo;

    [Header("Bars")]
    [SerializeField] private Image _healthBar;
    [SerializeField] private Image _levelBar;

    [Header("Text")]
    [SerializeField] private TextMeshProUGUI _healthTMP;
    [SerializeField] private TextMeshProUGUI _levelTMP;

    [Header("Crystal currency")]
    [SerializeField] private TextMeshProUGUI AullaCrystalTMP;
    [SerializeField] private TextMeshProUGUI UdrosCrystalTMP;

    [Header("Equipment Panel")]
    [SerializeField] private Image _healthBarEq;
    [SerializeField] private Image _manaBarEq;
    [SerializeField] private TextMeshProUGUI _healthTMPEq;
    [SerializeField] private TextMeshProUGUI _manaTMPEq;
    
    [Header("Skill buttons")]
    [SerializeField] private TextMeshProUGUI _skill1KeyText;
    [SerializeField] private TextMeshProUGUI _skill2KeyText;
    [SerializeField] private TextMeshProUGUI _dashKeyText;
    [SerializeField] private TextMeshProUGUI _quickItem1KeyText;
    [SerializeField] private TextMeshProUGUI _quickItem2KeyText;

    [Header("Interaction button")]
    [SerializeField] private TextMeshProUGUI _interactionKeyText;

    [Header("Tab menu manager")]
    [SerializeField] private GameObject _gameMenu;
    
    [Header("Task table")]
    [SerializeField] private GameObject _taskTablePanel;
    
    [Header("Player Game UI")]
    [SerializeField] private GameObject _mainGamePanel;
    [SerializeField] private GameObject _equippedPanel;

    [Header("Day Night Timer")] 
    // [SerializeField] private GameObject _dayNightContainer;
    // [SerializeField] private Image _dayNightTimerImage;
    // [SerializeField] private Sprite[] _timeSprites;
    // [SerializeField] private float _transitionDuration = 0.5f;

    [Header("Info panel")] 
    [SerializeField] private TextMeshProUGUI _nightNumber;

    [Header("Day night panels")] 
    [SerializeField] private GameObject _startNightPanel;
    [SerializeField] private GameObject _nightSummaryPanel;
    
    [Header("Night selection")]
    [SerializeField] private Transform _nightOptionsContainer;
    [SerializeField] private NightOptionUI _nightOptionPrefab;
    [SerializeField] private TextMeshProUGUI _nightStartPanelNumber;
    
    [Header("Boss night panel")]
    [SerializeField] private GameObject _bossFightPanel;
    [SerializeField] private TextMeshProUGUI _bossNameTMP;
    [SerializeField] private TextMeshProUGUI _bossDescriptionTMP;
    [SerializeField] private Image _bossImage;
    [SerializeField] private Button _bossNightButton;

    [Header("Night summary panel")] 
    [SerializeField] private GameObject _bonusesSummaryPanel;
    [SerializeField] private GameObject _levelSummaryPanel;
    [SerializeField] private GameObject _summaryInfoObject;
    [SerializeField] private GameObject _exitSummaryBtn;

    
    [Header("Horde info")]
    [SerializeField] private GameObject _hordeInfoContainer;
    [SerializeField] private GameObject _waveInfoContainer;
    [SerializeField] private GameObject _endlessWaveInfoContainer;
    [SerializeField] private GameObject _endlessWaveInfoTMP;
    [SerializeField] private TextMeshProUGUI _enemyTMP;
    [SerializeField] private TextMeshProUGUI _waveNumberTMP;
    [SerializeField] private TextMeshProUGUI _nextWaveTMP;
    [SerializeField] private TextMeshProUGUI _timerTMP;
    [SerializeField] private TextMeshProUGUI _objectiveTMP;

    [Header("Choose npc buttons")] 
    [SerializeField] private NpcDatabase _npcDatabase;
    [SerializeField] private Transform _npcContainer;
    [SerializeField] private GameObject _npcButtonPrefab;

    [Header("Hero selection after mission selection")]
    [SerializeField] private GameObject _heroSelectionPanel;
    [SerializeField] private Transform _heroSelectionContainer;
    [SerializeField] private CharacterOptionUI _heroOptionCardPrefab;
    
    [Header("Night selection")]
    [SerializeField] private TextMeshProUGUI _nightTitle;
    [SerializeField] private TextMeshProUGUI _nightObjective;
    [SerializeField] private Image _nightObjectiveImage;
    [SerializeField] private TextMeshProUGUI _mutation;
    [SerializeField] private Image _mutationImage;
    [SerializeField] private TextMeshProUGUI _locationName;
    [SerializeField] private GameObject _nightRewardContainer;
    [SerializeField] private RewardElement _nightRewardPrefab;

    [SerializeField] private Image _nightPreviewImage;

    [SerializeField] private float _nightSelectionDelay = 0.5f;
    [SerializeField] private float _cardTransitionDuration = 0.55f;
    [SerializeField] private float _cardTransitionDistance = 1600f;
    [SerializeField] private float _locationCardSpinTurns = 1.25f;
    
    [Header("Moon objective")]
    [SerializeField] private Image _moonObjectiveImageFinished;
    [SerializeField] private TextMeshProUGUI _moonObjectiveText;
    
    [Header("Minimap")]
    [SerializeField] private GameObject _minimapContainer;

    [Header("Full Map")]
    [SerializeField] private GameObject _mapPanel;
    [SerializeField] private RawImage _fullMapImage;
    
    [Header("Find Portal")]
    [SerializeField] private RectTransform _findPortalPanel;
    [SerializeField] private float _findPortalStartX = 600f;
    [SerializeField] private float _findPortalTargetX = 0f;
    [SerializeField] private float _findPortalSlideDuration = 0.5f;

    private Coroutine _findPortalCoroutine;
    
    private float _waveTime;
    private bool _isTimerActive;

    private float _clockTimer = 0f;
    private bool _isTransition = false;
    private float _mainFrameDuration;
    private int _currentClockIndex = 0;
    private DayNightCycle _dayNightCycle;
    
    private InputAction _equipmentAction;
    private InputAction _skillsAction;
    private InputAction _journalAction;
    private InputAction _menuAction;
    private InputAction _mapAction;

    private Camera _fullMapCamera;
    private MinimapFollow _minimapFollow;
    private Vector3 _minimapCameraOriginalPosition;
    private float _minimapCameraOriginalSize;
    private float _minimapCameraOriginalAspect;
    private int _minimapCameraOriginalCullingMask;
    private RenderTexture _minimapCameraOriginalTargetTexture;
    private RenderTexture _fullMapRenderTexture;
    private bool _minimapFollowWasEnabled;
    private bool _mapPanelLayoutSaved;
    private Vector2 _mapPanelOriginalOffsetMin, _mapPanelOriginalOffsetMax;
    private Vector2 _mapPanelParentSize;
    private float _mapPanelAspect;

    private float _displayedHp;
    private float _displayedExp;
    private VillageNpcRuntime _selectedNPC;

    private bool _portalSpawned;
    private bool _playerHudVisibilityCached;
    private bool _mainGamePanelWasVisible;
    private bool _equippedPanelWasVisible;
    
    private Coroutine _objectiveFlashRoutine;
    private Color _objectiveOriginalColor;
    private bool _objectiveColorCached;
    
    private GameObject MainMenuPanel =>
        PersistentMenuManager.Instance.MainMenuPanel;

    private GameObject OptionsPanel =>
        PersistentMenuManager.Instance.OptionsPanel;

    private GameObject LoadPanel =>
        PersistentMenuManager.Instance.LoadPanel;
    
    private int _lastLevel;
    private int _selectedNightIndex = -1;
    
    private void Awake()
    {
        var childTexts = GetComponentsInChildren<TextMeshProUGUI>(true);
        if (AullaCrystalTMP == null)
            AullaCrystalTMP = childTexts.FirstOrDefault(text => text.name == "AullaCrystalTMP");
        if (UdrosCrystalTMP == null)
            UdrosCrystalTMP = childTexts.FirstOrDefault(text => text.name == "UdrosCrystalTMP");

        if (_playerStatsSo != null)
        {
            _displayedHp = _playerStatsSo.HP;
            _displayedExp = _playerStatsSo.Exp;
        }
        _lastLevel = _playerStatsSo != null ? _playerStatsSo.Level : 1;
    }
    
    private void Start()
    {
        SetNightSummaryVisible(false);

        if (_mapPanel != null)
            _mapPanel.SetActive(false);

        LocalizeSummaryControls();

        if (_heroSelectionPanel != null)
        {
            _heroSelectionPanel.SetActive(false);
        }

        _dayNightCycle = FindAnyObjectByType<DayNightCycle>();
        // _dayNightCycle.OnDayStarted += ResetClock;
        _dayNightCycle.HordeAttack += ShowStartNightPanel;
        HordeManager.OnHordeStarted += SetupHordeUI;
        HordeManager.OnHordeFinished += ShowSummaryPanel;
        HordeManager.OnExitSpawned += OnPortalSpawned;
        HordeManager.OnExitRemoved += OnPortalRemoved;
        HordeManager.OnEndlessStarted += ShowEndlessUI;

        
        BindPlayerContext(Player.Instance);

        UpdateKeyTexts();
        UpdatePlayerUI(force: true);
        
        //_playerStatsSo.ResetBonuses();
        UpdateStatsPanel();
        // InitializeClock();

        RefreshMoonObjective();

        var inventory = InventoryController.Instance;
        if (inventory != null)
            UpdateCrystalAmounts(inventory.inventoryData.AullaCrystals, inventory.inventoryData.UdrosCrystals);

        HordeManager.Instance.OnObjectiveProgressChanged += UpdateMoonObjectiveUI;
        
        RefreshMinimapVisibility();
        RefreshHordeInfoVisibility();
        
        if (_findPortalPanel == null)
            return;

        var position = _findPortalPanel.anchoredPosition;

        position.x = _findPortalStartX;

        _findPortalPanel.anchoredPosition = position;
        _findPortalPanel.gameObject.SetActive(false);
    }

    public void UpdateCrystalAmounts(int aullaAmount, int udrosAmount)
    {
        if (AullaCrystalTMP != null)
            AullaCrystalTMP.text = aullaAmount.ToString();

        if (UdrosCrystalTMP != null)
            UdrosCrystalTMP.text = udrosAmount.ToString();
    }

    private void ShowEndlessUI()
    {
        SetWaveModeUI(true);
        _waveNumberTMP.text = LocalizationManager.Instance?.Translate("ENDLESS") ?? "ENDLESS";
        _nextWaveTMP.text = "";
    }

    private void OnPortalSpawned(Transform exitTransform)
    {
        _portalSpawned = true;

        ShowFindPortal();        
        UpdateMoonObjectiveUI(HordeManager.Instance.CurrentObjectiveProgress, HordeManager.Instance.CurrentObjectiveTarget);
    }

    private void OnPortalRemoved()
    {
        _portalSpawned = false;

        RefreshMoonObjective();
    }

    private void OnDestroy()
    {
        UnregisterInputCallbacks();
        CloseFullMap();
        HordeManager.OnHordeStarted -= SetupHordeUI;
        HordeManager.OnHordeFinished -= ShowSummaryPanel;
        HordeManager.OnExitSpawned -= OnPortalSpawned;
        HordeManager.OnExitRemoved -= OnPortalRemoved;
        HordeManager.OnEndlessStarted -= ShowEndlessUI;

        if (HordeManager.Instance != null)
        {
            HordeManager.Instance.OnObjectiveProgressChanged -= UpdateMoonObjectiveUI;
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
#pragma warning disable UDR0004
        GameManager.OnGameModeChanged += OnGameModeChanged;
#pragma warning restore UDR0004
        HordeManager.OnHordeFinished += UpdateNightUI;
        PlayerExp.OnLevelUp += HandleLevelUp;

    }

    private void OnDisable()
    {
        ResetObjectiveFlash();
        CloseFullMap();
        GameManager.OnGameModeChanged -= OnGameModeChanged;
        HordeManager.OnHordeFinished -= UpdateNightUI;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        PlayerExp.OnLevelUp -= HandleLevelUp;

    }

    private void OnSceneLoaded(Scene arg0, LoadSceneMode arg1)
    {
        SetNightSummaryVisible(false);
        ResetObjectiveFlash();
        CloseFullMap();
        RefreshMinimapVisibility();
        RefreshHordeInfoVisibility();
        SetWaveModeUI(HordeManager.Instance != null && HordeManager.Instance.IsEndlessStarted);
        
        if (GameManager.Instance.CurrentMode == GameMode.MainMenu)
        {
            HidePersistentGameplayUI();
        }
    }

    public void BindPlayerContext(Player player)
    {
        UnregisterInputCallbacks();
        _playerInput = player != null
            ? player.GetComponent<PlayerInput>()
            : FindAnyObjectByType<PlayerInput>();

        if (_playerInput == null || _playerInput.actions == null)
            return;

        CacheInputActions();
        EnableInputActions();
        RegisterInputCallbacks();
        UpdateKeyTexts();
    }

    public void SetPlayerHudVisible(bool visible)
    {
        if (_mainGamePanel == null && _equippedPanel == null)
            return;

        if (!visible)
        {
            if (!_playerHudVisibilityCached)
            {
                _mainGamePanelWasVisible = _mainGamePanel != null && _mainGamePanel.activeSelf;
                _equippedPanelWasVisible = _equippedPanel != null && _equippedPanel.activeSelf;
                _playerHudVisibilityCached = true;
            }

            if (_mainGamePanel != null) _mainGamePanel.SetActive(false);
            if (_equippedPanel != null) _equippedPanel.SetActive(false);
            return;
        }

        if (!_playerHudVisibilityCached)
            return;

        if (_mainGamePanel != null) _mainGamePanel.SetActive(_mainGamePanelWasVisible);
        if (_equippedPanel != null) _equippedPanel.SetActive(_equippedPanelWasVisible);
        _playerHudVisibilityCached = false;
    }

    private void HidePersistentGameplayUI()
    {
        if (_hordeInfoContainer != null)
            _hordeInfoContainer.SetActive(false);

        SetNightSummaryVisible(false);

        if (_startNightPanel != null)
            _startNightPanel.SetActive(false);
    }

    private void SetNightSummaryVisible(bool visible)
    {
        if (_nightSummaryPanel == null)
            return;

        // Existing prefabs reference the inner Panel. Its parent is the
        // full-screen background, which must be hidden with the content.
        var content = _nightSummaryPanel.transform;
        var root = content;
        if (content.parent != null && content.parent.name == "SummaryNightPanel")
            root = content.parent;
        else if (content.name == "SummaryNightPanel")
            content = content.Find("Panel");

        if (visible)
        {
            if (content != null)
                content.gameObject.SetActive(true);
            root.gameObject.SetActive(true);
        }
        else
        {
            root.gameObject.SetActive(false);
            if (content != null && content != root)
                content.gameObject.SetActive(false);
        }
    }
    
    private void HandleLevelUp(int obj)
    {
        _displayedExp = 0;
    }

    private void OnGameModeChanged(GameMode mode)
    {
        var isLocation = mode == GameMode.Location;
        
        _mainGamePanel.SetActive(isLocation);
        _equippedPanel.SetActive(isLocation);
        // _dayNightTimerImage.gameObject.SetActive(isLocation);
        
        RefreshMinimapVisibility();
        RefreshHordeInfoVisibility();
        
        CloseAllPanels();
    }

    #region Input System Setup
    private void CacheInputActions()
    {
        if (_playerInput == null || _playerInput.actions == null)
            return;

        var map = _playerInput.actions;
        _equipmentAction = map.FindAction("Equipment", false);
        _skillsAction = map.FindAction("Skills", false);
        _journalAction = map.FindAction("Journal", false);
        _menuAction = map.FindAction("Main menu", false);
        _mapAction = map.FindAction("Map", false);
    }

    private void EnableInputActions()
    {
        if (_playerInput != null && _playerInput.actions != null && !_playerInput.actions.enabled)
            _playerInput.actions.Enable();
    }

    private void RegisterInputCallbacks()
    {
        if (_equipmentAction != null) _equipmentAction.performed += OnEquipmentPressed;
        if (_skillsAction != null) _skillsAction.performed += OnSkillsPressed;
        if (_journalAction != null) _journalAction.performed += OnJournalPressed;
        if (_menuAction != null) _menuAction.performed += OnMenuPressed;
        if (_mapAction != null) _mapAction.performed += OnMapPressed;
    }

    private void UnregisterInputCallbacks()
    {
        if (_equipmentAction != null) _equipmentAction.performed -= OnEquipmentPressed;
        if (_skillsAction != null) _skillsAction.performed -= OnSkillsPressed;
        if (_journalAction != null) _journalAction.performed -= OnJournalPressed;
        if (_menuAction != null) _menuAction.performed -= OnMenuPressed;
        if (_mapAction != null) _mapAction.performed -= OnMapPressed;
    }
    #endregion

    private void Update()
    {
        RefreshFullMapPanelSize();
        UpdatePlayerUI();
        // UpdateClock();
        UpdateHordeUI();
        
        if (_gameMenu.activeSelf)
        {
            UpdateStatsPanel();
        }
    }

    #region UI Update
    private void UpdatePlayerUI(bool force = false)
    {
        if (_playerStatsSo == null) return;

        if (_playerStatsSo.Level > _lastLevel)
        {
            _displayedExp = _playerStatsSo.Exp;
            _lastLevel = _playerStatsSo.Level;
        }
        
        _displayedHp = Mathf.MoveTowards(_displayedHp, _playerStatsSo.HP, 100f * Time.unscaledDeltaTime);
        _displayedExp = Mathf.MoveTowards(_displayedExp, _playerStatsSo.Exp, 100f * Time.unscaledDeltaTime);

        var maxHpWithBonuses = _playerStatsSo.GetMaxHp();
        
        var hpRatio = _displayedHp / maxHpWithBonuses;
        var expRatio = _displayedExp / _playerStatsSo.NextLevelExp;
        
        _healthBar.fillAmount = hpRatio;
        _healthBarEq.fillAmount = hpRatio;
        _levelBar.fillAmount = expRatio;
        
        _healthTMP.text =
            $"{FormatNumber(_displayedHp)}/{FormatNumber(maxHpWithBonuses)}";

        _healthTMPEq.text =
            $"{FormatNumber(_displayedHp)}/{FormatNumber(maxHpWithBonuses)}";
        
        _levelTMP.text =
            $"Lv. {_playerStatsSo.Level} | {FormatNumber(_displayedExp)}/{FormatNumber(_playerStatsSo.NextLevelExp)}";
    }
    #endregion
    
    private string FormatNumber(float value)
    {
        if (value >= 1_000_000_000)
            return $"{value / 1_000_000_000f:0.#}B";

        if (value >= 1_000_000)
            return $"{value / 1_000_000f:0.#}M";

        if (value >= 1_000)
            return $"{value / 1_000f:0.#}K";

        return Mathf.RoundToInt(value).ToString();
    }

    #region Input Callbacks
    private void OnEquipmentPressed(InputAction.CallbackContext ctx) => OpenCloseEquipmentPanel(0);
    private void OnSkillsPressed(InputAction.CallbackContext ctx) => OpenCloseTabPanel(1);
    private void OnJournalPressed(InputAction.CallbackContext ctx) => OpenCloseTabPanel(2);
    private void OnMenuPressed(InputAction.CallbackContext ctx) => HandleEscapePressed();
    private void OnMapPressed(InputAction.CallbackContext ctx) => ToggleFullMap();
    #endregion

    #region Menu & Panels
    private void OpenCloseEquipmentPanel(int tabIndex)
    {
        if (ShopManager.Instance != null && ShopManager.Instance.ShopPanel != null)
            ShopManager.Instance.ShopPanel.SetActive(false);

        InventoryController.Instance.ResetSelectedItem();
        OpenCloseTabPanel(tabIndex);
    }

    private void OpenCloseTabPanel(int tabIndex)
    {
        var isPanelActive = _gameMenu.activeSelf;

        _gameMenu.SetActive(!isPanelActive);

        //Tylko kiedy wchodzimy do panelu ze skillami
        if (tabIndex == 2)
        {
            foreach(var btn in FindObjectsOfType<UISkillBtn>())
            {
                btn.RefreshState();
            }
        }
        
        if (!isPanelActive)
        {
            TabMenuManager.Instance.SwitchToTab(tabIndex);
            PauseManager.Instance.RequestPause();
        }
        else
        {
            PauseManager.Instance.ReleasePause();
        }
    }

    private void HandleEscapePressed()
    {
        if (_mapPanel != null && _mapPanel.activeSelf)
        {
            CloseFullMap();
            return;
        }

        if (DialogueManager.Instance != null && DialogueManager.Instance.IsInDialogue())
            return;

        if (TryCloseAnyPanel())
            return;
            
        OpenClosePanel(MainMenuPanel);
    }

    private bool TryCloseAnyPanel()
    {
        GameObject[] panels = { _gameMenu, OptionsPanel, _taskTablePanel, LoadPanel, MainMenuPanel };

        foreach (var panel in panels)
        {
            if (!panel.activeSelf) continue;
            
            panel.SetActive(false);

            if (panel == _gameMenu || panel == _taskTablePanel)
                PauseManager.Instance.ReleasePause();

            if (panel == OptionsPanel)
                UpdateKeyTexts();

            return true;
        }

        return false;
    }
    private void CloseAllPanels()
    {
        CloseFullMap();
        GameObject[] panels = { _gameMenu, OptionsPanel, _taskTablePanel, LoadPanel, MainMenuPanel };

        foreach (var panel in panels)
        {
            if (panel.activeSelf)
            {
                panel.SetActive(false);
            }
        }
    }

    private void OpenClosePanel(GameObject panel)
    {
        panel.SetActive(!panel.activeSelf);
    }

    private void ToggleFullMap()
    {
        if (_mapPanel == null)
            return;

        if (_mapPanel.activeSelf)
        {
            CloseFullMap();
            return;
        }

        if (DialogueManager.Instance != null && DialogueManager.Instance.IsInDialogue())
            return;

        if (!IsOnHordeMap())
        {
            if (ToastrPanelManager.Instance != null)
                ToastrPanelManager.Instance.Show("The map is only available on horde maps.");
            return;
        }

        _mapPanel.SetActive(true);
        Canvas.ForceUpdateCanvases();
        StretchFullMapImageToPanel();
        PrepareFullMapCamera();

        if (_fullMapImage != null && _fullMapCamera != null)
            _fullMapImage.texture = _fullMapCamera.targetTexture;
    }

    private bool IsOnHordeMap()
    {
        var hordeManager = HordeManager.Instance;
        if (hordeManager == null || !hordeManager.IsNightRunning)
            return false;

        var sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == "START_MAP")
            return true;

        return hordeManager.CurrentNightLocation != null &&
               hordeManager.CurrentNightLocation.ContainsScene(sceneName);
    }

    private void StretchFullMapImageToPanel()
    {
        if (_mapPanel == null)
            return;

        if (_fullMapImage == null)
        {
            _fullMapImage = _mapPanel.GetComponent<RawImage>() ??
                            _mapPanel.GetComponentInChildren<RawImage>(true);
        }

        if (_fullMapImage == null)
            return;

        var imageRect = _fullMapImage.rectTransform;
        var panelRect = _mapPanel.transform as RectTransform;
        if (imageRect == null || panelRect == null || imageRect == panelRect)
            return;

        if (imageRect.parent != panelRect)
        {
            imageRect.SetParent(panelRect, false);
            imageRect.SetAsFirstSibling();
        }

        imageRect.anchorMin = Vector2.zero;
        imageRect.anchorMax = Vector2.one;
        imageRect.pivot = new Vector2(0.5f, 0.5f);
        imageRect.offsetMin = Vector2.zero;
        imageRect.offsetMax = Vector2.zero;
        _fullMapImage.uvRect = new Rect(0f, 0f, 1f, 1f);
        Canvas.ForceUpdateCanvases();
    }

    private void PrepareFullMapCamera()
    {
        if (_fullMapImage == null && _mapPanel != null)
        {
            _fullMapImage = _mapPanel.GetComponent<RawImage>() ??
                            _mapPanel.GetComponentInChildren<RawImage>(true);
        }

        var mapCameras = FindObjectsByType<Camera>(FindObjectsSortMode.None)
            .Where(camera => camera != null &&
                camera.targetTexture != null &&
                camera.targetTexture.name.IndexOf("Minimap", StringComparison.OrdinalIgnoreCase) >= 0)
            .ToArray();
        _fullMapCamera = mapCameras.FirstOrDefault(camera => camera.GetComponent<MinimapFollow>() != null)
                         ?? mapCameras.FirstOrDefault();

        if (_fullMapCamera == null)
        {
            Debug.LogWarning("Full map could not find a camera rendering to the minimap texture.", this);
            return;
        }

        if (_fullMapImage == null)
        {
            Debug.LogWarning("Assign a RawImage for the full map display.", this);
            return;
        }

        _minimapCameraOriginalPosition = _fullMapCamera.transform.position;
        _minimapCameraOriginalSize = _fullMapCamera.orthographicSize;
        _minimapCameraOriginalAspect = _fullMapCamera.aspect;
        _minimapCameraOriginalCullingMask = _fullMapCamera.cullingMask;
        _minimapCameraOriginalTargetTexture = _fullMapCamera.targetTexture;
        _minimapFollow = _fullMapCamera.GetComponent<MinimapFollow>();
        _minimapFollowWasEnabled = _minimapFollow != null && _minimapFollow.enabled;

        // The minimap has its own world-space map sprite on the minimap layer.
        // Its bounds, rather than the scene's tilemaps, define the displayed map.
        var mapSprite = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
            .Where(renderer => renderer != null && renderer.enabled && renderer.sprite != null &&
                               renderer.gameObject.activeInHierarchy &&
                               (_minimapCameraOriginalCullingMask & (1 << renderer.gameObject.layer)) != 0 &&
                               renderer.gameObject.scene == SceneManager.GetActiveScene())
            .OrderByDescending(renderer => renderer.bounds.size.x * renderer.bounds.size.y)
            .FirstOrDefault();

        if (mapSprite == null)
        {
            Debug.LogWarning("Full map could not find a map sprite on the minimap camera layers.", this);
            _fullMapCamera = null;
            return;
        }

        var bounds = mapSprite.bounds;
        if (_minimapFollow != null)
            _minimapFollow.enabled = false;

        // Render the world bounds tightly into the texture. RawImage then stretches
        // that complete texture to its own RectTransform, matching the panel width.
        var mapAspect = Mathf.Max(0.1f, bounds.size.x / Mathf.Max(0.01f, bounds.size.y));
        FitFullMapPanel(mapAspect);

        // Match the render texture and camera viewport to the map Image's shape.
        // Use the map's aspect ratio here, not the panel's. This prevents empty
        // margins around the map; the RawImage stretches it to the panel shape.
        const int renderTextureLongSide = 1024;
        var textureWidth = mapAspect >= 1f
            ? renderTextureLongSide
            : Mathf.RoundToInt(renderTextureLongSide * mapAspect);
        var textureHeight = mapAspect >= 1f
            ? Mathf.RoundToInt(renderTextureLongSide / mapAspect)
            : renderTextureLongSide;
        textureWidth = Mathf.Max(128, textureWidth);
        textureHeight = Mathf.Max(128, textureHeight);

        _fullMapRenderTexture = new RenderTexture(textureWidth, textureHeight, 24, RenderTextureFormat.ARGB32)
        {
            name = "Full Map Runtime Texture"
        };
        _fullMapRenderTexture.Create();
        _fullMapCamera.targetTexture = _fullMapRenderTexture;
        _fullMapCamera.aspect = mapAspect;
        _fullMapCamera.cullingMask = _minimapCameraOriginalCullingMask;
        _fullMapCamera.orthographicSize = Mathf.Max(0.01f, bounds.extents.y);

        var cameraPosition = _fullMapCamera.transform.position;
        cameraPosition.x = bounds.center.x;
        cameraPosition.y = bounds.center.y;
        _fullMapCamera.transform.position = cameraPosition;
    }

    private void FitFullMapPanel(float aspect)
    {
        if (_mapPanel == null || !(_mapPanel.transform is RectTransform panel) ||
            !(panel.parent is RectTransform parent))
            return;

        if (!_mapPanelLayoutSaved)
        {
            _mapPanelOriginalOffsetMin = panel.offsetMin;
            _mapPanelOriginalOffsetMax = panel.offsetMax;
            _mapPanelLayoutSaved = true;
        }

        _mapPanelAspect = aspect;
        _mapPanelParentSize = parent.rect.size;
        panel.offsetMin = _mapPanelOriginalOffsetMin;
        panel.offsetMax = _mapPanelOriginalOffsetMax;

        var available = panel.rect.size;
        if (available.x <= 0f || available.y <= 0f)
            return;

        var size = available.x / available.y > aspect
            ? new Vector2(available.y * aspect, available.y)
            : new Vector2(available.x, available.x / aspect);
        var inset = (available - size) * 0.5f;
        panel.offsetMin = _mapPanelOriginalOffsetMin + inset;
        panel.offsetMax = _mapPanelOriginalOffsetMax - inset;
    }

    private void RefreshFullMapPanelSize()
    {
        if (!_mapPanelLayoutSaved || _mapPanel == null || !_mapPanel.activeInHierarchy ||
            !(_mapPanel.transform.parent is RectTransform parent))
            return;

        if (parent.rect.size != _mapPanelParentSize)
            FitFullMapPanel(_mapPanelAspect);
    }

    private void CloseFullMap()
    {
        if (_mapPanelLayoutSaved && _mapPanel != null && _mapPanel.transform is RectTransform panelRect)
        {
            panelRect.offsetMin = _mapPanelOriginalOffsetMin;
            panelRect.offsetMax = _mapPanelOriginalOffsetMax;
        }
        _mapPanelLayoutSaved = false;

        if (_fullMapCamera != null)
        {
            _fullMapCamera.transform.position = _minimapCameraOriginalPosition;
            _fullMapCamera.orthographicSize = _minimapCameraOriginalSize;
            _fullMapCamera.aspect = _minimapCameraOriginalAspect;
            _fullMapCamera.cullingMask = _minimapCameraOriginalCullingMask;
            _fullMapCamera.targetTexture = _minimapCameraOriginalTargetTexture;
        }

        if (_minimapFollow != null)
            _minimapFollow.enabled = _minimapFollowWasEnabled;

        _fullMapCamera = null;
        _minimapFollow = null;

        if (_fullMapRenderTexture != null)
        {
            if (_fullMapImage != null && _fullMapImage.texture == _fullMapRenderTexture)
                _fullMapImage.texture = null;

            _fullMapRenderTexture.Release();
            Destroy(_fullMapRenderTexture);
            _fullMapRenderTexture = null;
        }
        _minimapCameraOriginalTargetTexture = null;

        if (_mapPanel != null)
            _mapPanel.SetActive(false);
    }
    #endregion

    private void UpdateKeyTexts()
    {
        if (_playerInput == null) return;

        var map = _playerInput.actions;
        _skill1KeyText.text = map["Skill1"]?.GetBindingDisplayString().ToUpperInvariant();
        _skill2KeyText.text = map["Skill2"]?.GetBindingDisplayString().ToUpperInvariant();
        _dashKeyText.text = map["Dash"].GetBindingDisplayString().ToUpperInvariant();
        _quickItem1KeyText.text = map["QuickItem1"]?.GetBindingDisplayString().ToUpperInvariant();
        _quickItem2KeyText.text = map["QuickItem2"]?.GetBindingDisplayString().ToUpperInvariant();
        _interactionKeyText.text = map["Interaction"]?.GetBindingDisplayString().ToUpperInvariant();
    }
    
    #region Day/Night Timer
    // private void InitializeClock()
    // {
    //     if (_dayNightCycle == null || _timeSprites.Length == 0)
    //         return;
    //
    //     var spriteCount = _timeSprites.Length;
    //
    //     var mainFrames = (spriteCount + 1) / 2;
    //     var transitions = spriteCount / 2;
    //
    //     var totalTransitionTime = transitions * _transitionDuration;
    //
    //     _mainFrameDuration = (_dayNightCycle.dayDuration - totalTransitionTime) / mainFrames;
    //
    //     _currentClockIndex = 0;
    //     _clockTimer = 0f;
    //     _isTransition = false;
    //
    //     _dayNightTimerImage.sprite = _timeSprites[0];
    // }
    
    // private void UpdateClock()
    // {
    //     if (_timeSprites.Length == 0)
    //         return;
    //
    //     if (GameManager.Instance.CurrentMode == GameMode.MainMenu)
    //         return;
    //     
    //     _clockTimer += Time.deltaTime;
    //
    //     if (!_isTransition)
    //     {
    //         if (_clockTimer >= _mainFrameDuration)
    //         {
    //             _clockTimer = 0f;
    //
    //             if (_currentClockIndex + 1 < _timeSprites.Length)
    //             {
    //                 _currentClockIndex++; 
    //                 _dayNightTimerImage.sprite = _timeSprites[_currentClockIndex];
    //
    //                 _isTransition = true;
    //             }
    //         }
    //     }
    //     else
    //     {
    //         if (_clockTimer >= _transitionDuration)
    //         {
    //             _clockTimer = 0f;
    //
    //             if (_currentClockIndex + 1 < _timeSprites.Length)
    //             {
    //                 _currentClockIndex++; 
    //                 _dayNightTimerImage.sprite = _timeSprites[_currentClockIndex];
    //             }
    //
    //             _isTransition = false;
    //         }
    //     }
    // }
    
    // private void ResetClock()
    // {
    //     _currentClockIndex = 0;
    //     _clockTimer = 0f;
    //     _isTransition = false;
    //
    //     _dayNightTimerImage.sprite = _timeSprites[0];
    // }
    #endregion

    private void UpdateNightUI(int night)
    {
        _nightNumber.text = $"{night}";
    }

    private void ShowSummaryPanel(int night)
    {
        SetNightSummaryVisible(true);
        if (NpcRescuedCount() > 0) ApplyNpcBonuses();
        PauseManager.Instance.RequestPause();
        _exitSummaryBtn.SetActive(false);
        StartCoroutine(ShowSummary());
    }

    private void ApplyNpcBonuses()
    {
        NPCManager.Instance.ApplyNPC(_selectedNPC);
        UpdateStatsPanel();
    }
    
    public void OnReturnToDayClicked()
    {
        _selectedNPC = null;

        _portalSpawned = false;

        SetNightSummaryVisible(false);

        PauseManager.Instance.ReleasePause();

        // _dayNightContainer.SetActive(true);
        _hordeInfoContainer.SetActive(false);
        SetWaveModeUI(false);
        HordeManager.Instance.ReturnToPreviousScene();
    }

    private void ShowStartNightPanel()
    {
        HordeManager.Instance.PrepareHorde();

        SetupNightPanel();

        _startNightPanel.SetActive(true);

        PauseManager.Instance.RequestPause();
    }

    public void ShowStartBossNightPanel(NightLocationSO nightLocationSo)
    {
        HordeManager.Instance.PrepareBossFight(nightLocationSo);

        SetupBossNightPanel(nightLocationSo.BossMoon);

        _bossFightPanel.SetActive(true);

        PauseManager.Instance.RequestPause();
    }
    
    private void StartSelectedNight(VillageNpcRuntime npc)
    {
        CombatStatsManager.Instance.ResetStats(Player.Instance.transform);

        if (npc != null)
        {
            SelectNPC(npc);
        }

        _startNightPanel.SetActive(false);
        _bossFightPanel.SetActive(false);

        if (HordeManager.Instance.CurrentNightLocation.IsBossArena)
        {
            HordeManager.Instance.StartBossFight();
            return;
        }
        
        PauseManager.Instance.ReleasePause();
        HordeManager.Instance.StartHorde();
    }
    
    public void OnStartNightClicked(VillageNpcRuntime chosenNpc)
    {
        SelectNPC(chosenNpc);

        // WorldManager.Instance.AddNpc(chosenNpc);
        
        //TODO Animation + sound
        
        _startNightPanel.SetActive(false);
        PauseManager.Instance.ReleasePause();
        HordeManager.Instance.StartHorde();
        
        // StartCoroutine(StartNightWithDelay());
    }

    public void OnHeroSelected(NPCHero chosenHero)
    {
        if (chosenHero == null)
        {
            return;
        }

        if (_heroSelectionPanel != null)
        {
            _heroSelectionPanel.SetActive(false);
        }

        StartSelectedNight(new VillageNpcRuntime(chosenHero));
    }

    public void SelectHero(NPCHero hero, int index)
    {
        if (hero == null ||
            _heroSelectionContainer == null ||
            index < 0 ||
            index >= _heroSelectionContainer.childCount)
        {
            return;
        }

        StartCoroutine(PlayHeroSelectionAnimation(hero, index));
    }

    public void BackToMissionSelection()
    {
        if (_heroSelectionPanel != null)
        {
            _heroSelectionPanel.SetActive(false);
        }

        SetupNightPanel();
        _startNightPanel.SetActive(true);
    }
    
    private IEnumerator StartNightWithDelay()
    {
        //TODO jak będzie animacja to wtedy zwiększyć ten czas
        yield return new WaitForSecondsRealtime(0.0f);

        _startNightPanel.SetActive(false);
        PauseManager.Instance.ReleasePause();
        HordeManager.Instance.StartHorde();
    }
    
    private void SetupHordeInfoUI()
    {
        SetWaveModeUI(false);
        
        _waveNumberTMP.text = (LocalizationManager.Instance?.Translate("Wave:") ?? "Wave:") + " 1";
        _nextWaveTMP.text = Mathf.CeilToInt(HordeManager.Instance.GetTimeToNextWave()).ToString();

        var moon = HordeManager.Instance.CurrentMoon;

        if (moon != null)
        {
            _objectiveTMP.text =
                $"{LocalizationManager.Instance?.Translate(moon.ObjectiveText) ?? moon.ObjectiveText}: {HordeManager.Instance.CurrentObjectiveProgress}/{HordeManager.Instance.CurrentObjectiveTarget}";
        }

        _isTimerActive = false;
    }
    
    public void ShowFindPortal()
    {
        if (_findPortalPanel == null)
            return;

        if (_findPortalCoroutine != null)
            StopCoroutine(_findPortalCoroutine);

        _findPortalCoroutine = StartCoroutine(
            ShowFindPortalCoroutine());
    }
    
    private IEnumerator ShowFindPortalCoroutine()
    {
        _findPortalPanel.gameObject.SetActive(true);

        var position = _findPortalPanel.anchoredPosition;

        position.x = _findPortalStartX;
        _findPortalPanel.anchoredPosition = position;

        var elapsed = 0f;

        while (elapsed < _findPortalSlideDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            var t = Mathf.Clamp01(
                elapsed / _findPortalSlideDuration);

            t = 1f - Mathf.Pow(1f - t, 3f);

            position.x = Mathf.Lerp(
                _findPortalStartX,
                _findPortalTargetX,
                t);

            _findPortalPanel.anchoredPosition = position;

            yield return null;
        }

        position.x = _findPortalTargetX;
        _findPortalPanel.anchoredPosition = position;

        yield return new WaitForSecondsRealtime(5f);

        elapsed = 0f;

        while (elapsed < _findPortalSlideDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            var t = Mathf.Clamp01(
                elapsed / _findPortalSlideDuration);

            t = t * t * t;

            position.x = Mathf.Lerp(
                _findPortalTargetX,
                _findPortalStartX,
                t);

            _findPortalPanel.anchoredPosition = position;

            yield return null;
        }

        position.x = _findPortalStartX;
        _findPortalPanel.anchoredPosition = position;

        _findPortalPanel.gameObject.SetActive(false);

        _findPortalCoroutine = null;
    }

    private void SetupHordeUI()
    {
        RefreshMoonObjective();

        _moonObjectiveImageFinished.gameObject.SetActive(false);
        // _dayNightContainer.SetActive(false);

        SetupHordeInfoUI();
    }
    
    private void SetWaveModeUI(bool endless)
    {
        if (_waveInfoContainer != null && _waveInfoContainer.activeSelf == endless)
            _waveInfoContainer.SetActive(!endless);

        if (_endlessWaveInfoContainer != null && _endlessWaveInfoContainer.activeSelf != endless)
            _endlessWaveInfoContainer.SetActive(endless);
    }

    private void UpdateHordeUI()
    {
        if (!_hordeInfoContainer.activeSelf)
            return;

        var endless = HordeManager.Instance.IsEndlessStarted;
        SetWaveModeUI(endless);

        if (_waveNumberTMP != null)
        {
            if (!endless)
            {
                _waveNumberTMP.text =
                    $"{LocalizationManager.Instance?.Translate("Wave:") ?? "Wave:"} {HordeManager.Instance.GetCurrentWave()}";
            }
        }

        if (_nextWaveTMP != null)
        {
            if (HordeManager.Instance.IsEndlessStarted)
            {
                _nextWaveTMP.text = "";
            }
            else
            {
                var time = Mathf.CeilToInt(
                    HordeManager.Instance.GetTimeToNextWave()
                );

                _nextWaveTMP.text = time.ToString();
            }
        }
        
        if (_enemyTMP != null)
        {
            var alive = HordeManager.Instance.GetRemainEnemies();
            _enemyTMP.text = $"{LocalizationManager.Instance?.Translate("Enemies:") ?? "Enemies:"} {alive}";
        }
        
        var moon = HordeManager.Instance.CurrentMoon;

        if (moon != null)
        {
            _objectiveTMP.text =
                $"{LocalizationManager.Instance?.Translate(moon.ObjectiveText) ?? moon.ObjectiveText}: {HordeManager.Instance.CurrentObjectiveProgress}/{HordeManager.Instance.CurrentObjectiveTarget}";
        }

        if (_isTimerActive && _timerTMP != null)
        {
            _waveTime -= Time.deltaTime;

            if (_waveTime < 0f)
                _waveTime = 0f;

            var m = Mathf.FloorToInt(_waveTime / 60f);
            var s = Mathf.FloorToInt(_waveTime % 60f);

            _timerTMP.text = $"{m:00}:{s:00}";
        }
    }
    
    private IEnumerator ShowSummary()
    {
        foreach (Transform child in _bonusesSummaryPanel.transform)
            Destroy(child.gameObject);

        foreach (Transform child in _levelSummaryPanel.transform)
            Destroy(child.gameObject);

        CreateSummaryText("Nagrody", _bonusesSummaryPanel.transform);
        CreateSummaryText("Wyniki nocy", _levelSummaryPanel.transform);
        
        if (_selectedNPC == null)
        {
            CreateSummaryText("Noc przetrwana!", _bonusesSummaryPanel.transform);
        }
        else
        {
            switch (_selectedNPC.Data)
            {
                case NPCStat statNpc:
                    yield return ShowNpcStatSummary(statNpc);
                    break;
                case NPCMerchant merchantNpc:
                    ShowNpcMerchantSummary(merchantNpc);
                    break;
                case NPCHero heroNpc:
                    ShowNpcHeroSummary(heroNpc);
                    break;
                default:
                    Debug.LogWarning("Unknown NPC type");
                    break;
            }
        }

        var stats = CombatStatsManager.Instance;
        var delay = new WaitForSecondsRealtime(0.16f);
        CreateSummaryStat("Zadane obrażenia", stats.DamageDealt.ToString("0"));
        yield return delay;
        CreateSummaryStat("Zebrane złoto", stats.GoldEarned.ToString());
        yield return delay;
        CreateSummaryStat("Pokonani zwykli przeciwnicy", stats.NormalEnemiesKilled.ToString());
        yield return delay;
        CreateSummaryStat("Pokonani elitarni przeciwnicy", stats.EliteEnemiesKilled.ToString());
        yield return delay;
        CreateSummaryStat("Pokonani bossowie", stats.BossEnemiesKilled.ToString());
        yield return delay;
        CreateSummaryStat("Przebyty dystans", $"{Mathf.RoundToInt(stats.DistanceTraveled)} m");

        _exitSummaryBtn.SetActive(true);
    }

    private void ShowNpcMerchantSummary(NPCMerchant merchantNpc)
    {
        CreateSummaryText($"Uratowano {merchantNpc.Name}", _bonusesSummaryPanel.transform);
    }

    private void ShowNpcHeroSummary(NPCHero heroNpc)
    {
        CreateSummaryText($"Uratowano {heroNpc.Name}", _bonusesSummaryPanel.transform);
    }

    private IEnumerator ShowNpcStatSummary(NPCStat npc)
    {
        if (_selectedNPC == null || _selectedNPC.UpgradeLevels[0]?.Bonuses == null) yield break;

        if (NpcRescuedCount() == 0)
        {
            CreateSummaryText("Nie udało ci się znaleźć wieśniaka.", _bonusesSummaryPanel.transform, BonusType.Damage);
            yield return new WaitForSecondsRealtime(.75f);

        }
        else
        {
            CreateSummaryText("Uratowano nowego wieśniaka!", _bonusesSummaryPanel.transform);
            foreach (var bonus in _selectedNPC.UpgradeLevels[0].Bonuses)
            {
                var text = FormatBonus(bonus);
                CreateSummaryText(text, _bonusesSummaryPanel.transform, bonus.Type);
                yield return new WaitForSecondsRealtime(.75f);
            }
        }
    }

    private int NpcRescuedCount() => HordeManager.Instance.NpcRescuedCount();

    private List<VillageNpcRuntime> GetRandomNPCs(int count)
    {
        var result = new List<VillageNpcRuntime>();

        var rescued = WorldManager.Instance.RescuedNpcs;

        var list = _npcDatabase.NpcDatas
            .Where(npcData => rescued.All(r => r.Data != npcData))
            .ToList();

        if (list.Count == 0)
        {
            Debug.Log("No more NPCs to spawn");
            return result;
        }

        for (var i = 0; i < list.Count; i++)
        {
            var temp = list[i];
            var randomIndex = Random.Range(i, list.Count);
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }

        for (var i = 0; i < count && i < list.Count; i++)
        {
            result.Add(new VillageNpcRuntime(list[i]));
        }

        return result;
    }
    
    private void ClearNPCButtons()
    {
        for (var i = _npcContainer.childCount - 1; i >= 0; i--)
        {
            var child = _npcContainer.GetChild(i);

            if (child != null)
                Destroy(child.gameObject);
        }
    }
    
    private void SpawnNPCButtons()
    {
        if (!LoadingSceneManager.Instance.IsSceneBase())
            return;

        if (_npcContainer == null) return;
            
        ClearNPCButtons();

        var npcs = GetRandomNPCs(3);

        if (npcs.Count == 0)
        {
            Debug.Log("All npcs collected");
            return;
        }

        foreach (var npc in npcs)
        {
            var obj = Instantiate(_npcButtonPrefab, _npcContainer);
            var btn = obj.GetComponent<NPCSelectionButton>();

            btn.Setup(npc, this);
            
            var button = obj.GetComponent<Button>();
            button.onClick.AddListener(() => btn.OnClick(npc));
        }
    }
    private void SetupNightPanel()
    {
        ClearNightOptions();

        var options = HordeManager.Instance.PreparedNightOptions;
        _nightStartPanelNumber.text = $"NIGHT {HordeManager.Instance.currentHorde}";
        for (var i = 0; i < options.Count; i++)
        {
            var option = Instantiate(
                _nightOptionPrefab,
                _nightOptionsContainer);

            option.Setup(
                options[i],
                i,
                this);
        }
    }
    
    private void ClearNightOptions()
    {
        foreach (Transform child in _nightOptionsContainer)
        {
            Destroy(child.gameObject);
        }
    }
    
    public void SelectNight(int index)
    {
        var options = HordeManager.Instance.PreparedNightOptions;

        if (index < 0 || index >= options.Count)
            return;

        HordeManager.Instance.SelectNightOption(index);
        
        StartCoroutine(PlayNightSelectionAnimation(index));
    }
    
    private IEnumerator PlayNightSelectionAnimation(int selectedIndex)
    {
        var selectedCard =
            _nightOptionsContainer
                .GetChild(selectedIndex)
                .GetComponent<NightOptionUI>();

        if (selectedCard == null)
            yield break;

        var containerRect =
            _nightOptionsContainer
                .GetComponent<RectTransform>();

        var centerPosition =
            containerRect.rect.center;

        for (var i = 0; i < _nightOptionsContainer.childCount; i++)
        {
            var card =
                _nightOptionsContainer
                    .GetChild(i)
                    .GetComponent<NightOptionUI>();

            if (card == null)
                continue;

            if (i == selectedIndex)
            {
                card.PlaySelectedAnimation(
                    centerPosition,
                    true);
            }
            else
            {
                card.PlaySelectedAnimation(
                    Vector3.zero,
                    false);
            }
        }

        yield return new WaitForSecondsRealtime(
            _nightSelectionDelay);

        yield return selectedCard.PlaySpinAndFlyOut(
            Vector3.left,
            _cardTransitionDistance,
            _cardTransitionDuration,
            _locationCardSpinTurns);

        yield return StartCoroutine(ShowHeroSelectionPanel());
    }

    private IEnumerator ShowHeroSelectionPanel()
    {
        var heroes = TavernManager.Instance.GetUnlockedHeroes();
        if (heroes.Count == 0)
        {
            StartNight();
            yield break;
        }

        if (_heroSelectionPanel == null ||
            _heroSelectionContainer == null ||
            _heroOptionCardPrefab == null)
        {
            Debug.LogWarning(
                "Hero selection UI is not configured. Starting the mission without a hero choice.");
            StartNight();
            yield break;
        }

        ClearHeroSelectionButtons();

        var createdButtonCount = 0;
        foreach (var hero in heroes)
        {
            if (hero.Character == null)
            {
                Debug.LogWarning($"Unlocked hero '{hero.Name}' has no Character prefab assigned.");
                continue;
            }

            var card = Instantiate(
                _heroOptionCardPrefab,
                _heroSelectionContainer);

            card.Setup(hero, createdButtonCount, this);

            createdButtonCount++;
        }

        if (createdButtonCount == 0)
        {
            StartNight();
            yield break;
        }

        _startNightPanel.SetActive(false);
        _heroSelectionPanel.SetActive(true);

        Canvas.ForceUpdateCanvases();

        for (var i = 0; i < _heroSelectionContainer.childCount; i++)
        {
            var card = _heroSelectionContainer
                .GetChild(i)
                .GetComponent<CharacterOptionUI>();

            if (card != null)
            {
                card.PlayEnterFromRight(
                    _cardTransitionDistance,
                    _cardTransitionDuration);
            }
        }
    }

    private void ClearHeroSelectionButtons()
    {
        for (var i = _heroSelectionContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(_heroSelectionContainer.GetChild(i).gameObject);
        }
    }

    private IEnumerator PlayHeroSelectionAnimation(
        NPCHero hero,
        int selectedIndex)
    {
        var selectedCard = _heroSelectionContainer
            .GetChild(selectedIndex)
            .GetComponent<CharacterOptionUI>();

        if (selectedCard == null)
        {
            yield break;
        }

        var containerRect = _heroSelectionContainer.GetComponent<RectTransform>();
        var centerPosition = containerRect.rect.center;

        for (var i = 0; i < _heroSelectionContainer.childCount; i++)
        {
            var card = _heroSelectionContainer
                .GetChild(i)
                .GetComponent<CharacterOptionUI>();

            if (card == null)
            {
                continue;
            }

            card.PlaySelectedAnimation(
                i == selectedIndex ? centerPosition : Vector3.zero,
                i == selectedIndex);
        }

        yield return new WaitForSecondsRealtime(_nightSelectionDelay);
        OnHeroSelected(hero);
    }

    private void StartNight()
    {
        _selectedNPC = null;
        HordeManager.Instance.SelectedNpc = null;

        CombatStatsManager.Instance.ResetStats(
            Player.Instance.transform);

        _startNightPanel.SetActive(false);
        if (_heroSelectionPanel != null)
        {
            _heroSelectionPanel.SetActive(false);
        }

        PauseManager.Instance.ReleasePause();

        HordeManager.Instance.StartHorde();
    }
    
    private void SetupBossNightPanel(MoonData bossMoon)
    {
        var location = HordeManager.Instance.CurrentNightLocation;
        
        if (location == null)
            return;

        _bossNameTMP.text = bossMoon.DisplayName;
        _bossImage.sprite = bossMoon.Image;
        _bossDescriptionTMP.text = bossMoon.Description;
        
        _bossNightButton.onClick.RemoveAllListeners();

        _bossNightButton.onClick.AddListener(() =>
        {
            StartSelectedNight(
                HordeManager.Instance.IsHeroNight
                    ? HordeManager.Instance.CurrentHeroNpc
                    : null
            );
        });
    }
    
    private void SetupNightRewards()
    {
        ClearNightRewards();

        var rewards = HordeManager.Instance.PreparedRewards;

        foreach (var reward in rewards)
        {
            var obj = Instantiate(
                _nightRewardPrefab,
                _nightRewardContainer.transform
            );

            obj.Setup(
                reward.Item.Image,
                reward.Amount
            );
        }
    }
    
    private void CreateNightRewards(List<NightReward> rewards)
    {
        ClearNightRewards();

        foreach (var rewardData in rewards)
        {
            var reward = Instantiate(
                _nightRewardPrefab,
                _nightRewardContainer.transform
            );

            reward.Setup(
                rewardData.Item.Image,
                rewardData.Amount
            );
        }
    }
    
    private void ClearNightRewards()
    {
        foreach (Transform child in _nightRewardContainer.transform)
        {
            Destroy(child.gameObject);
        }
    }
    
    private void CreateNightReward(Sprite sprite, int amount)
    {
        var reward = Instantiate(
            _nightRewardPrefab,
            _nightRewardContainer.transform
        );

        reward.Setup(sprite, amount);
    }
    
    private void SelectNPC(VillageNpcRuntime npc)
    {
        _selectedNPC = npc;
        HordeManager.Instance.SelectedNpc = npc;
    }
    
    private void UpdateStatsPanel()
    {
        if (_playerStatsSo == null) return;

        var player = Player.Instance;
        var movement = player.GetComponent<PlayerMovement>();

        PlayerStatisticsManager.Instance.SetDamage(_playerStatsSo.TotalDamage);

        var finalSpeed = movement.GetFinalSpeed();
        PlayerStatisticsManager.Instance.SetMoveSpeed(finalSpeed);
        PlayerStatisticsManager.Instance.SetHealthRegeneration(
            _playerStatsSo.GetHealthRegenerationPerSecond());

        var attackCooldownReduction =
            _playerStatsSo.GetBonusValue(
                BonusType.AttackCooldownReduction);

        PlayerStatisticsManager.Instance.SetAttackCooldownPercent(
            attackCooldownReduction * 100f);
        
        SetCriticalStatistics();
        
        Player.Instance.PlayerAttack.RecalculateDamage();
    }

    private void SetCriticalStatistics()
    {
        var critRaw = _playerStatsSo.GetBonusValue(BonusType.CritChance);
        var crit = Mathf.Max(0f, critRaw) * 100f;
        PlayerStatisticsManager.Instance.SetCritChance(Mathf.Min(crit, 100f));

        var critMultiplier = _playerStatsSo.GetCritMultiplier();
        PlayerStatisticsManager.Instance.SetCritMultiplier(critMultiplier);
    }
    
    private string FormatBonus(StatBonus bonus)
    {
        return bonus.Type switch
        {
            BonusType.Damage => $"+{bonus.Value:0}% Obrażenia",
            BonusType.MoveSpeed => $"+{bonus.Value:0}% Szybkość ruchu",
            BonusType.CritChance => $"+{bonus.Value:0}% Crit Chance",
            BonusType.CritMultiplier => $"+{bonus.Value:0} Crit Multiplier",
            BonusType.MaxHp => $"+{bonus.Value:0} Max HP",
            BonusType.MaxMp => $"+{bonus.Value:0} Max Mana",
            BonusType.HealthRegeneration => $"+{bonus.Value:0.##} HP/s Regeneration",
            BonusType.AttackCooldownReduction => $"+{bonus.Value:0}% Attack Speed",
            BonusType.DamageReduction => $"+{bonus.Value:0}% Damage Reduction",
            _ => bonus.Type.ToString()
        };
    }
    
    private void CreateSummaryStat(string label, string value)
    {
        var row = CreateSummaryText(label, _levelSummaryPanel.transform);
        if (row == null)
            return;

        // Reserve the trailing edge so translated labels can wrap before the value.
        row.margin = new Vector4(0f, 0f, 104f, 0f);
        var number = Instantiate(_summaryInfoObject, row.transform).GetComponent<TextMeshProUGUI>();
        var rect = number.rectTransform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(96f, 0f);
        number.text = value;
        number.alignment = TextAlignmentOptions.MidlineRight;
        number.enableAutoSizing = true;
        number.fontSizeMin = 17f;
        number.fontSizeMax = 29f;
        number.fontStyle = FontStyles.Bold;
        number.color = new Color32(255, 226, 160, 255);
        number.raycastTarget = false;
    }

    private TextMeshProUGUI CreateSummaryText(string text, Transform parent, BonusType? bonusType = null)
    {
        var obj = Instantiate(_summaryInfoObject, parent);
        var tmp = obj.GetComponent<TextMeshProUGUI>();
        var isHeading = text == "Nagrody" || text == "Wyniki nocy";
        if (tmp == null)
        {
            Debug.LogWarning("Summary prefab is missing TextMeshProUGUI.");
            return null;
        }

        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.SetLocalizedText(tmp, text);
        else
            tmp.text = text;

        tmp.raycastTarget = false;
        tmp.fontStyle = isHeading ? FontStyles.Bold : FontStyles.Normal;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = isHeading ? 20f : 17f;
        tmp.fontSizeMax = isHeading ? 34f : 28f;

        var layout = obj.GetComponent<LayoutElement>();
        if (layout == null)
            layout = obj.AddComponent<LayoutElement>();
        layout.minHeight = isHeading ? 36f : 28f;
        layout.preferredHeight = isHeading ? 58f : 49f;
        layout.flexibleWidth = 1f;

        tmp.color = bonusType switch
        {
            BonusType.MaxHp => new Color(0.45f, 0.95f, 0.58f),
            BonusType.Damage => new Color(1f, 0.5f, 0.38f),
            BonusType.MoveSpeed => new Color(0.4f, 0.85f, 1f),
            _ when isHeading => new Color(1f, 0.78f, 0.35f),
            _ => new Color32(252, 242, 219, 255)
        };
        return tmp;
    }

    private void LocalizeSummaryControls()
    {
        var font = _summaryInfoObject != null
            ? _summaryInfoObject.GetComponent<TMP_Text>()?.font
            : null;

        if (_nightSummaryPanel != null)
        {
            var summaryLabel = _nightSummaryPanel.GetComponentsInChildren<TMP_Text>(true)
                .FirstOrDefault(text => text != null && text.text == "Summary");
            if (summaryLabel != null)
            {
                if (font != null)
                    summaryLabel.font = font;
                if (LocalizationManager.Instance != null)
                    LocalizationManager.Instance.SetLocalizedText(summaryLabel, "Summary");
            }
        }

        if (_exitSummaryBtn == null)
            return;

        var buttonLabel = _exitSummaryBtn.GetComponentInChildren<TMP_Text>(true);
        if (buttonLabel == null)
            return;

        if (font != null)
            buttonLabel.font = font;
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.SetLocalizedText(buttonLabel, "Wróć do wioski");
    }
    #region Moon objective UI

    private void RefreshMoonObjective()
    {
        var moon = HordeManager.Instance.CurrentMoon;

        if (moon == null)
        {
            if (_moonObjectiveText != null)
            {
                if (LocalizationManager.Instance != null)
                    LocalizationManager.Instance.SetLocalizedText(_moonObjectiveText, string.Empty);
                else
                    _moonObjectiveText.text = string.Empty;
            }
            if (_moonObjectiveImageFinished != null)
                _moonObjectiveImageFinished.gameObject.SetActive(false);
            return;
        }

        UpdateMoonObjectiveUI(
            HordeManager.Instance.CurrentObjectiveProgress,
            HordeManager.Instance.CurrentObjectiveTarget
        );
    }
    
    private void UpdateMoonObjectiveUI(int current, int target)
    {
        string newText;

        if (HordeManager.Instance.CurrentObjective == HordeObjective.BossArena)
        {
            newText = HordeManager.Instance.IsBossAlive()
                ? "Kill the boss"
                : "Find the portal";
        }
        else if (_portalSpawned)
        {
            newText = "Find the portal";
            _moonObjectiveImageFinished.gameObject.SetActive(true);
        }
        else if (current >= target)
        {
            newText = "Find the portal";
            _moonObjectiveImageFinished.gameObject.SetActive(true);
        }
        else
        {        
            var moon = HordeManager.Instance.CurrentMoon;

            if (moon == null)
                return;

            var objectiveTitle = HordeManager.Instance.IsTutorialRun
                ? "Aulla's Knowledge"
                : moon.ObjectiveText;
            newText = $"{objectiveTitle}: {current}/{target}";
        }

        if (_moonObjectiveText.text != newText)
        {
            if (LocalizationManager.Instance != null)
                LocalizationManager.Instance.SetLocalizedText(_moonObjectiveText, newText);
            else
                _moonObjectiveText.text = newText;
            NotifyObjectiveChanged();
        }
    }
    
    private void NotifyObjectiveChanged()
    {
        if (_moonObjectiveText == null)
            return;

        if (!_objectiveColorCached)
        {
            _objectiveOriginalColor = _moonObjectiveText.color;
            _objectiveColorCached = true;
        }

        if (_objectiveFlashRoutine != null)
        {
            StopCoroutine(_objectiveFlashRoutine);
        }

        _moonObjectiveText.color = _objectiveOriginalColor;
        _objectiveFlashRoutine = StartCoroutine(ObjectiveFlashRoutine());
    }

    private void ResetObjectiveFlash()
    {
        if (_objectiveFlashRoutine != null)
            StopCoroutine(_objectiveFlashRoutine);
        _objectiveFlashRoutine = null;
        if (_objectiveColorCached && _moonObjectiveText != null)
            _moonObjectiveText.color = _objectiveOriginalColor;
    }

    private IEnumerator ObjectiveFlashRoutine()
    {
        var originalColor = _objectiveOriginalColor;

        var flashColor = Color.yellow;

        var duration = 0.15f;
        var timer = 0f;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;

            var t = timer / duration;

            _moonObjectiveText.color = Color.Lerp(
                originalColor,
                flashColor,
                t
            );

            yield return null;
        }

        timer = 0f;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;

            var t = timer / duration;

            _moonObjectiveText.color = Color.Lerp(
                flashColor,
                originalColor,
                t
            );

            yield return null;
        }

        _moonObjectiveText.color = originalColor;
        _objectiveFlashRoutine = null;
    }
    
    #endregion

    private void RefreshHordeInfoVisibility()
    {
        if (_hordeInfoContainer == null)
            return;

        var isLocation = !LoadingSceneManager.Instance.IsSceneBase() && !LoadingSceneManager.Instance.IsInMainMenu();
        var isBossFight = HordeManager.Instance.NightStartType == NightStartType.Boss;

        var shouldShow = isLocation && !isBossFight;

        _hordeInfoContainer.SetActive(shouldShow);
    }
    
    #region Minimap

    private void RefreshMinimapVisibility()
    {
        if (_minimapContainer == null)
            return;

        var shouldShow =
            !LoadingSceneManager.Instance.IsSceneBase()
            && !LoadingSceneManager.Instance.IsInMainMenu();

        _minimapContainer.SetActive(shouldShow);
    }

    #endregion
}
