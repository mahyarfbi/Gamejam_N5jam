using Photon.Pun;
using UnityEngine;

public class PromotionManager : MonoBehaviourPun
{
    public static PromotionManager Instance { get; private set; }

    [Header("Prices ($) - قابل تغییر در Inspector")]
    public int newspaperPrice = 25;
    public int phonePrice = 50;
    public int billboardPrice = 100;

    [Header("Permanent Spawn Boost Multipliers")]
    public float newspaperBoost = 1.5f;
    public float phoneBoost = 2f;
    public float billboardBoost = 3f;

    // وضعیت فعلی (دائمی تا پایان مسابقه)
    float activeBoost = 1f;
    PromotionType? activePromotion = null;

    public bool HasPromotion => activePromotion.HasValue;
    public float CurrentBoost => activeBoost;
    public PromotionType? ActivePromotionType => activePromotion;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public int GetPrice(PromotionType type) => type switch
    {
        PromotionType.Newspaper => newspaperPrice,
        PromotionType.Phone => phonePrice,
        PromotionType.Billboard => billboardPrice,
        _ => 0
    };

    public float GetBoost(PromotionType type) => type switch
    {
        PromotionType.Newspaper => newspaperBoost,
        PromotionType.Phone => phoneBoost,
        PromotionType.Billboard => billboardBoost,
        _ => 1f
    };
    public int RivalPromoLevel { get; private set; } = 0;

    public int GetPromoLevel(PromotionType? type) => type switch
    {
        PromotionType.Newspaper => 1,
        PromotionType.Phone => 2,
        PromotionType.Billboard => 3,
        _ => 0
    };

    public int MyPromoLevel => GetPromoLevel(activePromotion);
    public bool CanBuy(PromotionType type)
    {
        // اگه قبلاً پلن بهتر یا مساوی خریده، نیازی به خرید مجدد نیست
        if (HasPromotion && GetBoost(type) <= activeBoost)
            return false;

        if (EconomyManager.Instance == null)
            return false;

        return EconomyManager.Instance.CanAfford(GetPrice(type));
    }

    public bool TryBuyPromotion(PromotionType type)
    {
        if (!CanBuy(type))
        {
            Debug.Log($"[Promo] Cannot buy {type} (either not enough money or already owned/weaker).");
            return false;
        }

        int cost = GetPrice(type);
        EconomyManager.Instance.SpendMoney(cost);

        activeBoost = GetBoost(type);
        activePromotion = type;

        // اعمال دائمی روی صف مغازه خودت
        if (CustomerQueue.Instance != null)
            CustomerQueue.Instance.ApplySpawnBoost(activeBoost);

        if (PhotonNetwork.InRoom && photonView != null)
            photonView.RPC(nameof(RPC_SyncPromoLevel), RpcTarget.Others, MyPromoLevel);
        Debug.Log($"✅ Bought permanent {type} for ${cost} | Spawn Boost: {activeBoost}x");
        return true;
    }
    [PunRPC]
    void RPC_SyncPromoLevel(int level)
    {
        RivalPromoLevel = level;
    }
}