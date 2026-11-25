using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[Serializable]
public class ActionSlot
{
    public ActionType type;
    public Skill skill;
    public Image cooldownImage;
    public int quickSlotIndex;
}

public enum ActionType
{
    Skill,
    QuickItem
}

internal class SkillRuntimeData
{
    public float cooldownTimer;
    public float activeTimer;
    public SkillState state = SkillState.ready;
}

public class SkillsManager : Singleton<SkillsManager>, ISaveable
{
    // Keep the first four indices stable for existing saves and quick-item bindings.
    private const int DashSlotIndex = 4;

    [Header("Slots")]
    [SerializeField] private List<ActionSlot> slots = new();
    public GameObject user;

    [Header("UI")]
    [SerializeField] private Image QSkillImage;
    [SerializeField] private Image ESkillImage;
    [SerializeField] private Image dashImage;
    [SerializeField] private Image QuickItem1Image;
    [SerializeField] private Image QuickItem2Image;

    [Header("Targeting")]
    [SerializeField] private GameObject RangeIndicatorPrefab;

    private RangeIndicator _currentIndicator;
    private int _aimingSkillIndex = -1;

    private PlayerInput _playerInput;
    private bool _inputsRegistered;

    private Action<InputAction.CallbackContext> _skill1Started;
    private Action<InputAction.CallbackContext> _skill1Canceled;
    private Action<InputAction.CallbackContext> _skill2Started;
    private Action<InputAction.CallbackContext> _skill2Canceled;
    private Action<InputAction.CallbackContext> _dashStarted;
    private Action<InputAction.CallbackContext> _quickItem1Started;
    private Action<InputAction.CallbackContext> _quickItem1Canceled;
    private Action<InputAction.CallbackContext> _quickItem2Started;
    private Action<InputAction.CallbackContext> _quickItem2Canceled;

    // 🔥 Runtime per skill (nie per slot)
    private Dictionary<Skill, SkillRuntimeData> _skillRuntime =
        new Dictionary<Skill, SkillRuntimeData>();

    #region INITIALIZATION

    protected override void Awake()
    {
        base.Awake();

        if (Instance != this)
            return;

        if (user == null && Player.Instance != null)
            user = Player.Instance.gameObject;

        _skill1Started  = ctx => OnSlotStarted(0);
        _skill1Canceled = ctx => OnSlotReleased(0);

        _skill2Started  = ctx => OnSlotStarted(1);
        _skill2Canceled = ctx => OnSlotReleased(1);
        _dashStarted = ctx => OnSlotStarted(DashSlotIndex);
        
        _quickItem1Started  = ctx => OnSlotStarted(2);
        _quickItem1Canceled = ctx => OnSlotReleased(2);
        
        _quickItem2Started  = ctx => OnSlotStarted(3);
        _quickItem2Canceled = ctx => OnSlotReleased(3);
    }

    private IEnumerator Start()
    {
        var waitTime = 5f;
        while (Player.Instance == null && waitTime > 0f)
        {
            waitTime -= Time.unscaledDeltaTime;
            yield return null;
        }

        BindPlayerContext(Player.Instance);

        if (_playerInput == null)
        {
            Debug.LogError("Player input not found");
            yield break;
        }

        RegisterInputs();
        
        RefreshSlotUI();
        
        Debug.Log("SKILLS MANAGER INITIALIZED");
    }

    public void BindPlayerContext(Player player)
    {
        if (player != null)
            user = player.gameObject;

        var playerInput = player != null
            ? player.GetComponent<PlayerInput>()
            : FindAnyObjectByType<PlayerInput>();

        if (playerInput == _playerInput)
        {
            RegisterInputs();
            return;
        }

        UnregisterInputs();
        _playerInput = playerInput;
        RegisterInputs();
        RefreshSlotUI();
    }

    public void ConfigureStartingSkills(Skill professionSkill)
    {
        _skillRuntime.Clear();
        _aimingSkillIndex = -1;
        slots[0].skill = professionSkill is Dash ? null : professionSkill;
        slots[1].skill = null;
        RefreshSlotUI();
    }

