using UnityEngine;

public class MatchManager : MonoBehaviour
{
    public static MatchManager Instance { get; private set; }

    [Header("Match")]
    public float matchDuration = 300f; // 5 دقیقه
    public float remainingTime;
    public bool matchEnded = false;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        remainingTime = matchDuration;
        matchEnded = false;
    }

    void Update()
    {
        if (matchEnded) return;

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            EndMatch();
        }
    }

    void EndMatch()
    {
        if (matchEnded) return;
        matchEnded = true;

        Debug.Log("[MatchManager] Match ended!");

        // 🆕 انتقال بازیکن به سکو
        if (PodiumManager.Instance != null)
            PodiumManager.Instance.MoveLocalPlayerToPodium();

        // نمایش پنل پایان بازی
        MatchResultUI.ShowResultStatic();
    }
}