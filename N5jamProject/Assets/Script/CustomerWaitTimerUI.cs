using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CustomerWaitTimerUI : MonoBehaviour
{
    [Header("Refs")]
    public GameObject panelRoot;          // اختیاری: کل پنل نوار صبر
    public Image patienceFillImage;       // عکس نوار که Type=Filled است
    public TMP_Text timerText;            // اختیاری: متن ثانیه

    [Header("Colors")]
    public Color fullColor = Color.green;
    public Color midColor = Color.yellow;
    public Color lowColor = Color.red;

    void Start()
    {
        if (patienceFillImage != null)
        {
            patienceFillImage.type = Image.Type.Filled;
            patienceFillImage.fillMethod = Image.FillMethod.Horizontal;
            patienceFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        }

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    void Update()
    {
        if (CustomerQueue.Instance == null)
        {
            HideBar();
            return;
        }

        Customer front = CustomerQueue.Instance.FrontCustomer;

        if (front == null || !front.timerStarted)
        {
            HideBar();
            return;
        }

        if (panelRoot != null)
            panelRoot.SetActive(true);

        float maxWait = CustomerQueue.Instance.maxWaitTime;
        float elapsed = Time.time - front.spawnTime;
        float remainingRatio = Mathf.Clamp01(1f - (elapsed / maxWait));

        if (patienceFillImage != null)
        {
            patienceFillImage.fillAmount = remainingRatio;

            // تغییر رنگ نرم از سبز -> زرد -> قرمز
            if (remainingRatio > 0.5f)
                patienceFillImage.color = Color.Lerp(midColor, fullColor, (remainingRatio - 0.5f) * 2f);
            else
                patienceFillImage.color = Color.Lerp(lowColor, midColor, remainingRatio * 2f);
        }

        if (timerText != null)
        {
            float remainingSeconds = Mathf.Max(0f, maxWait - elapsed);
            timerText.text = $"{Mathf.CeilToInt(remainingSeconds)}s";
        }
    }

    void HideBar()
    {
        if (patienceFillImage != null)
            patienceFillImage.fillAmount = 0f;

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }
}