    public void EquipSkill(int index, Skill skill)
    {
        if ((index != 0 && index != 1) || skill == null || skill is Dash ||
            !PlayerSkillManager.Instance.IsUnlocked(skill))
            return;

        var other = slots[1 - index];
        if (other.skill == skill)
            other.skill = slots[index].skill;
        slots[index].skill = skill;
        RefreshSlotUI();
    }
    
    private void RegisterInputs()
    {
        if (_inputsRegistered || _playerInput == null || _playerInput.actions == null)
            return;

        RegisterAction("Skill1", _skill1Started, _skill1Canceled);
        RegisterAction("Skill2", _skill2Started, _skill2Canceled);
        RegisterAction("Dash", _dashStarted, null);
        RegisterAction("QuickItem1", _quickItem1Started, _quickItem1Canceled);
        RegisterAction("QuickItem2", _quickItem2Started, _quickItem2Canceled);

        _inputsRegistered = true;

        Debug.Log("INPUTS REGISTERED");
    }

    private void RegisterAction(
        string actionName,
        Action<InputAction.CallbackContext> started,
        Action<InputAction.CallbackContext> canceled)
    {
        var action = _playerInput.actions.FindAction(actionName, false);
        if (action == null)
        {
            Debug.LogError($"SkillsManager could not find the '{actionName}' input action.");
            return;
        }

        action.started += started;
        if (canceled != null)
            action.canceled += canceled;
    }
    
    private void OnDestroy()
    {
        UnregisterInputs();
    }

    private void UnregisterInputs()
    {
        if (!_inputsRegistered || _playerInput == null || _playerInput.actions == null)
            return;

        UnregisterAction("Skill1", _skill1Started, _skill1Canceled);
        UnregisterAction("Skill2", _skill2Started, _skill2Canceled);
        UnregisterAction("Dash", _dashStarted, null);
        UnregisterAction("QuickItem1", _quickItem1Started, _quickItem1Canceled);
        UnregisterAction("QuickItem2", _quickItem2Started, _quickItem2Canceled);
        _inputsRegistered = false;
    }

    private void UnregisterAction(
        string actionName,
        Action<InputAction.CallbackContext> started,
        Action<InputAction.CallbackContext> canceled)
    {
        var action = _playerInput.actions.FindAction(actionName, false);
        if (action == null)
            return;

        action.started -= started;
        if (canceled != null)
            action.canceled -= canceled;
    }

    #endregion

    #region RUNTIME

    private SkillRuntimeData GetRuntime(Skill skill)
    {
        if (!_skillRuntime.TryGetValue(skill, out var runtime))
        {
            runtime = new SkillRuntimeData();
            _skillRuntime.Add(skill, runtime);
        }

        return runtime;
    }

    private void Update()
    {
        // Aktualizacja runtime per skill
        foreach (var runtime in _skillRuntime.Values)
        {
            switch (runtime.state)
            {
                case SkillState.active:
                    if (runtime.activeTimer > 0)
                        runtime.activeTimer -= Time.deltaTime;
                    else
                        runtime.state = SkillState.cooldown;
                    break;

                case SkillState.cooldown:
                    if (runtime.cooldownTimer > 0)
                        runtime.cooldownTimer -= Time.deltaTime;
                    else
                        runtime.state = SkillState.ready;
                    break;
            }
        }

        UpdateSlotUI();
    }

    #endregion

    #region SKILL INPUT

    private void OnSlotStarted(int index)
    {
        Debug.Log("SLOT STARTED: " + index);
        
        if (index < 0 || index >= slots.Count ||
            (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameMode.WorldMap))
            return;

        var slot = slots[index];

        switch (slot.type)
        {
            case ActionType.Skill:
                HandleSkillStarted(index);
                break;
            case ActionType.QuickItem:
                UseQuickItem(slot.quickSlotIndex);
                break;
            default:
                Debug.LogWarning("Unknown action type in slot: " + slot.type);
                break;
        }
    }

