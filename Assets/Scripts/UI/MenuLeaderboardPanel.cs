using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_STANDALONE && !DISABLESTEAMWORKS
using Steamworks;
#endif

public sealed class MenuLeaderboardPanel : MonoBehaviour
{
    private sealed class Row
    {
        public Image Background;
        public RawImage Avatar;
        public int AvatarHandle;
        public TMP_Text Rank, Nick, Score;
        public string LastName;
    }

    private readonly Row[] _rows = new Row[6];
    private static readonly Color32 Slate = new(40, 34, 44, 255);
    private static readonly Color32 Gold = new(255, 216, 137, 255);
    private RectTransform _panel;
    private VerticalLayoutGroup _layout;
    private TMP_Text _status;
    private RunLeaderboard _category = RunLeaderboard.NoLoad;
    private Image _noLoadTab;
    private Image _loadedTab;
    private const int ListTopPadding = 84;
    private const float RankColumnEnd = .18f;
    private const float AvatarSize = 28f;

    internal void Build(TMP_FontAsset font)
    {
        _panel = (RectTransform)transform;
        var list = (RectTransform)transform.Find("Ranking");
        _layout = list.GetComponent<VerticalLayoutGroup>();
        _layout.padding = new RectOffset(8, 8, ListTopPadding, 8);
        _layout.spacing = 3;
        list.offsetMin = new Vector2(10, 10);
        list.offsetMax = new Vector2(-10, -10);
        var backdrop = list.GetComponent<Image>();
        backdrop.enabled = true;
        backdrop.sprite = null;
        backdrop.color = new Color32(27, 23, 32, 255);
        var group = GetComponent<CanvasGroup>();
        group.interactable = true;
        group.blocksRaycasts = true;

        // The scene supplies five empty row backgrounds. The sixth is for the player's rank.
        Instantiate(list.GetChild(0).gameObject, list).name = "Personal score";
        for (var i = 0; i < _rows.Length; i++)
        {
            var root = (RectTransform)list.GetChild(i);
            var row = _rows[i] = new Row { Background = root.GetComponent<Image>() };
            row.Background.sprite = null;
            row.Rank = Label(root, "Rank", font, 0, RankColumnEnd, 19, TextAlignmentOptions.MidlineLeft);
            row.Avatar = CreateAvatar(root);
            row.Nick = Label(root, "Steam name", font, RankColumnEnd, .72f, 21, TextAlignmentOptions.MidlineLeft);
            row.Nick.rectTransform.offsetMin = new Vector2(AvatarSize + 6, 0);
            row.Score = Label(root, "Score", font, .72f, 1, 21, TextAlignmentOptions.MidlineRight);
            root.gameObject.SetActive(false);
        }

        var title = Label(_panel, "Title", font, .04f, .72f, 26, TextAlignmentOptions.MidlineLeft);
        Header(title, "High scores");
        var score = Label(_panel, "Score heading", font, .70f, .96f, 18, TextAlignmentOptions.MidlineRight);
        Header(score, "Points");
        _noLoadTab = CreateTab(font, "Without loading", RunLeaderboard.NoLoad, 0, .5f);
        _loadedTab = CreateTab(font, "From a save", RunLeaderboard.Loaded, .5f, 1);
        UpdateTabColors();
        _status = Label(_panel, "Status", font, .04f, .96f, 18, TextAlignmentOptions.Center);
        var rect = _status.rectTransform;
        rect.anchorMax = new Vector2(rect.anchorMax.x, 0);
        rect.offsetMin = new Vector2(8, 14);
        rect.offsetMax = new Vector2(-8, 49);
    }

