using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;

public class PromotionUI : MonoBehaviour
{
    public static PromotionUI Instance { get; private set; }

    [Header("Refs")]
    public Transform player;          // خالی بگذار؛ خودکار بازیکن لوکال را پیدا می‌کند
    public Transform computer;        // کامپیوتر همین مغازه
    public GameObject panelRoot;      // پنل UI همین کامپیوتر
    public Button backButton;

    [Header("Distance")]
    public float openDistance = 3f;

    [Header("Promotion Buttons")]
    public Button newspaperButton;
    public Button phoneButton;
    public Button billboardButton;

    [Header("Price Labels")]
    public TMP_Text newspaperPriceText;
    public TMP_Text phonePriceText;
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
        if (newspaperButton != null)
            newspaperButton.onClick.AddListener(() => Buy(PromotionType.Newspaper));
        if (phoneButton != null)
            phoneButton.onClick.AddListener(() => Buy(PromotionType.Phone));
        if (billboardButton != null)
            billboardButton.onClick.AddListener(() => Buy(PromotionType.Billboard));
        if (backButton != null)
            backButton.onClick.AddListener(Close);

        FindLocalPlayer();
    }

    void FindLocalPlayer()
    {
        // اگر پلیر از قبل ست شده ولی مال من نیست، پاکش کن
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
        // بازی تمام شده؟ پنل بسته باشد
        if (PromotionUI.Instance != null && PromotionUI.Instance.IsOpen)
            return;

        if (player == null) FindLocalPlayer();
        if (player == null || computer == null) return;

        float dist = Vector3.Distance(player.position, computer.position);
        bool inRange = dist <= openDistance;

        // باز/بسته کردن با E وقتی نزدیک کامپیوتر هستی
        if (inRange && Input.GetKeyDown(KeyCode.E))
        {
            if (IsOpen) Close();
            else Open();
        }

        // بستن با Backspace
        if (IsOpen && Input.GetKeyDown(KeyCode.Backspace))
            Close();

        // اگر از محدوده خارج شدی و پنل باز بود، خودکار ببند
        if (IsOpen && !inRange)
        {
            Close();
            return;
        }

        if (!IsOpen) return;
        if (PromotionManager.Instance == null) return;

        var pm = PromotionManager.Instance;
        int money = EconomyManager.Instance != null ? EconomyManager.Instance.money : 0;

        if (newspaperButton != null)
            newspaperButton.interactable = money >= pm.newspaperPrice && pm.GetBoost(PromotionType.Newspaper) > pm.CurrentBoost;
        if (phoneButton != null)
            phoneButton.interactable = money >= pm.phonePrice && pm.GetBoost(PromotionType.Phone) > pm.CurrentBoost;
        if (billboardButton != null)
            billboardButton.interactable = money >= pm.billboardPrice && pm.GetBoost(PromotionType.Billboard) > pm.CurrentBoost;

        if (newspaperPriceText != null) newspaperPriceText.text = $"${pm.newspaperPrice}";
        if (phonePriceText != null) phonePriceText.text = $"${pm.phonePrice}";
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

        if (Instance == this)
            Instance = null;
    }

    void Buy(PromotionType type)
    {
        if (PromotionManager.Instance != null)
            PromotionManager.Instance.TryBuyPromotion(type);
    }
}