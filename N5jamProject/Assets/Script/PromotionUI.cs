using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;

public class PromotionUI : MonoBehaviour
{
    public static PromotionUI Instance { get; private set; }

    [Header("Refs")]
    public Transform player;
    public Transform computer;
    public GameObject panelRoot;      // PromotWindos
    public Button backButton;         // BackBTN

    [Header("Distance")]
    public float openDistance = 3f;

    [Header("Promotion Buttons")]
    public Button tvButton;           // TV
    public Button mobileButton;       // Mobile
    public Button billboardButton;    // Bilboard

    [Header("Price Labels")]
    public TMP_Text tvPriceText;
    public TMP_Text mobilePriceText;
    public TMP_Text billboardPriceText;

    [Header("Status")]
    public TMP_Text boostStatusText;

    public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

    void Awake()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    void Start()
    {
        if (tvButton != null) tvButton.onClick.AddListener(() => Buy(PromotionType.TV));
        if (mobileButton != null) mobileButton.onClick.AddListener(() => Buy(PromotionType.Mobile));
        if (billboardButton != null) billboardButton.onClick.AddListener(() => Buy(PromotionType.Billboard));
        if (backButton != null) backButton.onClick.AddListener(Close);

        FindLocalPlayer();
    }

    void FindLocalPlayer()
    {
        PlayerPicks[] all = FindObjectsByType<PlayerPicks>(FindObjectsSortMode.None);
        foreach (var p in all)
        {
            if (p == null) continue;
            PhotonView pv = p.GetComponent<PhotonView>();
            if (pv == null || !PhotonNetwork.InRoom || pv.IsMine)
            {
                player = p.transform;
                return;
            }
        }
    }

    void Update()
    {
        if (player == null) FindLocalPlayer();
        if (player == null || computer == null) return;

        float dist = Vector3.Distance(player.position, computer.position);
        bool inRange = dist <= openDistance;

        if (inRange && Input.GetKeyDown(KeyCode.E))
        {
            if (IsOpen) Close();
            else Open();
        }

        if (IsOpen && (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Escape)))
            Close();

        if (!IsOpen || PromotionManager.Instance == null) return;

        var pm = PromotionManager.Instance;
        int money = EconomyManager.Instance != null ? EconomyManager.Instance.money : 0;

        if (tvButton != null)
            tvButton.interactable = money >= pm.tvPrice && pm.GetBoost(PromotionType.TV) > pm.CurrentBoost;
        if (mobileButton != null)
            mobileButton.interactable = money >= pm.mobilePrice && pm.GetBoost(PromotionType.Mobile) > pm.CurrentBoost;
        if (billboardButton != null)
            billboardButton.interactable = money >= pm.billboardPrice && pm.GetBoost(PromotionType.Billboard) > pm.CurrentBoost;

        if (tvPriceText != null) tvPriceText.text = $"${pm.tvPrice}";
        if (mobilePriceText != null) mobilePriceText.text = $"${pm.mobilePrice}";
        if (billboardPriceText != null) billboardPriceText.text = $"${pm.billboardPrice}";

        if (boostStatusText != null)
        {
            if (pm.HasPromotion)
                boostStatusText.text = $"AD BOOST: {pm.CurrentBoost}x ({pm.ActivePromotionType})";
            else
                boostStatusText.text = "No Promotion";
        }
    }

    public void Open()
    {
        Instance = this;
        if (panelRoot != null) panelRoot.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Close()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Buy(PromotionType type)
    {
        if (PromotionManager.Instance != null)
            PromotionManager.Instance.TryBuyPromotion(type);
    }
}