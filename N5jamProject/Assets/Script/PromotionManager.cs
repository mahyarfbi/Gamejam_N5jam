using Photon.Pun;
using UnityEngine;

public class PromotionManager : MonoBehaviourPun
{
    public static PromotionManager Instance { get; private set; }

    [Header("Prices ($)")]
    public int tvPrice = 25;
    public int mobilePrice = 50;
    public int billboardPrice = 100;

    [Header("Permanent Spawn Boost Multipliers")]
    public float tvBoost = 2.5f;
    public float mobileBoost = 4f;
    public float billboardBoost = 6f;

    float activeBoost = 1f;
    PromotionType? activePromotion = null;

    public int RivalPromoLevel { get; private set; } = 0;
    public bool HasPromotion => activePromotion.HasValue;
    public float CurrentBoost => activeBoost;
    public PromotionType? ActivePromotionType => activePromotion;
    public int MyPromoLevel => GetPromoLevel(activePromotion);

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public int GetPromoLevel(PromotionType? type) => type switch
    {
        PromotionType.TV => 1,
        PromotionType.Mobile => 2,
        PromotionType.Billboard => 3,
        _ => 0
    };

    public string GetPromoName(int level) => level switch
    {
        1 => "TV",
        2 => "Mobile",
        3 => "Billboard",
        _ => "None"
    };

    public int GetPrice(PromotionType type) => type switch
    {
        PromotionType.TV => tvPrice,
        PromotionType.Mobile => mobilePrice,
        PromotionType.Billboard => billboardPrice,
        _ => 0
    };

    public float GetBoost(PromotionType type) => type switch
    {
        PromotionType.TV => tvBoost,
        PromotionType.Mobile => mobileBoost,
        PromotionType.Billboard => billboardBoost,
        _ => 1f
    };

    public bool CanBuy(PromotionType type)
    {
        if (HasPromotion && GetBoost(type) <= activeBoost) return false;
        if (EconomyManager.Instance == null) return false;
        return EconomyManager.Instance.CanAfford(GetPrice(type));
    }

    public bool TryBuyPromotion(PromotionType type)
    {
        if (!CanBuy(type)) return false;

        int cost = GetPrice(type);
        EconomyManager.Instance.SpendMoney(cost);

        activeBoost = GetBoost(type);
        activePromotion = type;

        if (CustomerQueue.Instance != null)
            CustomerQueue.Instance.ApplySpawnBoost(activeBoost);

        if (PhotonNetwork.InRoom)
        {
            PhotonView pv = photonView != null ? photonView : (EconomyManager.Instance != null ? EconomyManager.Instance.GetComponent<PhotonView>() : null);
            if (pv != null)
                pv.RPC(nameof(RPC_SyncPromoLevel), RpcTarget.Others, MyPromoLevel);
        }

        Debug.Log($"✅ Bought permanent {type} for ${cost} | Boost: {activeBoost}x");
        return true;
    }

    [PunRPC]
    void RPC_SyncPromoLevel(int level)
    {
        RivalPromoLevel = level;
    }
}