    private static RawImage CreateAvatar(RectTransform parent)
    {
        var image = new GameObject("Steam avatar", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        image.gameObject.layer = parent.gameObject.layer;
        var rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(RankColumnEnd, .5f);
        rect.pivot = new Vector2(0, .5f);
        rect.sizeDelta = new Vector2(AvatarSize, AvatarSize);
        rect.anchoredPosition = Vector2.zero;
        image.uvRect = new Rect(0, 1, 1, -1);
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }

    private Image CreateTab(TMP_FontAsset font, string caption, RunLeaderboard category, float left, float right)
    {
        var tab = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Button));
        tab.layer = gameObject.layer;
        var image = tab.GetComponent<Image>();
        var rect = image.rectTransform;
        rect.SetParent(_panel, false);
        rect.anchorMin = new Vector2(left, 1);
        rect.anchorMax = new Vector2(right, 1);
        rect.offsetMin = new Vector2(left == 0 ? 16 : 3, -85);
        rect.offsetMax = new Vector2(right == 1 ? -16 : -3, -49);
        var button = tab.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => SelectTab(category));
        Localize(Label(rect, "Caption", font, 0, 1, 18, TextAlignmentOptions.Center), caption);
        return image;
    }

    private void SelectTab(RunLeaderboard category)
    {
        if (_category == category)
            return;

        StopRefresh();
        _category = category;
        UpdateTabColors();
        StartCoroutine(Refresh());
    }

    private void UpdateTabColors()
    {
        var selected = new Color32(125, 85, 40, 255);
        _noLoadTab.color = _category == RunLeaderboard.NoLoad ? selected : Slate;
        _loadedTab.color = _category == RunLeaderboard.Loaded ? selected : Slate;
    }

    private static TMP_Text Label(RectTransform parent, string objectName, TMP_FontAsset font,
        float left, float right, float size, TextAlignmentOptions alignment)
    {
        var label = new GameObject(objectName, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.gameObject.layer = parent.gameObject.layer;
        var rect = label.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(left, 0);
        rect.anchorMax = new Vector2(right, 1);
        rect.offsetMin = new Vector2(5, 0);
        rect.offsetMax = new Vector2(-5, 0);
        label.font = font;
        label.fontSize = size;
        label.enableAutoSizing = true;
        label.fontSizeMax = size;
        label.fontSizeMin = 14;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.richText = false;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    private static void Header(TMP_Text label, string caption)
    {
        var rect = label.rectTransform;
        rect.anchorMin = new Vector2(rect.anchorMin.x, 1);
        rect.offsetMin = new Vector2(5, -49);
        rect.offsetMax = new Vector2(-5, -12);
        label.color = Gold;
        Localize(label, caption);
    }

    private static void Localize(TMP_Text label, string text)
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.SetLocalizedText(label, text);
        else
            label.text = text;
    }

    private void Layout(int count, string status)
    {
        for (var i = 0; i < _rows.Length; i++)
            _rows[i].Background.gameObject.SetActive(i < count);
        var showStatus = !string.IsNullOrEmpty(status);
        _status.gameObject.SetActive(showStatus);
        if (showStatus)
            Localize(_status, status);
        _layout.padding = new RectOffset(8, 8, ListTopPadding, showStatus ? 51 : 8);
        _panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            20 + ListTopPadding + count * 43 + (showStatus ? 43 : 0));
    }

    private void OnEnable()
    {
        if (_status != null)
            StartCoroutine(Refresh());
    }

    private IEnumerator Refresh()
    {
#if UNITY_STANDALONE && !DISABLESTEAMWORKS
        Layout(0, "Loading scores…");
        var wait = new WaitForSecondsRealtime(1);
        while (true)
        {
            if (!SteamAchievementManager.LeaderboardOnline)
            {
                Layout(0, "Steam is offline");
                do { yield return wait; } while (!SteamAchievementManager.LeaderboardOnline);
            }

            var owner = SteamUser.GetSteamID();
            var revision = SteamAchievementManager.LeaderboardRevision(_category);
            if (!_rows[0].Background.gameObject.activeSelf)
                Layout(0, "Loading scores…");
            _request = new MenuLeaderboardRequest(owner, _category);
            var deadline = Time.realtimeSinceStartupAsDouble + 15;
            while (!_request.Finished && Time.realtimeSinceStartupAsDouble < deadline && SameAccount(owner))
                yield return wait;

            var loaded = _request.Finished && !_request.Failed && SameAccount(owner);
            var entries = _request.Entries;
            ReleaseRequest();
            if (loaded)
                ShowEntries(entries, owner);
            else
                Layout(0, "Scores unavailable");

            var nextRefresh = Time.realtimeSinceStartupAsDouble + (loaded ? 60 : 15);
            while (SameAccount(owner) && revision == SteamAchievementManager.LeaderboardRevision(_category) &&
                   Time.realtimeSinceStartupAsDouble < nextRefresh)
            {
                // Profiles can arrive after the scores themselves.
                if (loaded)
                    for (var i = 0; i < entries.Count; i++)
                        UpdateProfile(_rows[i], entries[i].m_steamIDUser);
                yield return wait;
            }
            if (!SameAccount(owner))
                Layout(0, "Loading scores…");
        }
#else
        Layout(0, "Steam is offline");
        yield break;
#endif
    }

