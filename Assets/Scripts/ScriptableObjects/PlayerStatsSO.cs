using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "PlayerStats", menuName = "Player Stats")]
public class PlayerStatsSO : ScriptableObject
{
    [Header("Configuration")] public int Level;

    [Header("Health")] public float HP;
    public float MaxHP;
    [Min(0f)] public float BaseHealthRegenerationPerSecond = 1f / 3f;

    [Header("Mana")] public float MP;
    public float MaxMP;
    
    [Header("Mana")] public float Stamina;
    public float MaxStamina;
    
    [Header("EXP")] public float Exp;
    public float NextLevelExp;
    public float InitialNextLevelExp;
    [Range(1f, 100f)] public float ExpMultiplier;

    public float BaseDamage;
    public float TotalDamage;

    public float PhysicalResistance = 0;
    public float MagicResistance = 0;

    public float AttackCooldownReduction { get; set; } = 1f;
    
    [Range(0, 3)]
    public float ShieldResistance = 1; //Wartość procentowa 1 = 100%, 0.5 - 50%, 1.5 - 150%
    
    [FormerlySerializedAs("CurrentWeapon")] public Weapon currentWeapon;

    private Dictionary<BonusType, float> _npcBonuses = new();
    private Dictionary<BonusType, float> _eqBonuses = new();
    private Dictionary<BonusType, float> _npcFlatBonuses = new();
    private Dictionary<BonusType, float> _eqFlatBonuses = new();
    private Dictionary<BonusType, float> _levelBonuses = new();
    private Dictionary<BonusType, float> _levelFlatBonuses = new();
    private Dictionary<BonusType, float> _tavernBonuses = new();
    private Dictionary<BonusType, float> _tavernFlatBonuses = new();
    private Dictionary<BonusType, float> _temporaryBonuses = new();
    private readonly Dictionary<BonusType, float> _pickupBonuses = new();
    private Dictionary<BonusType, float> _temporaryFlatBonuses = new();
    private Dictionary<BonusType, float> _runBonuses = new();
    private Dictionary<BonusType, float> _runFlatBonuses = new();
    private Dictionary<BonusType, float> _runFoodBonuses = new();
    private Dictionary<BonusType, float> _runFoodFlatBonuses = new();
    private float _levelHealthRegenerationBonus;
    private float _initialMaxHp, _initialMaxMp, _initialMaxStamina;
    private float _initialBaseDamage, _initialPhysicalResistance, _initialMagicResistance, _initialShieldResistance;
    private bool _initialValuesCaptured;

    private void OnEnable()
    {
        _initialMaxHp = MaxHP;
        _initialMaxMp = MaxMP;
        _initialMaxStamina = MaxStamina;
        _initialBaseDamage = BaseDamage;
        _initialPhysicalResistance = PhysicalResistance;
        _initialMagicResistance = MagicResistance;
        _initialShieldResistance = ShieldResistance;
        _initialValuesCaptured = true;
    }

    public void ResetForNewGame()
    {
        if (!_initialValuesCaptured)
        {
            Debug.LogError("Cannot reset player stats: initial values were not captured.", this);
            return;
        }

        ResetNpcBonuses();
        ResetTavernBonuses();
        ResetEquipmentBonuses();
        ResetEquipmentFlatBonuses();
        ResetTemporaryBonuses();
        ClearRunBonuses();

        MaxHP = _initialMaxHp;
        MaxMP = _initialMaxMp;
        MaxStamina = _initialMaxStamina;
        BaseDamage = _initialBaseDamage;
        TotalDamage = _initialBaseDamage;
        PhysicalResistance = _initialPhysicalResistance;
        MagicResistance = _initialMagicResistance;
        ShieldResistance = _initialShieldResistance;
        AttackCooldownReduction = 1f;
        currentWeapon = null;
        ResetPlayerStats();
        Stamina = MaxStamina;
    }

    public float LevelHealthRegenerationBonus => _levelHealthRegenerationBonus;

    public Dictionary<BonusType, float> GetLevelBonuses() => new(_levelBonuses);
    public Dictionary<BonusType, float> GetLevelFlatBonuses() => new(_levelFlatBonuses);

    public void RestoreLevelBonuses(Dictionary<BonusType, float> bonuses, Dictionary<BonusType, float> flatBonuses)
    {
        _levelBonuses = bonuses != null ? new Dictionary<BonusType, float>(bonuses) : new Dictionary<BonusType, float>();
        _levelFlatBonuses = flatBonuses != null ? new Dictionary<BonusType, float>(flatBonuses) : new Dictionary<BonusType, float>();
    }
    
