using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "NightLocation", menuName = "Horde/NightLocation")]
public class NightLocationSO : ScriptableObject
{
    [Header("Visuals")] public string Title;

    [TextArea(3, 6)] public string Description;

    public Sprite PreviewImage;

    [Header("Night Type")] public NightLocationType NightType;

    [Header("Scene")] public string SceneName;
    [Tooltip("Additional layouts for this destination. The main scene and each distinct alternative have the same chance.")]
    [SerializeField] private NightLocationSO[] _alternativeLayouts = System.Array.Empty<NightLocationSO>();

    public EnemyPoolSO EnemyPool;
    public ItemPoolSO ItemPool;
    public ObligatoryItemPoolSO ObligatoryItemPool;
    
    public List<NightReward> Rewards;

// public SceneReference Scene;
    // public AudioClip Music;
    public Color AmbientColor;
    public HordeMutation ForcedMutation;
    
    public float DifficultyModifier = 1;
    // public List<LootTable> ExtraLoot;
    
    [Header("Boss config")]
    public bool IsBossArena;
    public MoonData BossMoon;

    public string RollSceneName()
    {
        if (_alternativeLayouts == null || _alternativeLayouts.Length == 0)
            return SceneName;

        var scenes = SceneNames().Distinct(System.StringComparer.OrdinalIgnoreCase).ToArray();
        return scenes[Random.Range(0, scenes.Length)];
    }

    public bool ContainsScene(string sceneName) =>
        SceneNames().Contains(sceneName, System.StringComparer.OrdinalIgnoreCase);

    private IEnumerable<string> SceneNames()
    {
        yield return SceneName;
        if (_alternativeLayouts == null)
            yield break;

        foreach (var layout in _alternativeLayouts)
        {
            if (layout != null && !string.IsNullOrWhiteSpace(layout.SceneName))
                yield return layout.SceneName;
        }
    }
}

