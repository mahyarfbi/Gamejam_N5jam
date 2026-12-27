using System.Text;
using TMPro;
using UnityEngine;

public class CustomerOrderPanel : MonoBehaviour
{
    public static CustomerOrderPanel Instance { get; private set; }

    public GameObject panelRoot;
    public TMP_Text orderText;

    [Header("Range")]
    public Transform player;
    public float showDistance = 10f;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    void Update()
    {
        // 🆕 پیدا کردن خودکار بازیکن اگر در Inspector وصل نشده
        if (player == null)
        {
            var picks = FindObjectOfType<PlayerPicks>();
            if (picks != null) player = picks.transform;
        }

        if (player == null || CustomerQueue.Instance == null) return;

        Customer front = CustomerQueue.Instance.FrontCustomer;

        if (front == null)
        {
            ClosePanel();
            return;
        }

        float dist = Vector3.Distance(player.position, front.transform.position);
        Debug.Log($"[OrderPanel] Dist to FrontCustomer #{front.customerId} = {dist:F2}");

        if (dist <= showDistance)
            OpenPanel(front);
        else
            ClosePanel();
    }

    void OpenPanel(Customer customer)
    {
        if (panelRoot != null && !panelRoot.activeSelf)
            panelRoot.SetActive(true);

        RefreshText(customer);
    }

    void ClosePanel()
    {
        if (panelRoot != null && panelRoot.activeSelf)
            panelRoot.SetActive(false);
    }

    void RefreshText(Customer customer)
    {
        if (orderText == null || customer == null) return;

        var sb = new StringBuilder();
        sb.AppendLine($"Order #{customer.customerId}");
        sb.Append(customer.GetRemainingOrderText());
        orderText.text = sb.ToString();
    }

    public void RefreshIfShowing(Customer customer)
    {
        if (panelRoot != null && panelRoot.activeSelf)
            RefreshText(customer);
    }
}