    public void ResetPlayerStats()
    {
        _levelBonuses.Clear();
        _levelFlatBonuses.Clear();
        HP = GetMaxHp();
        MP = GetMaxMp();
        Level = 1;
        Exp = 0;
        NextLevelExp = InitialNextLevelExp;
        _levelHealthRegenerationBonus = 0f;
    }

    public void RecalculateResistances(float physical)
    {
        PhysicalResistance = physical;

        GetPhysicalReductionPercent();
    }
    
    public float GetPhysicalReductionPercent()
    {
        var damageMultiplier = 100f / (100f + PhysicalResistance * 2f);
        return (1f - damageMultiplier) * 100f;
    }
    
    // public float GetMagicReductionPercent()
    // {
    //     var magicMultiplier = 100f / (100f + MagicResistance);
    //     var finalMultiplier = magicMultiplier * ShieldResistance;
    //
    //     return (1f - finalMultiplier) * 100f;
    // }

    public void AddNpcBonus(StatBonus bonus)
    {
        if (bonus.Type == BonusType.Damage ||
            bonus.Type == BonusType.MoveSpeed ||
            bonus.Type == BonusType.CritChance ||
            bonus.Type == BonusType.AttackCooldownReduction ||
            bonus.Type == BonusType.DamageReduction)
        {
            var normalized = bonus.Value / 100f;

            if (_npcBonuses.ContainsKey(bonus.Type))
                _npcBonuses[bonus.Type] += normalized;
            else
                _npcBonuses[bonus.Type] = normalized;

            return;
        }

        if (_npcFlatBonuses.ContainsKey(bonus.Type))
            _npcFlatBonuses[bonus.Type] += bonus.Value;
        else
            _npcFlatBonuses[bonus.Type] = bonus.Value;
    }
    
    public void AddLevelBonus(StatBonus bonus)
    {
        if (bonus.Type == BonusType.HealthRegeneration)
        {
            _levelHealthRegenerationBonus = Mathf.Max(
                0f,
                _levelHealthRegenerationBonus + bonus.Value);
            return;
        }

        if (bonus.Type == BonusType.Damage ||
            bonus.Type == BonusType.MoveSpeed ||
            bonus.Type == BonusType.CritChance ||
            bonus.Type == BonusType.AttackCooldownReduction ||
            bonus.Type == BonusType.DamageReduction)
        {
            var normalized = bonus.Value / 100f;

            if (_levelBonuses.ContainsKey(bonus.Type))
                _levelBonuses[bonus.Type] += normalized;
            else
                _levelBonuses[bonus.Type] = normalized;

            return;
        }

        if (_levelFlatBonuses.ContainsKey(bonus.Type))
            _levelFlatBonuses[bonus.Type] += bonus.Value;
        else
            _levelFlatBonuses[bonus.Type] = bonus.Value;
    }
    
    private float GetMultiplier(BonusType type)
    {
        var total = 1f;

        if (_npcBonuses.TryGetValue(type, out var npc))
            total += npc;

        if (_eqBonuses.TryGetValue(type, out var eq))
            total += eq;
        
        if (_levelBonuses.TryGetValue(type, out var level))
            total += level;
        
        if (_tavernBonuses.TryGetValue(type, out var tavern))
            total += tavern;

        total += GetTemporaryPercent(type);

        if (_runBonuses.TryGetValue(type, out var run))
            total += run;

        if (_runFoodBonuses.TryGetValue(type, out var runFood))
            total += runFood;

        return total;
    }

    private float GetNpcBonus(BonusType type)
    {
        return _npcBonuses.GetValueOrDefault(type, 0f);
    }

    public float GetMoveSpeedMultiplier()
    {
        return GetMultiplier(BonusType.MoveSpeed);
    }

    public float GetDamageBonusMultiplier()
    {
        return GetMultiplier(BonusType.Damage);
    }

    public float GetCritChanceBonusMultiplier()
    {
        return GetMultiplier(BonusType.CritChance);
    }

    public float GetCritMultiplier()
    {
        var baseCrit = 1.5f;

        var bonus = 0f;

        bonus += _npcFlatBonuses.GetValueOrDefault(BonusType.CritMultiplier, 0f);
        bonus += _eqFlatBonuses.GetValueOrDefault(BonusType.CritMultiplier, 0f);
        bonus += _levelFlatBonuses.GetValueOrDefault(BonusType.CritMultiplier, 0f);
        bonus += _tavernFlatBonuses.GetValueOrDefault(BonusType.CritMultiplier, 0f);
        bonus += _temporaryFlatBonuses.GetValueOrDefault(BonusType.CritMultiplier, 0f);
        bonus += _runFlatBonuses.GetValueOrDefault(BonusType.CritMultiplier, 0f);
        bonus += _runFoodFlatBonuses.GetValueOrDefault(BonusType.CritMultiplier, 0f);

        return baseCrit + bonus;
    }
    
