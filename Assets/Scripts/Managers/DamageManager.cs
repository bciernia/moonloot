using System;
using TMPro;
using UnityEngine;

public class FloatingTextManager : Singleton<FloatingTextManager>
{
    [SerializeField] private FloatingText textPrefab;

    public void ShowDamageText(float damageAmount, Transform parent)
    {
        var floatingText = Instantiate(textPrefab, parent);
        floatingText.SetDamageText(damageAmount);
    }
    
    public void ShowHealText(float damageAmount, Transform parent)
    {
        var floatingText = Instantiate(textPrefab, parent);
        floatingText.SetHealText(damageAmount);
    }
    
    public void ShowManaText(float damageAmount, Transform parent)
    {
        var floatingText = Instantiate(textPrefab, parent);
        floatingText.SetManaText(damageAmount);
    }
    
    public void ShowText(string text, Transform parent)
    {
        var floatingText = Instantiate(textPrefab, parent);
        floatingText.SetFloatingText(text);
    }

    public void ShowBoostText(PickupBoostKind kind, Transform parent)
    {
        var message = kind switch
        {
            PickupBoostKind.MoveSpeed => "SPEED UP",
            PickupBoostKind.AttackCooldownReduction => "FASTER ATTACKS",
            PickupBoostKind.Damage => "MORE DAMAGE",
            PickupBoostKind.HealingPerSecond => "REGENERATION",
            PickupBoostKind.Shield => "SHIELD",
            _ => string.Empty
        };

        if (string.IsNullOrEmpty(message))
            return;

        var floatingText = Instantiate(textPrefab, parent);
        floatingText.transform.localPosition += Vector3.up * 1.25f;
        floatingText.SetBoostText(message);
    }
    
    public void ShowWarningText(string text, Transform parent)
    {
        var floatingText = Instantiate(textPrefab, parent);
        floatingText.SetFloatingWarningText(text);
    }    
    
    public void ShowErrorText(string text, Transform parent)
    {
        var floatingText = Instantiate(textPrefab, parent);
        floatingText.SetFloatingErrorText(text);
    }

    public void ShowGoldText(int goldForEnemy, Transform parent)
    {
        var floatingText = Instantiate(textPrefab, parent);
        floatingText.SetFloatingGoldText($"+{goldForEnemy}");
    }
}
