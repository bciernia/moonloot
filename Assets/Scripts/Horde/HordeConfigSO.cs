using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "HordeConfig", menuName = "Horde/Horde Config")]
public class HordeConfigSO : ScriptableObject
{
    public List<HordeData> hordes;

    [Header("Boost drops")]
    [SerializeField] private BoostPickup[] boostDrops;
    [SerializeField, Range(0f, 100f)] private float normalBoostChance = 7f;
    [SerializeField, Range(0f, 100f)] private float eliteBoostChance = 9f;
    [Tooltip("Each uncollected pickup multiplies the next drop chance by this value.")]
    [SerializeField, Range(0f, 1f)] private float chanceMultiplierPerGroundBoost = 0.97f;
    [Tooltip("Maximum number of uncollected boosts of each effect kind in one scene.")]
    [SerializeField, Min(0)] private int maxGroundBoostsPerKind = 5;
    private readonly List<BoostPickup> eligibleBoostDrops = new();

    public BoostPickup RollBoostDrop(EnemyStatistics enemy)
    {
        if (enemy == null || enemy.IsBoss || boostDrops == null || boostDrops.Length == 0)
            return null;

        var scene = enemy.gameObject.scene;
        var groundBoosts = BoostPickup.CountAvailableInScene(scene);
        var baseChance = enemy.IsElite ? eliteBoostChance : normalBoostChance;
        var chance = baseChance * Mathf.Pow(chanceMultiplierPerGroundBoost, groundBoosts);
        if (chance <= 0f || UnityEngine.Random.value * 100f > chance)
            return null;

        eligibleBoostDrops.Clear();
        foreach (var pickup in boostDrops)
            if (pickup != null && pickup.CanDropInScene(scene, maxGroundBoostsPerKind))
                eligibleBoostDrops.Add(pickup);

        return eligibleBoostDrops.Count == 0
            ? null
            : eligibleBoostDrops[UnityEngine.Random.Range(0, eligibleBoostDrops.Count)];
    }
    
    [Header("Scaling")]
    public float enemyGrowth = 1.2f;
    public float eliteRatioGrowth = 0.02f;
    public float hpGrowth = 0.12f;
    public float damageGrowth = 0.08f;
    public float goldGrowth = 1.15f;

    [Header("Limits")]
    public int maxEnemies = 200;
    public float maxHpMultiplier = 10f;
    public float maxDamageMultiplier = 5f;

    public HordeData GetHorde(int index)
    {
        if (index < hordes.Count)
            return hordes[index];

        return GenerateHorde(index);
    }
    
    private HordeData GenerateHorde(int index)
    {
        var hordeNumber = index + 1;

        var totalEnemies = Mathf.RoundToInt(
            Mathf.Min(5 * Mathf.Pow(enemyGrowth, hordeNumber), maxEnemies)
        );

        var eliteCount = Mathf.FloorToInt(totalEnemies * Mathf.Min(0.1f + hordeNumber * eliteRatioGrowth, 0.5f));
        var bossCount = hordeNumber % 5 == 0 ? 1 : 0;

        var normalCount = totalEnemies - eliteCount - bossCount;

        var hpMultiplier = Mathf.Min(1f + hordeNumber * hpGrowth, maxHpMultiplier);
        var damageMultiplier = Mathf.Min(1f + hordeNumber * damageGrowth, maxDamageMultiplier);

        var gold = Mathf.RoundToInt(100 * Mathf.Pow(goldGrowth, hordeNumber));

        var objective = GetRandomObjective(hordeNumber);
        
        return new HordeData
        {
            number = hordeNumber,
            normalEnemies = normalCount,
            eliteEnemies = eliteCount,
            bossEnemies = bossCount,
            hpMultiplier = hpMultiplier,
            damageMultiplier = damageMultiplier,
            goldReward = gold,
            objective = objective
        };
    }
    
    private HordeObjective GetRandomObjective(int hordeNumber)
    {
        return HordeObjective.NightExploration;
        
        if (hordeNumber < 3)
            return HordeObjective.KillAll;

        return EnumUtils.GetRandomEnum<HordeObjective>();
    }
}

[Serializable]
public class HordeData
{
    [Header("Horde Info")]
    public int number;

    public HordeObjective objective;

    [Header("Enemies Count")]
    public int normalEnemies;
    public int eliteEnemies;
    public int bossEnemies;

    [Header("Rewards")]
    public int goldReward;

    [Header("Scaling")]
    [Range(0.5f, 5f)] public float hpMultiplier = 1f;
    [Range(0.5f, 5f)] public float damageMultiplier = 1f;
}