    public float GetBonusValue(BonusType type)
    {
        var total = 0f;

        total += _npcBonuses.GetValueOrDefault(type, 0f);
        total += _eqBonuses.GetValueOrDefault(type, 0f);
        total += _levelBonuses.GetValueOrDefault(type, 0f);
        total += _tavernBonuses.GetValueOrDefault(type, 0f);
        total += GetTemporaryPercent(type);
        total += _runBonuses.GetValueOrDefault(type, 0f);
        total += _runFoodBonuses.GetValueOrDefault(type, 0f);

        return total;
    }
    
    
    private float GetNpcFlatBonus(BonusType type)
    {
        return _npcFlatBonuses.GetValueOrDefault(type, 0f);
    }
    
    private float GetEqFlatBonus(BonusType type)
    {
        return _eqFlatBonuses.GetValueOrDefault(type, 0f);
    }    
    
    private float GetLevelFlatBonus(BonusType type)
    {
        return _levelFlatBonuses.GetValueOrDefault(type, 0f);
    }    
    
    
    private float GetTavernFlatBonus(BonusType type)
    {
        return _tavernFlatBonuses.GetValueOrDefault(type, 0f);
    }

    public float GetMaxHp() => MaxHP + GetNpcFlatBonus(BonusType.MaxHp) + GetEqFlatBonus(BonusType.MaxHp) + GetLevelFlatBonus(BonusType.MaxHp) + GetTavernFlatBonus(BonusType.MaxHp) + _temporaryFlatBonuses.GetValueOrDefault(BonusType.MaxHp, 0f) + _runFlatBonuses.GetValueOrDefault(BonusType.MaxHp, 0f) + _runFoodFlatBonuses.GetValueOrDefault(BonusType.MaxHp, 0f);
    public float GetMaxMp() => MaxMP + GetNpcFlatBonus(BonusType.MaxMp) + _temporaryFlatBonuses.GetValueOrDefault(BonusType.MaxMp, 0f) + _runFlatBonuses.GetValueOrDefault(BonusType.MaxMp, 0f) + _runFoodFlatBonuses.GetValueOrDefault(BonusType.MaxMp, 0f);

    public float GetHealthRegenerationPerSecond()
    {
        var bonuses =
            _npcFlatBonuses.GetValueOrDefault(BonusType.HealthRegeneration, 0f) +
            _eqFlatBonuses.GetValueOrDefault(BonusType.HealthRegeneration, 0f) +
            _tavernFlatBonuses.GetValueOrDefault(BonusType.HealthRegeneration, 0f) +
            _temporaryFlatBonuses.GetValueOrDefault(BonusType.HealthRegeneration, 0f) +
            _runFlatBonuses.GetValueOrDefault(BonusType.HealthRegeneration, 0f) +
            _runFoodFlatBonuses.GetValueOrDefault(BonusType.HealthRegeneration, 0f);

        return Mathf.Clamp(
            BaseHealthRegenerationPerSecond + _levelHealthRegenerationBonus + bonuses,
            0f,
            1f);
    }

    public void SetLevelHealthRegenerationBonus(float value)
    {
        _levelHealthRegenerationBonus = Mathf.Max(0f, value);
    }

    public bool HasRunFoodBonuses =>
        _runFoodBonuses.Count > 0 || _runFoodFlatBonuses.Count > 0;

    public Dictionary<BonusType, float> GetRunFoodBonuses()
    {
        var bonuses = new Dictionary<BonusType, float>();

        foreach (var pair in _runFoodBonuses)
            bonuses[pair.Key] = pair.Value * 100f;

        foreach (var pair in _runFoodFlatBonuses)
            bonuses[pair.Key] = pair.Value;

        return bonuses;
    }

    public float AddOrUpgradeRunFoodBonus(StatBonus bonus)
    {
        if (IsPercentageBonus(bonus.Type))
        {
            var hasCurrentValue = _runFoodBonuses.TryGetValue(bonus.Type, out var currentNormalized);
            var currentValue = currentNormalized * 100f;
            var upgradedValue = hasCurrentValue
                ? Mathf.Max(currentValue, bonus.Value)
                : bonus.Value;
            _runFoodBonuses[bonus.Type] = upgradedValue / 100f;
            _runFoodFlatBonuses.Remove(bonus.Type);
            return upgradedValue - currentValue;
        }

        var hasCurrentFlatValue = _runFoodFlatBonuses.TryGetValue(bonus.Type, out var currentFlatValue);
        var upgradedFlatValue = hasCurrentFlatValue
            ? Mathf.Max(currentFlatValue, bonus.Value)
            : bonus.Value;
        _runFoodFlatBonuses[bonus.Type] = upgradedFlatValue;
        _runFoodBonuses.Remove(bonus.Type);
        return upgradedFlatValue - currentFlatValue;
    }