    private void UseQuickItem(int index)
    {
        var equipped = EquippedItemsManager.Instance;
        var item = equipped.EquippedItems[index];

        if (item.IsEmpty) return;

        var action = item.item as IItemAction;
        if (action == null) return;

        var player = GameManager.Instance.Player.gameObject;

        if (action is IAsyncItemAction asyncAction)
        {
            var expectedItem = item.item;
            asyncAction.PerformActionAsync(player, item, wasUsed =>
            {
                if (wasUsed)
                    ConsumeQuickItem(index, expectedItem);
            });
            return;
        }

        action.PerformAction(player, item, true);
        ConsumeQuickItem(index, item.item);
    }

    private void ConsumeQuickItem(int index, ItemSO expectedItem)
    {
        var equipped = EquippedItemsManager.Instance;
        if (index < 0 || index >= equipped.EquippedItems.Count)
            return;

        var item = equipped.EquippedItems[index];
        if (item.IsEmpty || item.item != expectedItem)
            return;

        item.quantity--;

        if (item.quantity <= 0)
            equipped.EquippedItems[index] = InventoryItem.GetEmptyItem();
        else
            equipped.EquippedItems[index] = item;

        RefreshSlotUI();
        QuickItemManager.Instance.RefreshUI();
        EquippedItemsManager.Instance.InitializeEquippedSlots();
    }

    private void HandleSkillStarted(int index)
    {
        var entry = slots[index];
        if (entry.skill == null)
            return;

        if (user == null && Player.Instance != null)
            user = Player.Instance.gameObject;
        if (user == null)
        {
            Debug.LogError("SkillsManager cannot activate a skill because its user player is missing.");
            return;
        }

        if (!PlayerSkillManager.Instance.IsUnlocked(entry.skill))
            return;

        var runtime = GetRuntime(entry.skill);
        if (runtime.state != SkillState.ready)
            return;

        if (entry.skill.TargetingType == TargetType.Self)
        {
            ActivateSkill(entry.skill);
            return;
        }

        _aimingSkillIndex = index;

        if (RangeIndicatorPrefab != null)
        {
            var obj = Instantiate(
                RangeIndicatorPrefab,
                user.transform.position,
                Quaternion.identity,
                user.transform
            );

            _currentIndicator = obj.GetComponent<RangeIndicator>();

            _currentIndicator.SetRangeIndicatorRadius(entry.skill.Radius);

            _currentIndicator.SetRangeIndicatorColor(
                entry.skill.RangeIndicatorMinColor,
                entry.skill.RangeIndicatorMaxColor
            );

            _currentIndicator.transform.localPosition = Vector3.zero;
        }   
    }

    private void OnSlotReleased(int index)
    {
        if (_aimingSkillIndex != index)
            return;

        var entry = slots[index];
        if (entry.skill == null)
            return;

        ActivateSkill(entry.skill);

        if (_currentIndicator != null)
            Destroy(_currentIndicator.gameObject);

        _currentIndicator = null;
        _aimingSkillIndex = -1;
    }

    #endregion

    #region ACTIVATE

    private void ActivateSkill(Skill skill)
    {
        if (skill == null)
            return;

        if (user == null && Player.Instance != null)
            user = Player.Instance.gameObject;
        if (user == null)
        {
            Debug.LogError("SkillsManager cannot activate a skill because its user player is missing.");
            return;
        }

        Debug.Log("Skill activate: " + skill.Name);
        if (!skill.Activate(user))
            return;

        var runtime = GetRuntime(skill);

        runtime.state = SkillState.active;
        runtime.activeTimer = GetSkillDuration(skill);
        runtime.cooldownTimer = GetSkillCooldown(skill);

        SoundManager.Instance.PlaySound(skill.SFX);
    }

    #endregion

    #region UI

    public void RefreshSlotUI()
    {
        RefreshSingleSlot(0, QSkillImage);
        RefreshSingleSlot(1, ESkillImage);
        RefreshSingleSlot(DashSlotIndex, dashImage);
        RefreshSingleSlot(2, QuickItem1Image);
        RefreshSingleSlot(3, QuickItem2Image);
    }

