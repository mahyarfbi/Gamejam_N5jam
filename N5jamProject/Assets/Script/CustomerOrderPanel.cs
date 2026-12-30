using System.Text;
using TMPro;
using UnityEngine;
using Photon.Pun;

public class CustomerOrderPanel : MonoBehaviour
{
    public static CustomerOrderPanel Instance { get; private set; }

    [Header("UI Refs")]
    public GameObject panelRoot;
    public TMP_Text pizzaNameTXT;
    public Transform pizzaImagesParent; // PizzalMG

    [Header("Range")]
    public Transform player; // اختیاری؛ در آنلاین خودکار با IsMine جایگزین می‌شود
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
        FindLocalPlayer();
    }

    void Update()
    {
        if ((MatchManager.Instance != null && MatchManager.Instance.matchEnded) ||
      (player != null && player.GetComponent<PlayerMovement>() != null && player.GetComponent<PlayerMovement>().IsOnPodium))
        {
            if (panelRoot != null && panelRoot.activeSelf)
                panelRoot.SetActive(false);
            return;
        }

        EnsureLocalPlayer();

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

    void FindLocalPlayer()
    {
        player = null;
        EnsureLocalPlayer();
    }

    void EnsureLocalPlayer()
    {
        // اگر player از قبل ست شده، چک کن مال خودت (IsMine) باشد
        if (player != null)
        {
            PhotonView existingPv = player.GetComponent<PhotonView>();
            if (existingPv == null || existingPv.IsMine)
                return; // درسته

            player = null; // اشتباه بود (مثلاً هاست بوده)
        }

        // پیدا کردن بازیکن لوکال با چک IsMine
        PlayerPicks[] all = FindObjectsOfType<PlayerPicks>();
        foreach (var picks in all)
        {
            PhotonView pv = picks.GetComponent<PhotonView>();
            if (pv == null || pv.IsMine)
            {
                player = picks.transform;
                return;
            }
        }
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

        HideAll();
    }

    public void RefreshIfShowing(Customer customer)
    {
        if (panelRoot != null && panelRoot.activeSelf)
            RefreshText(customer);
    }

    void RefreshText(Customer customer)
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

            GameObject img = FindPizzaImage(type);
            if (img != null) img.SetActive(true);

            if (sb.Length > 0) sb.Append(" + ");
            sb.Append($"{type} x{count}");
        }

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