    public void SetRunBonus(StatBonus bonus)
    {
        if (IsPercentageBonus(bonus.Type))
        {
            _runBonuses[bonus.Type] =
                _runBonuses.GetValueOrDefault(bonus.Type, 0f) + bonus.Value / 100f;
            _runFlatBonuses.Remove(bonus.Type);
            return;
        }

        _runFlatBonuses[bonus.Type] =
            _runFlatBonuses.GetValueOrDefault(bonus.Type, 0f) + bonus.Value;
        _runBonuses.Remove(bonus.Type);
    }

    public void ClearRunBonuses()
    {
        _runBonuses.Clear();
        _runFlatBonuses.Clear();
        _runFoodBonuses.Clear();
        _runFoodFlatBonuses.Clear();
    }

    private bool IsPercentageBonus(BonusType type)
    {
        return type == BonusType.Damage ||
               type == BonusType.MoveSpeed ||
               type == BonusType.CritChance ||
               type == BonusType.AttackCooldownReduction ||
               type == BonusType.DamageReduction;
    }

    public void SetTemporaryBonus(StatBonus bonus)
    {
        RemoveTemporaryBonus(bonus.Type);

        if (bonus.Type == BonusType.Damage ||
            bonus.Type == BonusType.MoveSpeed ||
            bonus.Type == BonusType.CritChance ||
            bonus.Type == BonusType.AttackCooldownReduction ||
            bonus.Type == BonusType.DamageReduction)
        {
            _temporaryBonuses[bonus.Type] = bonus.Value / 100f;
            return;
        }

        _temporaryFlatBonuses[bonus.Type] = bonus.Value;
    }

    public void RemoveTemporaryBonus(BonusType type)
    {
        _temporaryBonuses.Remove(type);
        _temporaryFlatBonuses.Remove(type);
    }

    public void SetPickupBonus(BonusType type, float percent)
    {
        if (percent <= 0f)
            _pickupBonuses.Remove(type);
        else
            _pickupBonuses[type] = percent / 100f;
    }

    private float GetTemporaryPercent(BonusType type)
    {
        var potion = _temporaryBonuses.GetValueOrDefault(type, 0f);
        if (!_pickupBonuses.TryGetValue(type, out var pickup))
            return potion;
        return potion < 0f ? potion + pickup : Mathf.Max(potion, pickup);
    }

    public void ResetTemporaryBonuses()
    {
        _pickupBonuses.Clear();
        _temporaryBonuses.Clear();
        _temporaryFlatBonuses.Clear();
    }
    
    public void ResetEquipmentBonuses()
    {
        _eqBonuses.Clear();
    }
    
    public void ResetEquipmentFlatBonuses()
    {
        _eqFlatBonuses.Clear();
    }
    
    public void AddEquipmentBonus(StatBonus bonus)
    {
        var normalized = bonus.Value / 100f;

        if (bonus.Type == BonusType.Damage ||
            bonus.Type == BonusType.MoveSpeed ||
            bonus.Type == BonusType.CritChance ||
            bonus.Type == BonusType.AttackCooldownReduction ||
            bonus.Type == BonusType.DamageReduction)
        {
            if (_eqBonuses.ContainsKey(bonus.Type))
                _eqBonuses[bonus.Type] += normalized;
            else
                _eqBonuses[bonus.Type] = normalized;

            return;
        }

        if (_eqFlatBonuses.ContainsKey(bonus.Type))
            _eqFlatBonuses[bonus.Type] += bonus.Value;
        else
            _eqFlatBonuses[bonus.Type] = bonus.Value;
    }
    
    public void AddTavernBonus(StatBonus bonus)
    {
        if (bonus.Type == BonusType.Damage ||
            bonus.Type == BonusType.MoveSpeed ||
            bonus.Type == BonusType.CritChance ||
            bonus.Type == BonusType.AttackCooldownReduction ||
            bonus.Type == BonusType.DamageReduction)
        {
            var normalized = bonus.Value / 100f;

            if (_tavernBonuses.ContainsKey(bonus.Type))
                _tavernBonuses[bonus.Type] += normalized;
            else
                _tavernBonuses[bonus.Type] = normalized;

            return;
        }

        if (_tavernFlatBonuses.ContainsKey(bonus.Type))
            _tavernFlatBonuses[bonus.Type] += bonus.Value;
        else
            _tavernFlatBonuses[bonus.Type] = bonus.Value;
    }
    
    public void ResetNpcBonuses()
    {
        _npcBonuses.Clear();
        _npcFlatBonuses.Clear();
    }
    
    public void ResetTavernBonuses()
    {
        _tavernBonuses.Clear();
        _tavernFlatBonuses.Clear();
    }
}
