using System.Collections.Generic;
using UnityEngine;

public class CustomerQueue : MonoBehaviour
{
    public static CustomerQueue Instance { get; private set; }

    [Header("Refs")]
    public GameObject[] customerPrefabs;   // 🆕 آرایه‌ی پریفب‌های مشتری
    public Transform spawnPoint;
    public Transform exitPoint;
    public List<Transform> queuePositions = new List<Transform>();
    [Header("Queue")]
    public int maxQueueSize = 5;
    public float spawnInterval = 6f;

    [Header("Order Generation")]
    [Range(1, 2)] public int minTypes = 1;
    [Range(1, 2)] public int maxTypes = 2;
    [Range(1, 2)] public int minQtyPerType = 1;
    [Range(1, 2)] public int maxQtyPerType = 2;

    List<Customer> customers = new List<Customer>();
    int nextCustomerId = 1;
    float spawnTimer;

    public Customer FrontCustomer => customers.Count > 0 ? customers[0] : null;

    void Awake() { Instance = this; }
    void Start() { spawnTimer = 1f; }

    void Update()
    {
        spawnTimer -= Time.deltaTime;
        int limit = Mathf.Min(maxQueueSize, queuePositions.Count);

        if (spawnTimer <= 0f && customers.Count < limit)
        {
            SpawnCustomer();
            spawnTimer = spawnInterval;
        }
    }

    void SpawnCustomer()
    {
        if (customerPrefabs == null || customerPrefabs.Length == 0 || queuePositions.Count == 0) return;

        int slot = customers.Count;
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

        // 🆕 انتخاب رندوم از آرایه
        GameObject prefab = customerPrefabs[Random.Range(0, customerPrefabs.Length)];

        GameObject go = Instantiate(prefab, spawnPos, Quaternion.identity);
        Customer c = go.GetComponent<Customer>();
        if (c == null) { Destroy(go); return; }

        c.Initialize(nextCustomerId++, order, spawnPos, path, slot == 0);
        customers.Add(c);
    }

    // 🆕 تحویل پیتزا به مشتری اول صف (بدون تداخل کالایدر)
    public bool ServeFrontCustomer(PizzaType type)
    {
        if (customers.Count == 0) return false;

        Customer front = customers[0];
        if (front == null) { customers.RemoveAt(0); return false; }

        if (!front.NeedsPizza(type))
        {
            Debug.Log($"Front Customer #{front.customerId} did not order {type}");
            return false;
        }

        front.AcceptPizza(type);
        Debug.Log($"SOLD: {type} to Front Customer #{front.customerId}");

        if (front.IsOrderComplete())
        {
            customers.RemoveAt(0);

            Vector3 exitPos = exitPoint != null
                ? exitPoint.position
                : transform.position + Vector3.forward * 5f;

            front.Leave(exitPos);
            RepositionQueue();
        }

        return true;
    }

    void RepositionQueue()
    {
        for (int i = 0; i < customers.Count; i++)
        {
            if (i >= queuePositions.Count || queuePositions[i] == null) continue;
            customers[i].GoToQueuePosition(queuePositions[i].position, i == 0);
        }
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