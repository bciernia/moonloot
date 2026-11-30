#if UNITY_STANDALONE && !DISABLESTEAMWORKS
using System;
using Steamworks;
using UnityEngine;
#endif

internal enum RunLeaderboard
{
    NoLoad,
    Loaded
}

#if UNITY_STANDALONE && !DISABLESTEAMWORKS
internal sealed class SteamLeaderboardScores : IDisposable
{
    internal static string NameFor(RunLeaderboard category) =>
        category == RunLeaderboard.NoLoad ? "MOONLOOT_DEMO_NO_LOAD" : "MOONLOOT_DEMO_LOADED";

    private readonly string _boardName;
    internal bool UploadInFlight => _upload.IsActive() && Time.realtimeSinceStartupAsDouble < _nextAttempt;
    public uint Revision { get; private set; }
    private const double RetrySeconds = 65;
    private readonly uint _appId;
    private readonly CallResult<LeaderboardFindResult_t> _find;
    private readonly CallResult<LeaderboardScoreUploaded_t> _upload;
    private SteamLeaderboard_t _board;
    private CSteamID _owner;
    private string _key;
    private int? _pending;
    private int _submitted;
    private double _nextCheck;
    private double _nextAttempt;

    public SteamLeaderboardScores(uint appId, string boardName)
    {
        _appId = appId;
        _boardName = boardName;
        _find = CallResult<LeaderboardFindResult_t>.Create(OnFound);
        _upload = CallResult<LeaderboardScoreUploaded_t>.Create(OnUploaded);
    }

    public void Queue(int score)
    {
        RefreshAccount();
        if (_key == null || (_pending.HasValue && score <= _pending.Value))
            return;

        _pending = score;
        PlayerPrefs.SetInt(_key, score);
        PlayerPrefs.Save();
        _nextCheck = 0;
    }

    private void RefreshAccount()
    {
        var owner = SteamUser.GetSteamID();
        if (owner == _owner)
            return;

        _find.Cancel();
        _upload.Cancel();
        _owner = owner;
        _board = default;
        _nextAttempt = 0;
        _key = owner.IsValid() ? $"Steam.Pending.{_appId}.{owner.m_SteamID}.{_boardName}" : null;
        _pending = _key != null && PlayerPrefs.HasKey(_key) ? PlayerPrefs.GetInt(_key) : (int?)null;
    }

    public void Update()
    {
        var now = Time.realtimeSinceStartupAsDouble;
        if (now < _nextCheck)
            return;

        _nextCheck = now + 1;
        RefreshAccount();
        if (!_pending.HasValue || now < _nextAttempt || !SteamUser.BLoggedOn())
            return;

        // A lost callback can be retried safely because Steam keeps the higher score.
        _nextAttempt = now + RetrySeconds;
        _find.Cancel();
        _upload.Cancel();
        if (_board.m_SteamLeaderboard == 0)
        {
            _find.Set(SteamUserStats.FindLeaderboard(_boardName));
            return;
        }

        _submitted = _pending.Value;
        _upload.Set(SteamUserStats.UploadLeaderboardScore(_board,
            ELeaderboardUploadScoreMethod.k_ELeaderboardUploadScoreMethodKeepBest, _submitted, null, 0));
    }

    private void OnFound(LeaderboardFindResult_t result, bool failed)
    {
        if (failed || result.m_bLeaderboardFound == 0 || SteamUser.GetSteamID() != _owner)
            return;

        _board = result.m_hSteamLeaderboard;
        _nextAttempt = 0;
        _nextCheck = 0;
    }

    private void OnUploaded(LeaderboardScoreUploaded_t result, bool failed)
    {
        if (failed || result.m_bSuccess == 0 || result.m_hSteamLeaderboard != _board ||
            SteamUser.GetSteamID() != _owner)
            return;

        // A better run may have finished while this request was in flight.
        if (_pending == _submitted)
        {
            PlayerPrefs.DeleteKey(_key);
            PlayerPrefs.Save();
            _pending = null;
        }

        Revision++;
        Debug.Log($"Steam confirmed {_boardName} submission ({_submitted} points).");
    }

    public void Dispose()
    {
        _find.Dispose();
        _upload.Dispose();
    }
}
#endif
