using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class EconomyManager : MonoBehaviourPunCallbacks
{
    public static EconomyManager Instance { get; private set; }

    [Header("My Stats")]
    public int money = 0;
    public int totalStars = 0;
    public int reviewCount = 0;

    [Header("Rival Stats (Synced)")]
    public int rivalMoney = 0;
    public int rivalTotalStars = 0;
    public int rivalReviewCount = 0;

    public float AverageStars => reviewCount > 0 ? (float)totalStars / reviewCount : 0f;
    public float RivalAverageStars => rivalReviewCount > 0 ? (float)rivalTotalStars / rivalReviewCount : 0f;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // ثبت ریویو یک مشتری کامل‌شده
    public void AddCustomerReview(int stars, int earnedMoney)
    {
        stars = Mathf.Clamp(stars, 0, 5);

        totalStars += stars;
        reviewCount++;
        money += earnedMoney;

        Debug.Log($"[Economy] Review +{stars}★, Money +{earnedMoney}$ | AvgStars: {AverageStars:F2} | TotalMoney: {money}");

        SyncStatsToRival();
    }

    public bool CanAfford(int cost) => money >= cost;

    public bool SpendMoney(int cost)
    {
        if (!CanAfford(cost)) return false;
        money -= cost;
        Debug.Log($"[Economy] Spent {cost}$ | Remaining: {money}");
        SyncStatsToRival();
        return true;
    }

    void SyncStatsToRival()
    {
        if (PhotonNetwork.InRoom && photonView != null)
        {
            photonView.RPC(nameof(RPC_ReceiveRivalStats), RpcTarget.Others, money, totalStars, reviewCount);
        }
    }

    [PunRPC]
    void RPC_ReceiveRivalStats(int rMoney, int rTotalStars, int rReviewCount)
    {
        rivalMoney = rMoney;
        rivalTotalStars = rTotalStars;
        rivalReviewCount = rReviewCount;
        Debug.Log($"[Economy] Rival updated -> Money: {rivalMoney}, AvgStars: {RivalAverageStars:F2}");
    }
}