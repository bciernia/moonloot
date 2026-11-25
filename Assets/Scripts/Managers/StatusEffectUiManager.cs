using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StatusEffectUIManager : Singleton<StatusEffectUIManager>
{
    [SerializeField] private GameObject effectPrefab;   
    [SerializeField] private Transform effectsContainer;

    private readonly Dictionary<string, GameObject> activeEffectIcons = new();
    private TMP_Text shieldPoints;

    public GameObject CreateEffectUI(Effect effect)
    {
        if (effectPrefab == null || effectsContainer == null)
            return null;

        var icon = Instantiate(effectPrefab, effectsContainer);
        SetIconContent(icon, effect.Name, effect.Description, effect.Icon);
        return icon;
    }

    public void ShowBoost(BoostDefinitionSO boost)
    {
        if (effectPrefab == null || effectsContainer == null)
            return;

        var localization = LocalizationManager.Instance;
        var title = localization != null ? localization.Translate(boost.DisplayName) : boost.DisplayName;
        var description = localization != null ? localization.Translate(boost.Description) : boost.Description;
        description = description?.Replace("{value}", boost.Value.ToString("0.##"))
            .Replace("{duration}", boost.Duration.ToString("0.##"));
        var icon = ShowIcon("boost/" + boost.Kind, title, description, boost.Icon);
        if (boost.Kind == PickupBoostKind.Shield)
        {
            shieldPoints = icon.GetComponentInChildren<TMP_Text>(true);
            if (shieldPoints != null)
            {
                shieldPoints.gameObject.SetActive(true);
                SetShieldPoints(boost.Value);
            }
        }
    }

    public void SetShieldPoints(float amount)
    {
        if (shieldPoints != null)
            shieldPoints.SetText("<mark=#142034DD>{0}</mark>", Mathf.Ceil(amount));
    }

    public void HideBoost(PickupBoostKind kind)
    {
        if (kind == PickupBoostKind.Shield)
            shieldPoints = null;
        RemoveEffectUI("boost/" + kind);
    }

    private GameObject ShowIcon(string key, string title, string description, Sprite sprite)
    {
        if (!activeEffectIcons.TryGetValue(key, out var existing) || existing == null)
        {
            existing = Instantiate(effectPrefab, effectsContainer);
            activeEffectIcons[key] = existing;
        }
        SetIconContent(existing, title, description, sprite);
        return existing;
    }

    private static void SetIconContent(GameObject icon, string title, string description, Sprite sprite)
    {
        var tooltip = icon.GetComponent<TooltipTrigger>();
        tooltip.header = title;
        tooltip.content = description;
        icon.GetComponent<Image>().sprite = sprite;
    }
    
    
    public void RemoveEffectUI(string effectName)
    {
        if (activeEffectIcons.TryGetValue(effectName, out var icon))
        {
            Destroy(icon);
            activeEffectIcons.Remove(effectName);
        }
    }
}
