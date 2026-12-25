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
        Instance = this;
    }

    void Start()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    void Update()
    {
        // اگر پلیر ست نشده بود پیدا کن
        if (player == null)
        {
            var p = FindObjectOfType<PlayerPicks>();
            if (p != null) player = p.transform;
        }

        if (player == null || CustomerQueue.Instance == null) return;

        Customer front = CustomerQueue.Instance.FrontCustomer;

        if (front == null)
        {
            if (panelRoot != null && panelRoot.activeSelf) panelRoot.SetActive(false);
            return;
        }

        float dist = Vector3.Distance(player.position, front.transform.position);

        if (dist <= showDistance)
        {
            if (panelRoot != null && !panelRoot.activeSelf) panelRoot.SetActive(true);
            RefreshText(front);
        }
        else
        {
            if (panelRoot != null && panelRoot.activeSelf) panelRoot.SetActive(false);
        }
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