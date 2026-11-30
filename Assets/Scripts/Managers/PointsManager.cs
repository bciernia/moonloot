using TMPro;
using UnityEngine;

public class PointsManager : Singleton<PointsManager>, ISaveable
{
    [SerializeField] public TextMeshProUGUI scoreText;

    private int currentScore;
    private int displayedScore;

    public void AddScore(int amount)
    {
        currentScore += amount;
    }

    private void LateUpdate()
    {
        if (displayedScore == currentScore || scoreText == null)
            return;

        displayedScore = displayedScore < currentScore
            ? displayedScore + Mathf.CeilToInt((currentScore - displayedScore) * 0.1f)
            : currentScore;
        scoreText.text = displayedScore.ToString();
    }

    public int GetCurrentScore() => currentScore;

    public void Save()
    {
        var settings = SaveLoadManager.Instance.GetSettings();
        
        ES3.Save("points", currentScore, settings);
    }

    public void Load()
    {
        var settings = SaveLoadManager.Instance.GetSettings();
        currentScore = ES3.Load("points", 0, settings);
        displayedScore = currentScore;
        if (scoreText != null)
            scoreText.text = displayedScore.ToString();
    }
}
