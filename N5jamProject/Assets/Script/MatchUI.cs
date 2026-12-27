using TMPro;
using UnityEngine;

public class MatchUI : MonoBehaviour
{
    public TMP_Text timerText;
    public TMP_Text myStatsText;
    public TMP_Text rivalStatsText;

    void Update()
    {
        if (MatchManager.Instance != null && timerText != null)
        {
            float t = MatchManager.Instance.remainingTime;
            int minutes = Mathf.FloorToInt(t / 60f);
            int seconds = Mathf.FloorToInt(t % 60f);
            timerText.text = $"{minutes:00}:{seconds:00}";
        }

        if (EconomyManager.Instance != null)
        {
            var eco = EconomyManager.Instance;

            if (myStatsText != null)
                myStatsText.text = $"Money: ${eco.money} | Avg: {eco.AverageStars:F1}★ ({eco.reviewCount})";

            if (rivalStatsText != null)
                rivalStatsText.text = $"Rival: ${eco.rivalMoney} | Avg: {eco.RivalAverageStars:F1}★ ({eco.rivalReviewCount})";
        }
    }
}