using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ResolutionDropdown : MonoBehaviour
{
    private const string WidthKey = "Moonloot.Display.Width";
    private const string HeightKey = "Moonloot.Display.Height";
    [SerializeField] private TMP_Dropdown dropdown;
    private List<Vector2Int> sizes;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Restore()
    {
        if (Application.isEditor || !PlayerPrefs.HasKey(WidthKey)) return;

        var saved = new Vector2Int(PlayerPrefs.GetInt(WidthKey), PlayerPrefs.GetInt(HeightKey));
        var monitor = Screen.mainWindowDisplayInfo;
        if (GetSizes(monitor).Contains(saved))
            Screen.SetResolution(saved.x, saved.y, Screen.fullScreenMode);
    }

    private static List<Vector2Int> GetSizes(DisplayInfo monitor)
    {
        var sizes = new HashSet<Vector2Int>();
        foreach (var mode in Screen.resolutions)
            sizes.Add(new Vector2Int(mode.width, mode.height));

        if (Screen.fullScreenMode != FullScreenMode.ExclusiveFullScreen)
        {
            sizes.Add(new Vector2Int(monitor.width, monitor.height));
            foreach (int height in new[] { 720, 900, 1080, 1440, 2160 })
                sizes.Add(new Vector2Int(height * 16 / 9, height));
        }
        sizes.RemoveWhere(s => s.x <= 0 || s.y <= 0 || s.x > monitor.width || s.y > monitor.height);
        var result = new List<Vector2Int>(sizes);
        result.Sort((a, b) => a.x == b.x ? b.y.CompareTo(a.y) : b.x.CompareTo(a.x));
        return result;
    }

    private void OnEnable()
    {
        sizes = GetSizes(Screen.mainWindowDisplayInfo);
        var current = new Vector2Int(Screen.width, Screen.height);
        if (!sizes.Contains(current)) sizes.Insert(0, current);
        dropdown.ClearOptions();
        dropdown.AddOptions(sizes.ConvertAll(size => $"{size.x} × {size.y}"));
        dropdown.SetValueWithoutNotify(sizes.IndexOf(current));
        dropdown.RefreshShownValue();
        dropdown.onValueChanged.AddListener(Select);
    }

    private void OnDisable() => dropdown.onValueChanged.RemoveListener(Select);

    private void Select(int index)
    {
        var size = sizes[index];
        Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
        if (Application.isEditor) return;
        PlayerPrefs.SetInt(WidthKey, size.x);
        PlayerPrefs.SetInt(HeightKey, size.y);
        PlayerPrefs.Save();
    }

    public static void AddToOptions(RectTransform aimRow)
    {
        var container = (RectTransform)aimRow.parent;
        var layout = container.GetComponent<VerticalLayoutGroup>();
        bool legacyLayout = layout != null && layout.enabled;
        // The older village panel uses a vertical list in the middle. Its left margin is free.
        Transform parent = legacyLayout ? container.parent : container;
        if (parent.Find("Resolution") != null) return;
        var template = Resources.Load<GameObject>("ResolutionSetting");
        if (template == null)
        {
            Debug.LogError("Missing ResolutionSetting prefab.", aimRow);
            return;
        }
        var row = Instantiate(template, parent, false);
        row.name = "Resolution";
        var rect = (RectTransform)row.transform;
        if (legacyLayout)
        {
            rect.anchorMin = new Vector2(0.015f, 0.83f);
            rect.anchorMax = new Vector2(0.29f, 0.93f);
        }
        else
        {
            rect.anchorMin = new Vector2(aimRow.anchorMin.x, 0.489f);
            rect.anchorMax = new Vector2(aimRow.anchorMax.x, 0.552f);
        }
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
