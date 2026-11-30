using UnityEngine;

#if UNITY_STANDALONE && !DISABLESTEAMWORKS
using System;
using Steamworks;
#endif

public sealed class SteamAchievementManager : MonoBehaviour
{
    [SerializeField] private EnemyStatsSO _udros;

    public static void SubmitRunScore(int score)
    {
#if UNITY_STANDALONE && !DISABLESTEAMWORKS
        if (SaveLoadManager.CurrentRunLeaderboard is RunLeaderboard category)
            _instance?._leaderboards?[(int)category].Queue(score);
#endif
    }

#if UNITY_STANDALONE && !DISABLESTEAMWORKS
    private const uint DemoAppId = 4761780;
    private const string DefeatUdros = "ARC_DEFEAT_UDROS";
    private const string UdrosArena = "Udros_Boss";
    private const double RetrySeconds = 60;

    private static SteamAchievementManager _instance;
    internal static bool LeaderboardOnline => _instance != null && _instance._leaderboards != null && SteamUser.BLoggedOn();
    internal static uint LeaderboardRevision(RunLeaderboard category) =>
        _instance?._leaderboards?[(int)category].Revision ?? 0;
    private Callback<UserStatsStored_t> _statsStored;
    private SteamLeaderboardScores[] _leaderboards;
    private string _pendingKey;
    private bool _pending;
    private bool _storeSubmitted;
    private double _nextAttempt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (_instance == null)
            Instantiate(Resources.Load<GameObject>(nameof(SteamAchievementManager)));
    }

    private void Awake()
    {
        if (_instance != null)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
        try
        {
            if (SteamAPI.InitEx(out var error) != ESteamAPIInitResult.k_ESteamAPIInitResult_OK)
            {
                Debug.LogWarning($"Steam achievements unavailable: {error}");
                enabled = false;
                return;
            }
        }
        catch (Exception error) when (error is DllNotFoundException || error is EntryPointNotFoundException || error is BadImageFormatException)
        {
            Debug.LogWarning($"Steam library unavailable: {error.Message}");
            enabled = false;
            return;
        }

        var appId = SteamUtils.GetAppID().m_AppId;
        if (appId != DemoAppId)
        {
            Debug.LogWarning($"Steam achievements expected MOONLOOT Demo ({DemoAppId}), got App ID {appId}.");
            SteamAPI.Shutdown();
            enabled = false;
            return;
        }

        _statsStored = Callback<UserStatsStored_t>.Create(OnStatsStored);
        _leaderboards = new[]
        {
            new SteamLeaderboardScores(appId, SteamLeaderboardScores.NameFor(RunLeaderboard.NoLoad)),
            new SteamLeaderboardScores(appId, SteamLeaderboardScores.NameFor(RunLeaderboard.Loaded)),
            // Finish any upload cached by an older build on its original board.
            new SteamLeaderboardScores(appId, "MOONLOOT_DEMO_HIGH_SCORE")
        };
        _pendingKey = $"Steam.Pending.{appId}.{SteamUser.GetSteamID().m_SteamID}.{DefeatUdros}";
        _pending = PlayerPrefs.HasKey(_pendingKey);
        EnemyEvents.EnemyKilled += OnEnemyKilled;
    }

    private void OnEnemyKilled(EnemyStatistics enemy)
    {
        if (enemy == null || _udros == null || enemy.Stats != _udros || enemy.gameObject.scene.name != UdrosArena || _pending)
            return;

        if (SteamUserStats.GetAchievement(DefeatUdros, out var unlocked) && unlocked)
            return;

        // Keep the unlock for this Steam account if the game exits before Steam confirms it.
        _pending = true;
        PlayerPrefs.SetInt(_pendingKey, 1);
        PlayerPrefs.Save();
        SubmitUnlock();
    }

    private void Update()
    {
        SteamAPI.RunCallbacks();
        UpdateLeaderboards();
        if (_pending && Time.realtimeSinceStartupAsDouble >= _nextAttempt)
            SubmitUnlock();
    }

    private void SubmitUnlock()
    {
        _nextAttempt = Time.realtimeSinceStartupAsDouble + RetrySeconds;
        _storeSubmitted = SteamUserStats.SetAchievement(DefeatUdros) && SteamUserStats.StoreStats();
        if (!_storeSubmitted)
            Debug.LogWarning($"Steam could not store {DefeatUdros}. Check that the achievement is published for App ID {DemoAppId}. Will retry.");
    }

    private void UpdateLeaderboards()
    {
        // Steam accepts one outstanding score upload at a time across all boards.
        foreach (var board in _leaderboards)
            if (board.UploadInFlight)
                return;
        foreach (var board in _leaderboards)
        {
            board.Update();
            if (board.UploadInFlight)
                break;
        }
    }

    private void OnStatsStored(UserStatsStored_t result)
    {
        if (!_storeSubmitted || result.m_nGameID != DemoAppId)
            return;

        _storeSubmitted = false;
        if (result.m_eResult != EResult.k_EResultOK)
        {
            Debug.LogWarning($"Steam could not confirm {DefeatUdros}: {result.m_eResult}. Will retry.");
            return;
        }

        _pending = false;
        PlayerPrefs.DeleteKey(_pendingKey);
        PlayerPrefs.Save();
        Debug.Log($"Steam confirmed {DefeatUdros}.");
    }

    private void OnDestroy()
    {
        if (_instance != this)
            return;

        _instance = null;
        EnemyEvents.EnemyKilled -= OnEnemyKilled;
        if (_statsStored != null)
        {
            foreach (var board in _leaderboards)
                board.Dispose();
            _statsStored.Dispose();
            SteamAPI.Shutdown();
        }
    }
#endif
}
