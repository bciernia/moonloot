using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Player : MonoBehaviour, ISaveable
{
    public static Player Instance { get; private set; }
    
    [Header("Configuration")] [SerializeField]
    private PlayerStatsSO _playerStats;

    public PlayerHealth PlayerHealth { get; private set; }
    public PlayerMana PlayerMana { get; private set; }
    public PlayerAttack PlayerAttack { get; private set; }
    public PlayerBoosts Boosts { get; private set; }
    
    public PlayerExp PlayerExp { get; private set; }
    
    public bool IsNearBlacksmith { get; set; }
    

    public string areaTransitionName;
    
    
    public PlayerStatsSO PlayerStats => _playerStats;
    private PlayerAnimations _playerAnimations;
    private PlayerInput _playerInput;
    private readonly Dictionary<BonusType, Coroutine> _timedStatEffects = new();
    private bool _hasRunBonuses;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        PlayerHealth = GetComponent<PlayerHealth>();
        PlayerMana = GetComponent<PlayerMana>();
        PlayerAttack = GetComponent<PlayerAttack>();
        Boosts = GetComponent<PlayerBoosts>();
        if (Boosts == null)
            Boosts = gameObject.AddComponent<PlayerBoosts>();
        PlayerExp = GetComponent<PlayerExp>();
        _playerAnimations = GetComponent<PlayerAnimations>();
        _playerInput = GetComponent<PlayerInput>();

        var rebinds = PlayerPrefs.GetString("rebinds");
        
        if (!string.IsNullOrEmpty(rebinds))
        {
            _playerInput.actions.LoadBindingOverridesFromJson(rebinds);
        }
        
        _playerStats.ResetPlayerStats();
        
        foreach (var map in _playerInput.actions.actionMaps)
        {
            map.Enable();
        }
    }

    public void ResetPlayer()
    {
        Boosts.Clear();
        foreach (var effect in _timedStatEffects.Values)
        {
            StopCoroutine(effect);
        }

        _timedStatEffects.Clear();
        _playerStats.ResetTemporaryBonuses();
        _playerStats.ClearRunBonuses();
        _hasRunBonuses = false;
        _playerStats.ResetPlayerStats();
        _playerAnimations.ResetPlayer();
        PlayerHealth.RefreshDamageReductionUI();
    }

    public void ApplyRunStatBonus(StatBonus bonus)
    {
        if (bonus == null)
            return;

        _playerStats.SetRunBonus(bonus);
        _hasRunBonuses = true;
        RefreshBonusEffects(bonus.Type);
    }

    public bool HasRunFoodBonuses => _playerStats.HasRunFoodBonuses;

    public void ApplyStartingHeroStats(NPCHero hero)
    {
        if (hero == null)
            return;

        var profession = hero.Profession?.Trim();
        var maxHp = 0f;
        var baseDamage = 0f;
        var moveSpeedMultiplier = 1f;

        if (string.Equals(profession, "Barbarian", StringComparison.OrdinalIgnoreCase))
        {
            maxHp = 130f;
            baseDamage = 3.5f;
            moveSpeedMultiplier = 0.8f;
        }
        else if (string.Equals(profession, "Ranger", StringComparison.OrdinalIgnoreCase))
        {
            maxHp = 75f;
            baseDamage = 1.5f;
            moveSpeedMultiplier = 1.15f;
        }

        if (hero.StartingMaxHp > 0f)
            maxHp = hero.StartingMaxHp;
        else if (hero.MaxHp > 0f)
            maxHp = hero.MaxHp;

        if (hero.StartingBaseDamage > 0f)
            baseDamage = hero.StartingBaseDamage;

        if (hero.StartingMoveSpeedMultiplier > 0f)
            moveSpeedMultiplier = hero.StartingMoveSpeedMultiplier;

        if (maxHp > 0f)
            _playerStats.MaxHP = maxHp;
        if (baseDamage > 0f)
            _playerStats.BaseDamage = baseDamage;

        if (moveSpeedMultiplier > 0f)
            GetComponent<PlayerMovement>()?.SetHeroSpeedMultiplier(moveSpeedMultiplier);

        _playerStats.HP = _playerStats.GetMaxHp();
    }

    public void ResetForNewGame()
    {
        Boosts.Clear();
        foreach (var effect in _timedStatEffects.Values)
            if (effect != null) StopCoroutine(effect);
        _timedStatEffects.Clear();
        _hasRunBonuses = false;
        _playerStats.ResetForNewGame();
        GetComponent<PlayerMovement>()?.ResetTemporaryMovementModifiers();
        GetComponent<PlayerMovement>()?.SetHeroSpeedMultiplier(1f);
    }

    public Dictionary<BonusType, float> GetRunFoodBonuses() =>
        _playerStats.GetRunFoodBonuses();

    public void ApplyRunFoodBonuses(IReadOnlyCollection<StatBonus> bonuses)
    {
        if (bonuses == null || bonuses.Count == 0)
            return;

        _hasRunBonuses = true;

        foreach (var bonus in bonuses)
        {
            if (bonus == null)
                continue;

            var increase = _playerStats.AddOrUpgradeRunFoodBonus(bonus);

            if (Mathf.Approximately(increase, 0f))
                continue;

            RefreshBonusEffects(bonus.Type);

            if (bonus.Type == BonusType.MaxHp && increase > 0f)
                PlayerHealth.RestoreHealth(increase);
            else if (bonus.Type == BonusType.MaxHp)
                PlayerHealth.ClampHealth();
            else if (bonus.Type == BonusType.MaxMp && increase > 0f)
                PlayerHealth.RestoreMana(increase);
            else if (bonus.Type == BonusType.MaxMp)
                _playerStats.MP = Mathf.Min(_playerStats.MP, _playerStats.GetMaxMp());
        }
    }

    private void ClearRunStatBonuses()
    {
        if (!_hasRunBonuses)
            return;

        _playerStats.ClearRunBonuses();
        _hasRunBonuses = false;
        PlayerHealth.ClampHealth();
        _playerStats.MP = Mathf.Min(_playerStats.MP, _playerStats.GetMaxMp());

        PlayerAttack.RecalculateDamage();
        if (PlayerStatisticsManager.Instance != null)
        {
            PlayerStatisticsManager.Instance.SetMoveSpeed(
                _playerStats.GetMoveSpeedMultiplier());
        }
        PlayerHealth.RefreshDamageReductionUI();
    }

    public void ApplyTimedStatBonus(StatBonus bonus, float duration)
    {
        if (bonus == null || duration <= 0f)
            return;

        if (_timedStatEffects.TryGetValue(bonus.Type, out var currentEffect))
            StopCoroutine(currentEffect);

        _playerStats.SetTemporaryBonus(bonus);
        _timedStatEffects[bonus.Type] = StartCoroutine(
            RemoveTimedStatBonus(bonus.Type, duration));

        RefreshBonusEffects(bonus.Type);
    }

    private IEnumerator RemoveTimedStatBonus(BonusType type, float duration)
    {
        yield return new WaitForSeconds(duration);

        _playerStats.RemoveTemporaryBonus(type);
        _timedStatEffects.Remove(type);

        RefreshBonusEffects(type);

        if (type == BonusType.MaxHp)
            PlayerHealth.ClampHealth();

        if (type == BonusType.MaxMp)
            _playerStats.MP = Mathf.Min(
                _playerStats.MP,
                _playerStats.GetMaxMp());
    }

    internal void RefreshBonusEffects(BonusType type)
    {
        if (type == BonusType.Damage)
            PlayerAttack.RecalculateDamage();

        if (type == BonusType.MoveSpeed && PlayerStatisticsManager.Instance != null)
            PlayerStatisticsManager.Instance.SetMoveSpeed(
                _playerStats.GetMoveSpeedMultiplier());

        if (type == BonusType.AttackCooldownReduction && PlayerStatisticsManager.Instance != null)
            PlayerStatisticsManager.Instance.SetAttackCooldownPercent(
                _playerStats.GetBonusValue(type) * 100f);

        if (type == BonusType.DamageReduction)
            PlayerHealth.RefreshDamageReductionUI();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Base_Demo" && Instance == this)
        {
            Boosts.Clear();
            ClearRunStatBonuses();
            _playerStats.HP = _playerStats.GetMaxHp();
        }
    }
    
    public void Save()
    {
        var settings = SaveLoadManager.Instance != null
            ? SaveLoadManager.Instance.GetSettings()
            : null;
        if (settings == null)
            return;

        ES3.Save("player_position", transform.position, settings);

        var stats = new PlayerStatsData
        {
            level = _playerStats.Level,

            hp = _playerStats.HP,
            maxHP = _playerStats.MaxHP,

            mp = _playerStats.MP,
            maxMP = _playerStats.MaxMP,

            stamina = _playerStats.Stamina,
            maxStamina = _playerStats.MaxStamina,

            exp = _playerStats.Exp,
            nextLevelExp = _playerStats.NextLevelExp,
            healthRegenerationLevelBonus = _playerStats.LevelHealthRegenerationBonus,
            levelBonuses = _playerStats.GetLevelBonuses(),
            levelFlatBonuses = _playerStats.GetLevelFlatBonuses(),

            baseDamage = _playerStats.BaseDamage,
            totalDamage = _playerStats.TotalDamage,

            physicalResistance = _playerStats.PhysicalResistance,
            magicResistance = _playerStats.MagicResistance,

            shieldResistance = _playerStats.ShieldResistance,
            heroMoveSpeedMultiplier = GetComponent<PlayerMovement>() != null
                ? GetComponent<PlayerMovement>().HeroSpeedMultiplier
                : 1f,

            // weaponID = _playerStats.currentWeapon != null
            //     ? _playerStats.currentWeapon.Id
            //     : null
        };

        ES3.Save("player_stats", stats, settings);
    }

    public void Load()
    {
        Boosts.Clear();
        var settings = SaveLoadManager.Instance != null
            ? SaveLoadManager.Instance.GetSettings()
            : null;
        if (settings == null)
            return;

        if (ES3.KeyExists("player_position", settings))
            transform.position = ES3.Load<Vector3>("player_position", settings);

        if (!ES3.KeyExists("player_stats", settings))
            return;

        var data = ES3.Load<PlayerStatsData>("player_stats", settings);

        _playerStats.Level = data.level;

        _playerStats.HP = data.hp;
        _playerStats.MaxHP = data.maxHP;

        _playerStats.MP = data.mp;
        _playerStats.MaxMP = data.maxMP;

        _playerStats.Stamina = data.stamina;
        _playerStats.MaxStamina = data.maxStamina;

        _playerStats.Exp = data.exp;
        _playerStats.NextLevelExp = data.level <= 1
            ? Mathf.Max(data.nextLevelExp, _playerStats.InitialNextLevelExp)
            : data.nextLevelExp;
        _playerStats.SetLevelHealthRegenerationBonus(
            data.healthRegenerationLevelBonus);
        _playerStats.RestoreLevelBonuses(data.levelBonuses, data.levelFlatBonuses);

        _playerStats.BaseDamage = data.baseDamage;
        _playerStats.TotalDamage = data.totalDamage;

        _playerStats.PhysicalResistance = data.physicalResistance;
        _playerStats.MagicResistance = data.magicResistance;

        _playerStats.ShieldResistance = data.shieldResistance;

        GetComponent<PlayerMovement>()?.SetHeroSpeedMultiplier(
            data.heroMoveSpeedMultiplier > 0f
                ? data.heroMoveSpeedMultiplier
                : 1f);
        
        // if (!string.IsNullOrEmpty(data.weaponID))
        // {
        //     _playerStats.currentWeapon = WeaponDatabase.Get(data.weaponID);
        // }

        PlayerHealth.RefreshResistanceUI();
    }
}

[Serializable]
public class PlayerStatsData
{
    public int level;

    public float hp;
    public float maxHP;

    public float mp;
    public float maxMP;

    public float stamina;
    public float maxStamina;

    public float exp;
    public float nextLevelExp;
    public float healthRegenerationLevelBonus;
    public Dictionary<BonusType, float> levelBonuses;
    public Dictionary<BonusType, float> levelFlatBonuses;

    public float baseDamage;
    public float totalDamage;

    public float physicalResistance;
    public float magicResistance;

    public float shieldResistance;

    public float heroMoveSpeedMultiplier;

    public string weaponID;
}
