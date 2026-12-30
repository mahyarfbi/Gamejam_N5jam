using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PromotionUI : MonoBehaviour
{
    public static PromotionUI Instance { get; private set; }

    [Header("Refs")]
    public Transform player;          // به بازیکن وصل کن
    public Transform computer;        // به کامپیوتر وصل کن
    public GameObject panelRoot;      // پنل UI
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
        Instance = this;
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
        player = FindAnyObjectByType<PlayerPicks>().transform;
    }
    
    void Update()
    {
      
        if (player == null || computer == null) return;

        float dist = Vector3.Distance(player.position, computer.position);
        bool inRange = dist <= openDistance;

        // باز/بسته کردن با E وقتی نزدیکه
        if (inRange && Input.GetKeyDown(KeyCode.E))
        {
            if (IsOpen) Close();
            else Open();
        }

        // بستن با ESC یا Back (back در Start وصل شده)
        if (IsOpen && Input.GetKeyDown(KeyCode.Backspace))
            Close();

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