using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class AimModeDropdown : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown dropdown;
    private GameLanguage? _shownLanguage;

    private void Start()
    {
#if UNITY_STANDALONE || UNITY_EDITOR
        ResolutionDropdown.AddToOptions((RectTransform)dropdown.transform.parent);
#endif
        RefreshOptions();
        dropdown.SetValueWithoutNotify(
            (int)SettingsManager.Instance.AimMode);
        dropdown.RefreshShownValue();

        dropdown.onValueChanged.AddListener(OnValueChanged);
    }

    private void Update()
    {
        if (LocalizationManager.Instance != null &&
            _shownLanguage != LocalizationManager.Instance.CurrentLanguage)
            RefreshOptions();
    }

    private void RefreshOptions()
    {
        if (dropdown == null)
            return;

        var selected = dropdown.value;
        var localization = LocalizationManager.Instance;
        var options = new List<TMP_Dropdown.OptionData>
        {
            new(localization?.Translate("ARROWS") ?? "ARROWS"),
            new(localization?.Translate("MOUSE") ?? "MOUSE")
        };
        dropdown.ClearOptions();
        dropdown.AddOptions(options);
        dropdown.SetValueWithoutNotify(Mathf.Clamp(selected, 0, options.Count - 1));
        dropdown.RefreshShownValue();
        _shownLanguage = localization?.CurrentLanguage;
    }

    private void OnDestroy()
    {
        dropdown.onValueChanged.RemoveListener(OnValueChanged);
    }

    private void OnValueChanged(int value)
    {
        SettingsManager.Instance.SetAimMode(value);
    }
}
