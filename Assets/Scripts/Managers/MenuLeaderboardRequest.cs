#if UNITY_STANDALONE && !DISABLESTEAMWORKS
using System;
using System.Collections.Generic;
using Steamworks;

// One menu refresh. Copy Steam's entries while their download handle is valid.
internal sealed class MenuLeaderboardRequest : IDisposable
{
    internal const int TopCount = 5;
    internal readonly CSteamID Owner;
    internal readonly List<LeaderboardEntry_t> Entries = new(TopCount + 1);
    internal bool Finished { get; private set; }
    internal bool Failed { get; private set; }

    private SteamLeaderboard_t _board;
    private readonly CallResult<LeaderboardFindResult_t> _find;
    private readonly CallResult<LeaderboardScoresDownloaded_t> _top;
    private readonly CallResult<LeaderboardScoresDownloaded_t> _own;

    internal MenuLeaderboardRequest(CSteamID owner, RunLeaderboard category)
    {
        Owner = owner;
        _find = CallResult<LeaderboardFindResult_t>.Create(OnFound);
        _top = CallResult<LeaderboardScoresDownloaded_t>.Create(OnTop);
        _own = CallResult<LeaderboardScoresDownloaded_t>.Create(OnOwn);
        Bind(_find, SteamUserStats.FindLeaderboard(SteamLeaderboardScores.NameFor(category)));
    }

    private void Bind<T>(CallResult<T> result, SteamAPICall_t handle) where T : struct
    {
        if (handle == SteamAPICall_t.Invalid)
            Fail();
        else
            result.Set(handle);
    }

    private void Fail()
    {
        Failed = true;
        Finished = true;
    }

    private void OnFound(LeaderboardFindResult_t result, bool failed)
    {
        if (failed || result.m_bLeaderboardFound == 0 || SteamUser.GetSteamID() != Owner)
        {
            Fail();
            return;
        }
        _board = result.m_hSteamLeaderboard;
        Bind(_top, SteamUserStats.DownloadLeaderboardEntries(_board,
            ELeaderboardDataRequest.k_ELeaderboardDataRequestGlobal, 1, TopCount));
    }

    private void OnTop(LeaderboardScoresDownloaded_t result, bool failed)
    {
        if (!Read(result, failed, false))
            return;
        if (Entries.Count == 0 || Entries.Exists(entry => entry.m_steamIDUser == Owner))
            Finished = true;
        else
            Bind(_own, SteamUserStats.DownloadLeaderboardEntriesForUsers(_board, new[] { Owner }, 1));
    }

    private void OnOwn(LeaderboardScoresDownloaded_t result, bool failed)
    {
        Read(result, failed, true);
        Finished = true;
    }

    private bool Read(LeaderboardScoresDownloaded_t result, bool failed, bool personal)
    {
        if (failed || result.m_hSteamLeaderboard != _board || SteamUser.GetSteamID() != Owner)
        {
            Fail();
            return false;
        }
        for (var i = 0; i < result.m_cEntryCount; i++)
        {
            if (!SteamUserStats.GetDownloadedLeaderboardEntry(result.m_hSteamLeaderboardEntries, i,
                    out var entry, null, 0))
            {
                Fail();
                return false;
            }
            if (personal && (entry.m_steamIDUser != Owner || entry.m_nGlobalRank <= TopCount))
                continue;
            Entries.Add(entry);
            SteamFriends.RequestUserInformation(entry.m_steamIDUser, false);
        }
        return true;
    }

    public void Dispose()
    {
        _find.Dispose();
        _top.Dispose();
        _own.Dispose();
    }
}
#endif
