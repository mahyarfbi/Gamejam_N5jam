using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CustomerReviewPopup : MonoBehaviour
{
    public static CustomerReviewPopup Instance { get; private set; }

    [Header("Refs")]
    public GameObject panelRoot;      // خود پنل کوچیک (اگه خالی باشه از همین آبجکت استفاده می‌شه)
    public Image starFillImage;       // عکس ۵ ستاره (Type = Filled, Horizontal)
    public TMP_Text reviewText;       // متن نظر مشتری

    [Header("Timing")]
    public float displayDuration = 3f;

    [Header("Review Texts (English for TMP)")]
    public string[] badReviews = new string[]
    {
        "Too slow! My pizza got cold.",
        "This is not what I ordered!",
        "Worst service ever...",
        "I waited forever for this!"
    };

    public string[] goodReviews = new string[]
    {
        "Awesome pizza! Fast delivery.",
        "Delicious! Best shop in town.",
        "Perfect order, thank you!",
        "Great taste and super quick!"
    };

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (panelRoot == null) panelRoot = gameObject;
        panelRoot.SetActive(false);
    }

    public void ShowReview(int stars)
    {
        if (panelRoot == null) panelRoot = gameObject;

        StopAllCoroutines();
        panelRoot.SetActive(true);

        stars = Mathf.Clamp(stars, 0, 5);

        if (starFillImage != null)
        {
            starFillImage.type = Image.Type.Filled;
            starFillImage.fillMethod = Image.FillMethod.Horizontal;
            starFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            starFillImage.fillAmount = stars / 5f;
        }

        if (reviewText != null)
        {
            string[] pool = (stars <= 2 && badReviews.Length > 0) ? badReviews : goodReviews;
            if (pool.Length > 0)
                reviewText.text = pool[Random.Range(0, pool.Length)];
        }

        StartCoroutine(HideAfterDelay());
    }

    IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        if (panelRoot != null) panelRoot.SetActive(false);
    }
}