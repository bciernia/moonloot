using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(HordeChestInteraction))]
public sealed class CursedChest : MonoBehaviour, IChestUnlockCondition
{
    [SerializeField, Min(1f)] private float duration = 15f;
    [SerializeField] private Canvas progressCanvas;
    [SerializeField] private TextMeshProUGUI progressText;

    private static CursedChest active;
    private float elapsed;
    private bool ready;

    public static bool Empowers(EnemyStatistics enemy) =>
        active != null && !enemy.IsBoss && active.gameObject.scene == enemy.gameObject.scene;

    private void Awake() => ShowProgress(false);

    public void Interact()
    {
        if (ready || active != null || HordeManager.Instance == null || !HordeManager.Instance.IsNightRunning)
            return;
        active = this;
        StartCoroutine(Survive());
    }

    private IEnumerator Survive()
    {
        const string warning = "The chest opens in {0}s. Enemies are faster and hit harder!";
        ToastrPanelManager.Instance?.Show(string.Format(
            LocalizationManager.Instance?.Translate(warning) ?? warning, Mathf.CeilToInt(duration)));
        ShowProgress(true);
        var points = FindObjectsOfType<EnemySpawner>();
        float nextGuard = 0f;
        int lastSecond = -1;
        while (elapsed < duration)
        {
            if (HordeManager.Instance == null || !HordeManager.Instance.IsNightRunning ||
                Player.Instance == null || !Player.Instance.PlayerHealth.IsAlive)
            {
                ResetChallenge();
                yield break;
            }
            if (elapsed >= nextGuard)
            {
                HordeManager.Instance.SpawnChestGuard(points);
                nextGuard += 5f;
            }
            int second = Mathf.CeilToInt(duration - elapsed);
            if (second != lastSecond && progressText != null)
                progressText.text = GetProgressText();
            lastSecond = second;
            yield return null;
            elapsed += Time.deltaTime;
        }
        active = null;
        ready = true;
        GetComponent<HordeChestInteraction>().OpenChest();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        ResetChallenge();
    }

    private void ResetChallenge()
    {
        if (active == this) active = null;
        elapsed = 0f;
        ShowProgress(false);
    }

    public bool CanOpen() => ready;
    public float Progress => Mathf.Clamp01(elapsed / duration);
    public string GetProgressText() => $"{Mathf.CeilToInt(duration - elapsed)} s";
    public void ShowProgress(bool visible)
    {
        if (progressCanvas != null) progressCanvas.enabled = visible && active == this;
    }
    public void StopInteract() { }
}
