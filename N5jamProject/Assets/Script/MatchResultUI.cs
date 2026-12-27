using TMPro;
using UnityEngine;

public class MatchResultUI : MonoBehaviour
{
    public static MatchResultUI Instance { get; private set; }

    [Header("Panel")]
    public GameObject resultPanel;
    public TMP_Text winnerTitleText;

    [Header("Your Stats (Left)")]
    public TMP_Text myStarsText;
    public TMP_Text myCustomerCountText;
    public TMP_Text myPromoText;

    [Header("Rival Stats (Right)")]
    public TMP_Text rivalStarsText;
    public TMP_Text rivalCustomerCountText;
    public TMP_Text rivalPromoText;

    void Awake()
    {
        Instance = this;
    }

    public static void ShowResultStatic()
    {
        MatchResultUI ui = Instance;
        if (ui == null) ui = FindObjectOfType<MatchResultUI>(true);

        if (ui == null)
        {
            Debug.LogError("[MatchResult] MatchResultUI in scene not found!");
            return;
        }

        ui.ShowResult();
    }

    public void ShowResult()
    {
        // اگر اسکریپت روی خود پنل است، خودش را فعال کن
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (resultPanel != null && !resultPanel.activeSelf) resultPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        float myAvg = EconomyManager.Instance != null ? EconomyManager.Instance.AverageStars : 0f;
        int myCustomers = EconomyManager.Instance != null ? EconomyManager.Instance.reviewCount : 0;
        int myPromo = PromotionManager.Instance != null ? PromotionManager.Instance.MyPromoLevel : 0;

        float rivalAvg = EconomyManager.Instance != null ? EconomyManager.Instance.RivalAverageStars : 0f;
        int rivalCustomers = EconomyManager.Instance != null ? EconomyManager.Instance.rivalReviewCount : 0;
        int rivalPromo = PromotionManager.Instance != null ? PromotionManager.Instance.RivalPromoLevel : 0;

        float myScore = (myAvg * 2000f) + (myCustomers * 20f) + (myPromo * 10f);
        float rivalScore = (rivalAvg * 2000f) + (rivalCustomers * 20f) + (rivalPromo * 10f);

        if (myStarsText != null) myStarsText.text = $"{myAvg:F2} / 5.00";
        if (myCustomerCountText != null) myCustomerCountText.text = myCustomers.ToString();
        if (myPromoText != null) myPromoText.text = GetPromoName(myPromo);

        if (rivalStarsText != null) rivalStarsText.text = $"{rivalAvg:F2} / 5.00";
        if (rivalCustomerCountText != null) rivalCustomerCountText.text = rivalCustomers.ToString();
        if (rivalPromoText != null) rivalPromoText.text = GetPromoName(rivalPromo);

        if (winnerTitleText != null)
        {
            if (Mathf.Abs(myScore - rivalScore) < 1f) winnerTitleText.text = "DRAW!";
            else if (myScore > rivalScore) winnerTitleText.text = "YOU WIN!";
            else winnerTitleText.text = "YOU LOSE!";
        }

        Debug.Log($"[MatchResult] MY Score={myScore:F1} | RIVAL Score={rivalScore:F1}");
    }

    string GetPromoName(int level) => level switch
    {
        1 => "Newspaper",
        2 => "Phone",
        3 => "Billboard",
        _ => "None"
    };
}