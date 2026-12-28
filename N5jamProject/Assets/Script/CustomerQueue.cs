using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class CustomerQueue : MonoBehaviour
{
    public static CustomerQueue Instance { get; private set; }

    [Header("Shop Ownership")]
    public int ownerActorNumber = 1;

    [Header("Refs")]
    public GameObject[] customerPrefabs;
    public Transform spawnPoint;
    public Transform exitPoint;
    public List<Transform> queuePositions = new List<Transform>();

    [Header("Queue")]
    public int maxQueueSize = 3;
    public float firstSpawnDelay = 6f;
    public float spawnInterval = 15f;
    public float minSpawnInterval = 2.5f;

    [Header("Order Generation")]
    [Range(1, 2)] public int minTypes = 1;
    [Range(1, 2)] public int maxTypes = 2;
    [Range(1, 2)] public int minQtyPerType = 1;
    [Range(1, 2)] public int maxQtyPerType = 2;

    List<Customer> customers = new List<Customer>();
    int nextCustomerId = 1;
    float spawnTimer;
    float spawnBoostMultiplier = 1f;
    bool isMyShop = false;

    public Customer FrontCustomer
    {
        get
        {
            if (customers.Count == 0) return null;
            Customer first = customers[0];
            if (first == null) return null;
            if (first.isLeaving || first.state == CustomerState.WalkingToExit || first.state == CustomerState.Done)
                return null;
            return first;
        }
    }

    void Awake()
    {
        int localActor = (PhotonNetwork.InRoom && PhotonNetwork.LocalPlayer != null)
            ? PhotonNetwork.LocalPlayer.ActorNumber
            : 1;

        isMyShop = (ownerActorNumber == 0 || ownerActorNumber == localActor);

        if (isMyShop)
            Instance = this;
    }

    void Start()
    {
        if (!isMyShop)
        {
            enabled = false;
            return;
        }

        spawnTimer = firstSpawnDelay;
    }

    void Update()
    {
        if (!isMyShop) return;

        if (MatchManager.Instance != null && MatchManager.Instance.matchEnded)
            return;

        // پاکسازی ایمنی اگر مشتری اول به هر دلیلی نابود شده بود
        if (customers.Count > 0)
        {
            Customer first = customers[0];
            if (first == null || first.state == CustomerState.Done)
            {
                customers.RemoveAt(0);
                RepositionQueue();
                UpdateFrontCustomer();
            }
        }

        spawnTimer -= Time.deltaTime;
        int limit = Mathf.Min(maxQueueSize, queuePositions.Count);

        if (spawnTimer <= 0f && customers.Count < limit)
        {
            SpawnCustomer();

            float interval = spawnInterval / Mathf.Max(1f, spawnBoostMultiplier);
            spawnTimer = Mathf.Max(minSpawnInterval, interval);
        }
    }

    void SpawnCustomer()
    {
        if (customerPrefabs == null || customerPrefabs.Length == 0 || queuePositions.Count == 0)
            return;

        int slot = customers.Count;
        if (slot >= queuePositions.Count) return;

        CustomerOrder order = GenerateRandomOrder();

        Vector3 spawnPos = spawnPoint != null
            ? spawnPoint.position
            : queuePositions[queuePositions.Count - 1].position;

        List<Vector3> path = new List<Vector3>();
        for (int i = queuePositions.Count - 1; i >= slot; i--)
        {
            if (queuePositions[i] != null)
                path.Add(queuePositions[i].position);
        }

        GameObject prefab = customerPrefabs[Random.Range(0, customerPrefabs.Length)];
        GameObject go = Instantiate(prefab, spawnPos, Quaternion.identity);
        Customer c = go.GetComponent<Customer>();
        if (c == null) { Destroy(go); return; }

        c.Initialize(nextCustomerId++, order, spawnPos, path, slot == 0);
        customers.Add(c);

        Debug.Log($"[CustomerQueue] Spawned customer #{c.customerId}, slot={slot}, total={customers.Count}");
    }

    public bool ServeFrontCustomer(PizzaType type)
    {
        if (!isMyShop) return false;
        if (customers.Count == 0) return false;

        Customer front = customers[0];
        if (front == null)
        {
            customers.RemoveAt(0);
            RepositionQueue();
            UpdateFrontCustomer();
            return false;
        }
        if (front.isLeaving || front.reviewGiven)
            return false;
        if (front.state == CustomerState.WalkingToExit || front.state == CustomerState.Done)
            return false;

        bool isCorrect = front.NeedsPizza(type);

        if (isCorrect)
        {
            front.AcceptPizza(type);

            int basePrice = GetPizzaPrice(type);
            float elapsed = Time.time - front.spawnTime;
            int speedBonus = elapsed <= 20f ? 5 : 0;
            front.moneyEarned += basePrice + speedBonus;
        }
        else
        {
            front.starPenalty += 3;
            front.CompleteOneRemainingItem();
        }

        if (front.IsOrderComplete())
        {
            if (front.reviewGiven) return true; // 🆕 جلوگیری از ثبت دوباره
            front.reviewGiven = true;           // 🆕

            float timeTaken = Time.time - front.spawnTime;
            int baseStars = front.CalculateBaseStarsByTime(timeTaken);
            int finalStars = Mathf.Clamp(baseStars - front.starPenalty, 0, 5);

            if (EconomyManager.Instance != null)
                EconomyManager.Instance.AddCustomerReview(finalStars, front.moneyEarned);

            Vector3 exitPos = exitPoint != null
                ? exitPoint.position
                : transform.position + Vector3.forward * 5f;

            Customer leavingCustomer = front;

            leavingCustomer.Leave(exitPos, () =>
            {
                if (leavingCustomer != null && customers.Contains(leavingCustomer))
                {
                    customers.Remove(leavingCustomer);
                    RepositionQueue();
                    UpdateFrontCustomer();
                }
            });
        }

        return true;
    }

    void RepositionQueue()
    {
        for (int i = 0; i < customers.Count; i++)
        {
            if (customers[i] == null) continue;
            if (i >= queuePositions.Count || queuePositions[i] == null) continue;

            bool isFront = (i == 0);
            customers[i].GoToQueuePosition(queuePositions[i].position, isFront);
        }
    }

    void UpdateFrontCustomer()
    {
        if (customers.Count > 0 && customers[0] != null)
        {
            if (customers[0].state != CustomerState.WalkingToExit &&
                customers[0].state != CustomerState.Done)
            {
                customers[0].SetBeingServed();
            }
        }
    }

    int GetPizzaPrice(PizzaType type) => type switch
    {
        PizzaType.Marinara => 8,
        PizzaType.Margherita => 10,
        PizzaType.Pepperoni => 14,
        PizzaType.Funghi => 14,
        PizzaType.PepperoniMushroom => 20,
        PizzaType.Vegetariana => 22,
        PizzaType.Seafood => 28,
        _ => 0
    };

    public void ApplySpawnBoost(float multiplier)
    {
        spawnBoostMultiplier = Mathf.Max(1f, multiplier);
    }

    CustomerOrder GenerateRandomOrder()
    {
        var order = new CustomerOrder();
        int types = Random.Range(minTypes, maxTypes + 1);

        var pool = new List<PizzaType>
        {
            PizzaType.Margherita,
            PizzaType.Pepperoni,
            PizzaType.Funghi,
            PizzaType.Vegetariana,
            PizzaType.PepperoniMushroom,
            PizzaType.Seafood,
            PizzaType.Marinara
        };

        for (int i = 0; i < types && pool.Count > 0; i++)
        {
            int idx = Random.Range(0, pool.Count);
            PizzaType t = pool[idx];
            pool.RemoveAt(idx);

            order.items.Add(new OrderLine
            {
                pizzaType = t,
                quantity = Random.Range(minQtyPerType, maxQtyPerType + 1)
            });
        }

        return order;
    }
}