    private void RefreshSingleSlot(int index, Image image)
    {
        if (image == null)
            return;

        if (index >= slots.Count)
        {
            image.gameObject.SetActive(false);
            return;
        }

        var slot = slots[index];

        switch (slot.type)
        {
            case ActionType.Skill:
                if (slot.skill == null)
                {
                    image.gameObject.SetActive(false);
                    return;
                }

                image.sprite = slot.skill.Icon;
                image.gameObject.SetActive(true);
                break;

            case ActionType.QuickItem:
                if (EquippedItemsManager.Instance == null ||
                    slot.quickSlotIndex < 0 ||
                    slot.quickSlotIndex >= EquippedItemsManager.Instance.EquippedItems.Count)
                {
                    image.gameObject.SetActive(false);
                    return;
                }

                var item = EquippedItemsManager.Instance.EquippedItems[slot.quickSlotIndex];

                if (item.IsEmpty)
                {
                    image.gameObject.SetActive(false);
                    return;
                }

                image.sprite = item.item.Image;
                image.gameObject.SetActive(true);
                break;
        }
    }

    private void UpdateSlotUI()
    {
        for (var i = 0; i < slots.Count; i++)
        {
            var entry = slots[i];

            if (entry.cooldownImage == null)
                continue;

            if (entry.skill == null)
            {
                entry.cooldownImage.fillAmount = 1f;
                continue;
            }

            var runtime = GetRuntime(entry.skill);

            if (runtime.state == SkillState.cooldown && entry.skill.Cooldown > 0)
            {
                var cooldown = GetSkillCooldown(entry.skill);
                
                entry.cooldownImage.fillAmount =
                    1f - (runtime.cooldownTimer / cooldown);
            }
            else if (runtime.state == SkillState.active && entry.skill.ActiveTime > 0)
            {
                var activeDuration = GetSkillDuration(entry.skill);

                entry.cooldownImage.fillAmount =
                    runtime.activeTimer / activeDuration;
            }
            else
            {
                entry.cooldownImage.fillAmount = 1f;
            }
        }
    }

    #endregion

    #region SAVE AND LOAD
    
    public void Save()
    {
        var saveList = new List<SkillSaveData>();

        foreach (var entry in slots)
        {
            if (entry.skill == null)
            {
                saveList.Add(new SkillSaveData());
                continue;
            }

            var runtime = GetRuntime(entry.skill);

            saveList.Add(new SkillSaveData
            {
                skillID = entry.skill.Id,
                cooldownTimer = runtime.cooldownTimer,
                activeTimer = runtime.activeTimer,
                state = runtime.state
            });
        }

        var settings = SaveLoadManager.Instance.GetSettings();
        
        ES3.Save("player_chosen_skills", saveList, settings);
    }

    public void Load()
    {
        var settings = SaveLoadManager.Instance.GetSettings();
        if (!ES3.KeyExists("player_chosen_skills", settings))
            return;

        var loaded = ES3.Load<List<SkillSaveData>>("player_chosen_skills", settings);

        _skillRuntime.Clear();
        slots[0].skill = null;
        slots[1].skill = null;
        for (var i = 0; i < loaded.Count; i++)
        {
            if (i != 0 && i != 1 && i != DashSlotIndex)
                continue;
            var data = loaded[i];
            if (data == null || string.IsNullOrEmpty(data.skillID))
                continue;

            var skill = SkillDatabase.Get(data.skillID);
            if (skill == null)
                continue;
            // Older saves can carry Dash and its cooldown in either editable slot.
            if (skill != slots[DashSlotIndex].skill)
            {
                if (i == DashSlotIndex || skill is Dash)
                    continue;
                slots[i].skill = skill;
            }

            var runtime = GetRuntime(skill);

            runtime.cooldownTimer = data.cooldownTimer;
            runtime.activeTimer = data.activeTimer;
            runtime.state = data.state;
        }

        RefreshSlotUI();
    }
    
    [Serializable]
    public class SkillSaveData
    {
        public string skillID;
        public float cooldownTimer;
        public float activeTimer;
        public SkillState state;
    }
    
    #endregion
    
    #region Helpers
    
    private float GetSkillDuration(Skill skill)
    {
        return PlayerSkillManager.Instance.GetSkillStat(
            skill,
            SkillStatType.Duration,
            skill.ActiveTime);
    }
    
    private float GetSkillCooldown(Skill skill)
    {
        return PlayerSkillManager.Instance.GetSkillStat(
            skill,
            SkillStatType.Cooldown,
            skill.Cooldown);
    }
    
    #endregion
}
