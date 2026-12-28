using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerStatsUI : MonoBehaviour
{
    [Header("Money")]
    public TMP_Text moneyText;          // عدد پول (مثلاً 1,234)

    [Header("Customers")]
    public TMP_Text customerCountText;  // تعداد مشتری‌ها (مثلاً 11)

    [Header("Average Stars")]
    [Tooltip("اگر عکس ۵ ستاره یک Image با حالت Filled هست، این را وصل کن")]
    public Image starsFillImage;

    [Tooltip("اگر ۵ تا ستاره جداگانه داری، این‌ها را وصل کن (اختیاری)")]
    public Image[] starIcons;
    public Color starActiveColor = Color.yellow;
    public Color starInactiveColor = Color.white;

    [Header("Optional Timer")]
    public TMP_Text timerText;          // اگر تایمر بازی هم تو UI داری (اختیاری)

    void Start()
    {
        if (starsFillImage != null)
        {
            starsFillImage.type = Image.Type.Filled;
            starsFillImage.fillMethod = Image.FillMethod.Horizontal;
            starsFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        }
    }

    void Update()
    {
        if (EconomyManager.Instance == null) return;

        var eco = EconomyManager.Instance;

        // 1) پول با جداکننده‌ی هزارگان (مثلاً 1,234)
        if (moneyText != null)
            moneyText.text = eco.money.ToString("N0");

        // 2) تعداد مشتری‌های سرو شده
        if (customerCountText != null)
            customerCountText.text = eco.reviewCount.ToString();

        // 3) میانگین ستاره (از 0 تا 5)
        float avg = Mathf.Clamp(eco.AverageStars, 0f, 5f);

        // حالت الف: یک Image با Filled
        if (starsFillImage != null)
            starsFillImage.fillAmount = avg / 5f;

        // حالت ب: ۵ تا عکس ستاره‌ی جدا
        if (starIcons != null && starIcons.Length > 0)
        {
            for (int i = 0; i < starIcons.Length; i++)
            {
                if (starIcons[i] == null) continue;
                // ستاره‌ی i وقتی روشن می‌شه که میانگین حداقل از i+0.5 گذشته باشه (گرد کردن طبیعی)
                bool active = avg >= (i + 0.5f);
                starIcons[i].color = active ? starActiveColor : starInactiveColor;
            }
        }

        // اختیاری: تایمر مسابقه
        if (timerText != null && MatchManager.Instance != null)
        {
            float t = MatchManager.Instance.remainingTime;
            int minutes = Mathf.FloorToInt(t / 60f);
            int seconds = Mathf.FloorToInt(t % 60f);
            timerText.text = $"{minutes:00}:{seconds:00}";
        }
    }
}