#if UNITY_STANDALONE && !DISABLESTEAMWORKS
    private MenuLeaderboardRequest _request;

    private static bool SameAccount(CSteamID owner) =>
        SteamAchievementManager.LeaderboardOnline && SteamUser.GetSteamID() == owner;

    private void ShowEntries(System.Collections.Generic.List<LeaderboardEntry_t> entries, CSteamID owner)
    {
        var hasOwnScore = false;
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var row = _rows[i];
            var own = entry.m_steamIDUser == owner;
            hasOwnScore |= own;
            row.Background.color = own ? new Color32(99, 72, 40, 255) : Slate;
            row.Rank.color = own || entry.m_nGlobalRank == 1 ? Gold : Color.white;
            row.Rank.text = "#" + entry.m_nGlobalRank;
            row.Score.text = FormatScore(entry.m_nScore);
            UpdateProfile(row, entry.m_steamIDUser);
        }
        var status = hasOwnScore ? null : "Finish a run to join the ranking";
        Layout(entries.Count, entries.Count == 0 ? "No scores yet" : status);
    }

    private static string FormatScore(int score)
    {
        long magnitude = System.Math.Abs((long)score);
        if (magnitude < 1_000)
            return score.ToString();

        var (unit, suffix) = magnitude switch
        {
            >= 1_000_000_000 => (1_000_000_000, "B"),
            >= 1_000_000 => (1_000_000, "M"),
            _ => (1_000, "K")
        };
        // Truncate before formatting so a score just below a million still shows in thousands.
        long tenths = (long)score * 10 / unit;
        return (tenths / 10m).ToString("0.#") + suffix;
    }

    private static void UpdateProfile(Row row, CSteamID user)
    {
        SetName(row, SteamFriends.GetFriendPersonaName(user));
        int handle = SteamFriends.GetSmallFriendAvatar(user);
        if (handle == row.AvatarHandle)
            return;

        ClearAvatar(row);
        if (handle <= 0 || !SteamUtils.GetImageSize(handle, out uint width, out uint height) ||
            width == 0 || height == 0)
            return;

        var pixels = new byte[width * height * 4];
        if (!SteamUtils.GetImageRGBA(handle, pixels, pixels.Length))
            return;

        var texture = new Texture2D((int)width, (int)height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.LoadRawTextureData(pixels);
        texture.Apply(false, true);
        row.Avatar.texture = texture;
        row.Avatar.enabled = true;
        row.AvatarHandle = handle;
    }

    private static void ClearAvatar(Row row)
    {
        if (row.Avatar.texture != null)
            Destroy(row.Avatar.texture);
        row.Avatar.texture = null;
        row.Avatar.enabled = false;
        row.AvatarHandle = 0;
    }

    private static void SetName(Row row, string nick)
    {
        if (string.IsNullOrWhiteSpace(nick) || nick == "[unknown]")
            nick = "…";
        if (row.LastName == nick)
            return;
        row.LastName = nick;
        nick = nick.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
        // The scene localizer scans every TMP, including nicknames like "Play".
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.SetLiteralText(row.Nick, nick);
        else
            row.Nick.text = nick;
    }

    private void ReleaseRequest()
    {
        _request?.Dispose();
        _request = null;
    }
#endif

    private void OnDisable() => StopRefresh();

    private void StopRefresh()
    {
        StopAllCoroutines();
#if UNITY_STANDALONE && !DISABLESTEAMWORKS
        ReleaseRequest();
        foreach (var row in _rows)
            if (row?.Avatar != null)
                ClearAvatar(row);
#endif
    }
}
