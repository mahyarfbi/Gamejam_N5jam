using TMPro;
using UnityEngine;

public class CustomerWaitTimerUI : MonoBehaviour
{
    public TMP_Text timerText;

    [Header("Display Mode")]
    [Tooltip("اگر تیک بزنی به‌جای زمان گذشته، زمان باقی‌مانده تا maxWaitTime رو نشون می‌ده")]
    public bool showCountdown = false;
    public float maxWaitTime = 60f;

    void Update()
    {
        if (timerText == null || CustomerQueue.Instance == null) return;

        Customer front = CustomerQueue.Instance.FrontCustomer;

        // اگه مشتری اول صف نیست یا تایمرش هنوز شروع نشده (به پوینت ۱ نرسیده)
        if (front == null || !front.timerStarted)
        {
            timerText.text = "";
            return;
        }

        float elapsed = Time.time - front.spawnTime;
        float displayTime = showCountdown ? Mathf.Max(0f, maxWaitTime - elapsed) : elapsed;

        timerText.text = $"{displayTime:F1}s";

        // تغییر رنگ بر اساس کیفیت زمان (مطابق CalculateBaseStarsByTime)
        if (elapsed <= 15f)
            timerText.color = Color.green;
        else if (elapsed <= 25f)
            timerText.color = Color.yellow;
        else if (elapsed <= 35f)
            timerText.color = new Color(1f, 0.5f, 0f); // نارنجی
        else
            timerText.color = Color.red;
    }
}