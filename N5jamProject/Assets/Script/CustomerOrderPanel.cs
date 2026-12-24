using Photon.Pun;
using System.Text;
using TMPro;
using UnityEngine;

public class CustomerOrderPanel : MonoBehaviour
{
    public static CustomerOrderPanel Instance { get; private set; }

    [Header("UI")]
    public GameObject panelRoot;      // کل پنل (Canvas/Panel)
    public TMP_Text orderText;        // متن سفارش

    [Header("Range")]
     Transform player;
    public float showDistance = 3f;   // فاصله‌ای که پنل باز می‌شه
    public float hideDistance = 3.5f; // فاصله‌ای که بسته می‌شه (کمی بیشتر برای جلوگیری از flicker)

    Customer currentCustomer;
    bool isOpen;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (player == null)
        {
            // پیدا کردن بازیکن خودت
            foreach (var p in FindObjectsOfType<PhotonView>())
            {
                if (p.IsMine && p.GetComponent<PlayerPicks>() != null)
                {
                    player = p.transform;
                    break;
                }
            }
        }
    }

    void Update()
    {
        if (player == null) return;

        // نزدیک‌ترین مشتری رو پیدا کن
        Customer nearest = FindNearestCustomer();

        if (nearest == null)
        {
            ClosePanel();
            return;
        }

        float dist = Vector3.Distance(player.position, nearest.transform.position);

        if (!isOpen && dist <= showDistance)
        {
            OpenPanel(nearest);
        }
        else if (isOpen && dist >= hideDistance)
        {
            ClosePanel();
        }
        else if (isOpen && nearest != currentCustomer)
        {
            // مشتری عوض شد
            OpenPanel(nearest);
        }
    }
    public void ToggleFor(Customer customer)
    {
        if (customer == null) return;

        if (isOpen && currentCustomer == customer)
            ClosePanel();
        else
            OpenPanel(customer);
    }
    Customer FindNearestCustomer()
    {
        Customer[] all = FindObjectsOfType<Customer>();
        Customer best = null;
        float bestDist = float.MaxValue;

        foreach (var c in all)
        {
            if (c == null) continue;
            if (c.state == CustomerState.WalkingToExit || c.state == CustomerState.Done) continue;

            float d = Vector3.Distance(player.position, c.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = c;
            }
        }

        return best;
    }

    void OpenPanel(Customer customer)
    {
        currentCustomer = customer;
        isOpen = true;

        if (panelRoot != null) panelRoot.SetActive(true);
        RefreshText(customer);
    }
    public void RefreshIfShowing(Customer customer)
    {
        if (isOpen && currentCustomer == customer)
            RefreshText(customer);
    }
    void ClosePanel()
    {
        currentCustomer = null;
        isOpen = false;

        if (panelRoot != null) panelRoot.SetActive(false);
    }

    void RefreshText(Customer customer)
    {
        if (orderText == null || customer == null) return;
        orderText.text = $"Order #{customer.customerId}\n" + customer.GetRemainingOrderText();
    }
}