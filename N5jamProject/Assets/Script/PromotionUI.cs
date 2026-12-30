using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;

public class PromotionUI : MonoBehaviour
{
    public static PromotionUI Instance { get; private set; }

    [Header("Refs")]
    public Transform player;          // خالی بگذار تا بازیکن لوکال را پیدا کند
    public Transform computer;        // کامپیوتر همین مغازه
    public GameObject panelRoot;      // به PromotWindos وصل کن
    public Button backButton;         // به BackBTN وصل کن

    [Header("Distance")]
    public float openDistance = 3f;

    [Header("Promotion Buttons")]
    public Button tvButton;           // به دکمه TV وصل کن
    public Button mobileButton;       // به دکمه Mobile وصل کن
    public Button billboardButton;    // به دکمه Bilboard وصل کن

    [Header("Price Labels (اختیاری)")]
    public TMP_Text tvPriceText;
    public TMP_Text mobilePriceText;
    public TMP_Text billboardPriceText;

    [Header("Status (اختیاری)")]
    public TMP_Text boostStatusText;

    public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

    void Awake()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    void Start()
    {
        if (tvButton != null)
            tvButton.onClick.AddListener(() => Buy(PromotionType.TV));
        if (mobileButton != null)
            mobileButton.onClick.AddListener(() => Buy(PromotionType.Mobile));
        if (billboardButton != null)
            billboardButton.onClick.AddListener(() => Buy(PromotionType.Billboard));
        if (backButton != null)
            backButton.onClick.AddListener(Close);

        FindLocalPlayer();
    }

    void FindLocalPlayer()
    {
        if (player != null)
        {
            PhotonView pvExisting = player.GetComponent<PhotonView>();
            if (pvExisting == null || !PhotonNetwork.InRoom || pvExisting.IsMine)
                return;
            player = null;
        }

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
        if (MatchManager.Instance != null && MatchManager.Instance.matchEnded)
        {
            if (IsOpen) Close();
            return;
        }

        if (player == null) FindLocalPlayer();
        if (player == null || computer == null) return;

        float dist = Vector3.Distance(player.position, computer.position);
        bool inRange = dist <= openDistance;

        if (inRange && Input.GetKeyDown(KeyCode.E))
        {
            if (IsOpen) Close();
            else Open();
        }

        if (IsOpen && Input.GetKeyDown(KeyCode.Backspace))
            Close();

        if (IsOpen && !inRange)
        {
            Close();
            return;
        }

        if (!IsOpen) return;
        if (PromotionManager.Instance == null) return;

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

        if (Instance == this) Instance = null;
    }

    void Buy(PromotionType type)
    {
        if (PromotionManager.Instance != null)
            PromotionManager.Instance.TryBuyPromotion(type);
    }
}