using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class CustomerQueue : MonoBehaviour
{
    public static CustomerQueue Instance { get; private set; }

    [Header("Shop Ownership")]
    public int ownerActorNumber = 1;
    [Header("Cutscene")]
    public bool waitForCutscene = true;      // اگر true باشد، تا اتمام کات‌سین مشتری نمی‌آید
    public float postCutsceneDelay = 2f;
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

    [Header("Patience")]
    [Tooltip("حداکثر زمان انتظار مشتری در صف اول (ثانیه). بعد از این زمان با 0 ستاره می‌رود.")]
    public float maxWaitTime = 120f; // 2 دقیقه

    [Header("Order Generation")]
    [Range(1, 2)] public int minTypes = 1;
    [Range(1, 2)] public int maxTypes = 2;
    [Range(1, 2)] public int minQtyPerType = 1;
    [Range(1, 2)] public int maxQtyPerType = 2;
    [Header("Exit")]
    public List<Transform> exitWaypoints = new List<Transform>();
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
    List<Vector3> BuildExitPath()
    {
        List<Vector3> path = new List<Vector3>();

        if (exitWaypoints != null)
        {
            foreach (var wp in exitWaypoints)
            {
                if (wp != null)
                    path.Add(wp.position);
            }
        }

        if (exitPoint != null)
            path.Add(exitPoint.position);
        else if (path.Count == 0)
            path.Add(transform.position + Vector3.forward * 5f);

        return path;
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

        if (!waitForCutscene)
            spawnTimer = firstSpawnDelay;
        else
            spawnTimer = float.MaxValue; // فعلاً هیچ اسپاونی انجام نشود
    }
    public void BeginAfterCutscene()
    {
        if (!waitForCutscene) return;
        waitForCutscene = false;
        spawnTimer = postCutsceneDelay;
        Debug.Log($"[CustomerQueue] Cutscene finished. First customer in {postCutsceneDelay}s");
    }
    void Update()
    {
        if (waitForCutscene) return;
        if (!isMyShop) return;

        if (MatchManager.Instance != null && MatchManager.Instance.matchEnded)
            return;

        // 🆕 بررسی و پاکسازی مشتری اول (نابود شده یا Done)
        if (customers.Count > 0)
        {
            Customer first = customers[0];

            if (first == null || first.state == CustomerState.Done)
            {
                customers.RemoveAt(0);
                RepositionQueue();
                UpdateFrontCustomer();
            }
            else if (!first.isLeaving && first.state == CustomerState.BeingServed && first.timerStarted)
            {
                // 🆕 چک کردن اتمام صبر ۲ دقیقه‌ای
                float waited = Time.time - first.spawnTime;
                if (waited >= maxWaitTime)
                {
                    TimeoutCustomer(first);
                }
            }
        }

        // اسپاون مشتری جدید
        spawnTimer -= Time.deltaTime;
        int limit = Mathf.Min(maxQueueSize, queuePositions.Count);

        if (spawnTimer <= 0f && customers.Count < limit)
        {
            SpawnCustomer();

            float interval = spawnInterval / Mathf.Max(1f, spawnBoostMultiplier);
            spawnTimer = Mathf.Max(minSpawnInterval, interval);
        }
    }

    // 🆕 اخراج مشتری به خاطر صبر زیاد (0 ستاره، 0 پول)
    void TimeoutCustomer(Customer front)
    {
        if (front == null || front.reviewGiven || front.isLeaving) return;

        front.reviewGiven = true;

        if (EconomyManager.Instance != null)
            EconomyManager.Instance.AddCustomerReview(0, 0);

        if (CustomerReviewPopup.Instance != null)
            CustomerReviewPopup.Instance.ShowReview(0);

        Debug.Log($"[CustomerQueue] Customer #{front.customerId} TIMED OUT after {Time.time - front.spawnTime:F1}s -> 0 stars");

        Vector3 exitPos = exitPoint != null
            ? exitPoint.position
            : transform.position + Vector3.forward * 5f;

        List<Vector3> exitPath = BuildExitPath();

        Customer leavingCustomer = front;

        leavingCustomer.Leave(exitPath, () =>
        {
            if (leavingCustomer != null && customers.Contains(leavingCustomer))
            {
                customers.Remove(leavingCustomer);
                RepositionQueue();
                UpdateFrontCustomer();
            }
        }, false);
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

        if (front.isLeaving || front.reviewGiven ||
            front.state == CustomerState.WalkingToExit || front.state == CustomerState.Done)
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
            if (front.reviewGiven) return true;
            front.reviewGiven = true;

            float timeTaken = Time.time - front.spawnTime;
            int baseStars = front.CalculateBaseStarsByTime(timeTaken);
            int finalStars = Mathf.Clamp(baseStars - front.starPenalty, 0, 5);

            if (EconomyManager.Instance != null)
                EconomyManager.Instance.AddCustomerReview(finalStars, front.moneyEarned);

            if (CustomerReviewPopup.Instance != null)
                CustomerReviewPopup.Instance.ShowReview(finalStars);

            Vector3 exitPos = exitPoint != null
                ? exitPoint.position
                : transform.position + Vector3.forward * 5f;

            List<Vector3> exitPath = BuildExitPath();

            Customer leavingCustomer = front;

            leavingCustomer.Leave(exitPath, () =>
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
            if (!customers[0].isLeaving &&
                customers[0].state != CustomerState.WalkingToExit &&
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