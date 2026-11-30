using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerBoosts : MonoBehaviour
{
    private readonly Dictionary<PickupBoostKind, Coroutine> timers = new();
    private Player player;
    private float shieldRemaining;

    private void Awake() => player = GetComponent<Player>();

    public bool TryApply(BoostDefinitionSO boost)
    {
        if (boost == null || boost.Duration <= 0f || boost.Value <= 0f ||
            player.PlayerHealth == null || !player.PlayerHealth.IsAlive)
            return false;

        if (timers.TryGetValue(boost.Kind, out var timer))
            StopCoroutine(timer);

        if (boost.Kind == PickupBoostKind.Shield)
            shieldRemaining = boost.Value;
        else
            SetStat(boost.Kind, boost.Value);

        if (StatusEffectUIManager.Instance != null)
            StatusEffectUIManager.Instance.ShowBoost(boost);
        timers[boost.Kind] = StartCoroutine(RunBoost(boost));
        return true;
    }

    private IEnumerator RunBoost(BoostDefinitionSO boost)
    {
        if (boost.Kind == PickupBoostKind.HealingPerSecond)
        {
            var remaining = boost.Duration;
            while (remaining > 0f)
            {
                var interval = Mathf.Min(1f, remaining);
                yield return new WaitForSeconds(interval);
                player.PlayerHealth.RestoreHealth(boost.Value * interval);
                remaining -= interval;
            }
        }
        else if (boost.Kind == PickupBoostKind.MoveSpeed && boost.FadeMoveSpeed)
        {
            var elapsed = 0f;
            var nextUiRefresh = 0.1f;
            while (elapsed < boost.Duration)
            {
                yield return null;
                if (Time.deltaTime <= 0f)
                    continue;

                elapsed += Time.deltaTime;
                var percent = Mathf.Lerp(boost.Value, 0f, elapsed / boost.Duration);
                player.PlayerStats.SetPickupBonus(BonusType.MoveSpeed, percent);
                if (elapsed >= nextUiRefresh)
                {
                    player.RefreshBonusEffects(BonusType.MoveSpeed);
                    nextUiRefresh = elapsed + 0.1f;
                }
            }
        }
        else
        {
            yield return new WaitForSeconds(boost.Duration);
        }

        RemoveEffect(boost.Kind);
        timers.Remove(boost.Kind);
    }

    public float AbsorbDamage(float damage)
    {
        if (shieldRemaining <= 0f || damage <= 0f)
            return damage;

        var absorbed = Mathf.Min(shieldRemaining, damage);
        shieldRemaining -= absorbed;
        if (shieldRemaining > 0f && StatusEffectUIManager.Instance != null)
            StatusEffectUIManager.Instance.SetShieldPoints(shieldRemaining);
        if (shieldRemaining <= 0f && timers.TryGetValue(PickupBoostKind.Shield, out var timer))
        {
            StopCoroutine(timer);
            timers.Remove(PickupBoostKind.Shield);
            RemoveEffect(PickupBoostKind.Shield);
        }
        return damage - absorbed;
    }

    private void SetStat(PickupBoostKind kind, float value)
    {
        BonusType type;
        switch (kind)
        {
            case PickupBoostKind.MoveSpeed: type = BonusType.MoveSpeed; break;
            case PickupBoostKind.AttackCooldownReduction: type = BonusType.AttackCooldownReduction; break;
            case PickupBoostKind.Damage: type = BonusType.Damage; break;
            default: return;
        }
        player.PlayerStats.SetPickupBonus(type, value);
        player.RefreshBonusEffects(type);
    }

    private void RemoveEffect(PickupBoostKind kind)
    {
        if (kind == PickupBoostKind.Shield)
            shieldRemaining = 0f;
        else
            SetStat(kind, 0f);

        if (StatusEffectUIManager.Instance != null)
            StatusEffectUIManager.Instance.HideBoost(kind);
    }

    public void Clear()
    {
        StopAllCoroutines();
        foreach (var kind in timers.Keys)
            RemoveEffect(kind);
        timers.Clear();
    }

    private void OnDisable() => Clear();
}
