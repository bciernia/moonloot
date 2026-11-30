using System.Collections;
using TMPro;
using UnityEngine;

public sealed class LunarTrap : MonoBehaviour
{
    [SerializeField] private Material runeMaterial;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField, Min(1f)] private float timeLimit = 15f;
    [SerializeField, Min(0.1f)] private float triggerRadius = 0.9f;
    [SerializeField, Min(0f)] private float damageMultiplier = 3f;

    private static readonly Vector3[] Corners =
    {
        new(-4, -2, 0), new(0, 4, 0), new(4, -2, 0)
    };
    private static readonly Vector3[] Glyph =
    {
        new(0, .85f), new(.56f, 0), new(0, -.85f), new(-.56f, 0),
        new(0, .85f), new(0, -.22f), new(.24f, .08f)
    };
    private static readonly Color Blue = new(.25f, .86f, 1f);
    private readonly LineRenderer[] _runes = new LineRenderer[3];
    private LineRenderer _trail;
    private TextMeshPro _timer;

    private IEnumerator Start()
    {
        yield return new WaitUntil(() => HordeManager.Instance != null &&
            HordeManager.Instance.IsNightRunning && HordeManager.Instance.CurrentWave >= 2);
        CreateVisuals();
        Notify("A lunar rune glows in the southern clearing.");
        var step = 0;
        var deadline = 0f;
        var secondsShown = Mathf.CeilToInt(timeLimit);
        _timer.SetText("{0}", secondsShown);
        while (HordeManager.Instance != null && HordeManager.Instance.IsNightRunning)
        {
            var player = Player.Instance;
            if (player == null || player.PlayerHealth == null || !player.PlayerHealth.IsAlive)
                break;
            if (step > 0 && Time.time >= deadline)
            {
                Notify("The lunar trap has faded.");
                break;
            }

            int target = step % Corners.Length;
            _runes[target].widthMultiplier = .15f + .055f * Mathf.Sin(Time.time * 6f);
            if (step > 0)
            {
                int seconds = Mathf.CeilToInt(deadline - Time.time);
                if (seconds != secondsShown)
                {
                    secondsShown = seconds;
                    _timer.SetText("{0}", seconds);
                }
            }

            Vector2 offset = player.transform.position - transform.TransformPoint(Corners[target]);
            if (Time.timeScale > 0f && offset.sqrMagnitude <= triggerRadius * triggerRadius)
            {
                _runes[target].widthMultiplier = .1f;
                if (step == Corners.Length)
                {
                    _timer.gameObject.SetActive(false);
                    _trail.SetPosition(3, Corners[0]);
                    _trail.widthMultiplier = .35f;
                    _trail.startColor = _trail.endColor = Color.white;
                    int hits = Discharge(player);
                    FloatingTextManager.Instance?.ShowText(
                        string.Format(Localize("Enemies hit: {0}"), hits), transform);
                    yield return new WaitForSeconds(.45f);
                    break;
                }

                if (step == 0)
                {
                    deadline = Time.time + timeLimit;
                    Notify("Cross the glowing runes, then return to the first.");
                }
                step++;
                ShowStep(step);
            }
            yield return null;
        }

        // The floating result is parented here and plays out after the lines disappear.
        foreach (var rune in _runes) rune.enabled = false;
        _trail.enabled = false;
        _timer.gameObject.SetActive(false);
    }

    private void CreateVisuals()
    {
        for (int i = 0; i < Corners.Length; i++)
        {
            var rune = CreateLine("Rune " + (i + 1));
            rune.transform.localPosition = Corners[i];
            rune.positionCount = Glyph.Length;
            rune.SetPositions(Glyph);
            rune.enabled = i == 0;
            _runes[i] = rune;
        }
        _trail = CreateLine("Moonlight");
        _trail.positionCount = 0;
        _timer = new GameObject("Countdown").AddComponent<TextMeshPro>();
        _timer.transform.SetParent(transform, false);
        _timer.font = font;
        _timer.fontSize = 5;
        _timer.alignment = TextAlignmentOptions.Center;
        _timer.sortingLayerID = SortingLayer.NameToID("Effects");
        _timer.rectTransform.sizeDelta = new Vector2(3, 1.4f);
        _timer.gameObject.SetActive(false);
    }

    private LineRenderer CreateLine(string label)
    {
        var line = new GameObject(label).AddComponent<LineRenderer>();
        line.transform.SetParent(transform, false);
        line.useWorldSpace = false;
        line.sharedMaterial = runeMaterial;
        line.sortingLayerName = "Shadows";
        line.sortingOrder = 10;
        line.widthMultiplier = .1f;
        line.startColor = line.endColor = Blue;
        line.numCornerVertices = 2;
        return line;
    }

    private void ShowStep(int step)
    {
        int next = step % Corners.Length;
        for (int i = 0; i < Corners.Length; i++)
        {
            _runes[i].enabled = i <= step;
            _runes[i].startColor = _runes[i].endColor = i == next ? Color.white : Blue;
        }
        _trail.positionCount = step == 3 ? 4 : step;
        for (int i = 0; i < step; i++)
            _trail.SetPosition(i, Corners[i]);
        if (step == 3)
            _trail.SetPosition(3, Vector3.Lerp(Corners[2], Corners[0], .8f));
        _timer.transform.localPosition = Corners[next] + Vector3.up * 1.5f;
        _timer.gameObject.SetActive(true);
    }

    private int Discharge(Player player)
    {
        int hits = 0;
        float damage = Mathf.Max(1f, Mathf.Round(player.PlayerStats.TotalDamage * damageMultiplier));
        foreach (var enemy in FindObjectsByType<EnemyStatistics>(FindObjectsSortMode.None))
        {
            if (!enemy || !enemy.isActiveAndEnabled || enemy.CurrentHP <= 0f ||
                enemy.CharacterType != CharacterType.Enemy || enemy.gameObject.scene != gameObject.scene)
                continue;
            if (!Contains(transform.InverseTransformPoint(enemy.transform.position)))
                continue;
            if (enemy.TryGetComponent<EnemyMimicDisguise>(out var mimic) && !mimic.IsActiveEnemy)
                continue;
            enemy.TakeDamage(damage, player.transform, DamageType.Magical);
            hits++;
        }
        return hits;
    }

    private static bool Contains(Vector2 point)
    {
        // Corners are wound clockwise. Points on an edge also take damage.
        for (int i = 0; i < Corners.Length; i++)
        {
            Vector2 a = Corners[i], edge = Corners[(i + 1) % Corners.Length] - Corners[i];
            Vector2 delta = point - a;
            if (edge.x * delta.y - edge.y * delta.x > .0001f) return false;
        }
        return true;
    }

    private static string Localize(string text) => LocalizationManager.Instance?.Translate(text) ?? text;
    private static void Notify(string text) => ToastrPanelManager.Instance?.Show(Localize(text));

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Blue;
        for (int i = 0; i < Corners.Length; i++)
        {
            var position = transform.TransformPoint(Corners[i]);
            Gizmos.DrawWireSphere(position, triggerRadius);
            Gizmos.DrawLine(position, transform.TransformPoint(Corners[(i + 1) % Corners.Length]));
        }
    }
}
