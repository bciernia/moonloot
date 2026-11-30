using System.Linq;
using TMPro;
using UnityEngine;

public class DeathRunSummary : MonoBehaviour
{
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text labelTemplate;
    [SerializeField] private TMP_Text valueTemplate;

    public void Populate(RunStatistics run, Player player)
    {
        SetLabel(title, "Adventure summary");
        var seconds = Mathf.FloorToInt(run.PlaySeconds);
        var time = seconds >= 3600
            ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}"
            : $"{seconds / 60}:{seconds % 60:00}";
        var journal = player.GetComponent<QuestJournal>();
        var rows = new (string label, string value)[]
        {
            ("Time played", time),
            ("Nights survived", Mathf.Max(0, HordeManager.Instance.currentHorde - 1).ToString()),
            ("Hero level", player.PlayerStats.Level.ToString()),
            ("Enemies defeated", (run.NormalKills + run.EliteKills + run.BossKills).ToString()),
            ("Regular enemies", run.NormalKills.ToString()),
            ("Elites", run.EliteKills.ToString()),
            ("Bosses", run.BossKills.ToString()),
            ("Direct hit damage", run.DirectDamage.ToString("N0")),
            ("Health lost", run.HealthLost.ToString("N0")),
            ("Earned gold", run.Gold.ToString("N0")),
            ("Aulla crystals collected", run.Aulla.ToString()),
            ("Udros crystals collected", run.Udros.ToString()),
            ("Villagers rescued", (WorldManager.Instance?.RescuedNpcs.Count ?? 0).ToString()),
            ("Quests turned in", (journal != null ? journal.GetQuestStatuses().Count(q => q.IsQuestCompleted) : 0).ToString()),
            ("Distance traveled", $"{run.Distance:N0} m"),
        };

        for (var i = 0; i < rows.Length; i++)
        {
            var top = 0.87f - 0.82f * i / rows.Length;
            var bottom = top - 0.82f / rows.Length;
            SetLabel(CreateCell(labelTemplate, bottom, top), rows[i].label);
            CreateCell(valueTemplate, bottom, top).text = rows[i].value;
        }
    }

    private static TMP_Text CreateCell(TMP_Text template, float bottom, float top)
    {
        var cell = Instantiate(template, template.transform.parent, false);
        var rect = cell.rectTransform;
        rect.anchorMin = new Vector2(rect.anchorMin.x, bottom);
        rect.anchorMax = new Vector2(rect.anchorMax.x, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        cell.gameObject.SetActive(true);
        return cell;
    }

    private static void SetLabel(TMP_Text label, string source)
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.SetLocalizedText(label, source);
        else
            label.text = source;
    }
}
