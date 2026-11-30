using UnityEngine;
using UnityEngine.SceneManagement;

[System.Serializable]
public class RunStatistics
{
    public float PlaySeconds;
    public float Distance;
    public int NormalKills;
    public int EliteKills;
    public int BossKills;
    public float DirectDamage;
    public float HealthLost;
    public int Gold;
    public int Aulla;
    public int Udros;
}

public class CombatStatsManager : Singleton<CombatStatsManager>, ISaveable
{
    public RunStatistics Run { get; private set; } = new();
    private int? previousScene;
    private Vector2 previousPosition;

    private void LateUpdate()
    {
        var player = Player.Instance;
        var loading = LoadingSceneManager.Instance;
        if (player == null || player.PlayerHealth == null || !player.PlayerHealth.IsAlive ||
            Time.timeScale <= 0f || (loading != null && loading.IsLoading))
        {
            previousScene = null;
            return;
        }

        var scene = SceneManager.GetActiveScene();
        if (scene.name == "MainMenu")
        {
            previousScene = null;
            return;
        }

        Run.PlaySeconds += Time.unscaledDeltaTime;
        Vector2 position = player.transform.position;
        if (previousScene == scene.handle)
            Run.Distance += Vector2.Distance(position, previousPosition);
        previousPosition = position;
        previousScene = scene.handle;
    }

    public void ResetRun()
    {
        Run = new RunStatistics();
        previousScene = null;
    }

    public void Save()
    {
        var settings = SaveLoadManager.Instance.GetSettings();
        if (settings != null)
            ES3.Save("runStatistics", Run, settings);
    }

    public void Load()
    {
        ResetRun();
        var settings = SaveLoadManager.Instance.GetSettings();
        if (settings != null && ES3.KeyExists("runStatistics", settings))
            Run = ES3.Load<RunStatistics>("runStatistics", settings) ?? new RunStatistics();
    }

    public float DamageDealt;
    public int NormalEnemiesKilled;
    public int EliteEnemiesKilled;
    public int BossEnemiesKilled;
    public float DistanceTraveled;
    public int GoldEarned;

    private Vector3 _lastPlayerPosition;
    
    public void ResetStats(Transform player)
    {
        DamageDealt = 0;
        NormalEnemiesKilled = 0;
        EliteEnemiesKilled = 0;
        BossEnemiesKilled = 0;
        DistanceTraveled = 0f;
        GoldEarned = 0;

        _lastPlayerPosition = player.position;
    }

    public void UpdateDistance(Transform player)
    {
        DistanceTraveled += Vector3.Distance(player.position, _lastPlayerPosition);
        _lastPlayerPosition = player.position;
    }
}
