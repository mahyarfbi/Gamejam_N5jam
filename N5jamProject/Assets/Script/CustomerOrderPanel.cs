using System.Text;
using TMPro;
using UnityEngine;

public class CustomerOrderPanel : MonoBehaviour
{
    public static CustomerOrderPanel Instance { get; private set; }

    [Header("UI Refs")]
    public GameObject panelRoot;
    public TMP_Text pizzaNameTXT;         // متن کنار عکس
    public Transform pizzaImagesParent;   // PizzalMG

    [Header("Range")]
    public Transform player;
    public float showDistance = 8f;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (panelRoot == null) panelRoot = gameObject;
        panelRoot.SetActive(false);
        HideAll();
    }

    void Update()
    {
        if (player == null)
        {
            var picks = FindObjectOfType<PlayerPicks>();
            if (picks != null) player = picks.transform;
        }

        if (player == null || CustomerQueue.Instance == null)
        {
            ClosePanel();
            return;
        }

        Customer front = CustomerQueue.Instance.FrontCustomer;
        if (front == null)
        {
            ClosePanel();
            return;
        }

        float dist = Vector3.Distance(player.position, front.transform.position);
        if (dist <= showDistance) OpenPanel(front);
        else ClosePanel();
    }

    void OpenPanel(Customer customer)
    {
        if (panelRoot != null && !panelRoot.activeSelf)
            panelRoot.SetActive(true);

        Refresh(customer);
    }

    void ClosePanel()
    {
        HideAll();
        if (panelRoot != null && panelRoot.activeSelf)
            panelRoot.SetActive(false);
    }

    public void RefreshIfShowing(Customer customer)
    {
        if (panelRoot != null && panelRoot.activeSelf)
            Refresh(customer);
    }

    void Refresh(Customer customer)
    {
        if (customer == null) return;

        HideAll();

        var sb = new StringBuilder();
        bool hasAny = false;

        foreach (PizzaType type in System.Enum.GetValues(typeof(PizzaType)))
        {
            int count = customer.GetRemainingCount(type);
            if (count <= 0) continue;

            hasAny = true;

            // روشن کردن عکس مربوطه
            GameObject img = FindPizzaImage(type);
            if (img != null) img.SetActive(true);

            if (sb.Length > 0) sb.Append(" + ");
            sb.Append($"{type} x{count}");
        }

        // 🆕 متن دقیقاً همراه عکس روشن می‌شود
        if (pizzaNameTXT != null)
        {
            pizzaNameTXT.text = sb.ToString();
            pizzaNameTXT.gameObject.SetActive(hasAny);
        }
    }

    void HideAll()
    {
        if (pizzaImagesParent != null)
        {
            foreach (Transform child in pizzaImagesParent)
            {
                if (child.name.EndsWith(" IMG"))
                    child.gameObject.SetActive(false);
            }
        }

        // 🆕 خاموش کردن متن همراه با عکس‌ها
        if (pizzaNameTXT != null)
            pizzaNameTXT.gameObject.SetActive(false);
    }

    GameObject FindPizzaImage(PizzaType type)
    {
        if (pizzaImagesParent == null) return null;
        Transform t = pizzaImagesParent.Find(type.ToString() + " IMG");
        return t != null ? t.gameObject : null;
    }
}