using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

public class CustomerQueue : MonoBehaviourPunCallbacks
{
    public static CustomerQueue Instance { get; private set; }

    public GameObject customerPrefab;
    public Transform spawnPoint;
    public Transform exitPoint;
    public List<Transform> queuePositions = new List<Transform>();

    public int maxQueueSize = 5;
    public float spawnInterval = 6f;

    List<Customer> customers = new List<Customer>();
    int nextCustomerId = 1;
    float spawnTimer;

    void Awake() { Instance = this; }

    void Start() { spawnTimer = 1f; }

    void Update()
    {
        // 🆕 فقط Master Client مشتری تولید کنه
        if (!PhotonNetwork.IsMasterClient) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f && customers.Count < maxQueueSize && customers.Count < queuePositions.Count)
        {
            SpawnCustomer();
            spawnTimer = spawnInterval;
        }
    }

    void SpawnCustomer()
    {
        if (customerPrefab == null || queuePositions.Count == 0) return;

        int slot = customers.Count;
        CustomerOrder order = GenerateRandomOrder();

        // 🆕 سفارش رو به همه بفرست (سریالایزش کن)
        string orderJson = JsonUtility.ToJson(order);
        photonView.RPC(nameof(RPC_SpawnCustomer), RpcTarget.All, nextCustomerId++, orderJson);
    }

    [PunRPC]
    void RPC_SpawnCustomer(int id, string orderJson)
    {
        CustomerOrder order = JsonUtility.FromJson<CustomerOrder>(orderJson);

        Vector3 spawnPos = spawnPoint != null ? spawnPoint.position : queuePositions[0].position;

        GameObject go = Instantiate(customerPrefab, spawnPos, Quaternion.identity);
        Customer c = go.GetComponent<Customer>();
        if (c == null) { Destroy(go); return; }

        int slot = customers.Count;
        c.Initialize(id, order, spawnPos, queuePositions[slot].position);
        customers.Add(c);

        if (PhotonNetwork.IsMasterClient)
            UpdateFrontCustomer();
    }

    public void ServeCustomer(Customer c)
    {
        if (c == null) return;
        if (!customers.Contains(c)) return;

        customers.Remove(c);
        Vector3 exitPos = exitPoint != null ? exitPoint.position : transform.position + Vector3.forward * 5f;
        c.Leave(exitPos);

        RepositionQueue();
        if (PhotonNetwork.IsMasterClient)
            UpdateFrontCustomer();
    }

    void RepositionQueue()
    {
        for (int i = 0; i < customers.Count; i++)
            if (i < queuePositions.Count)
                customers[i].GoToQueuePosition(queuePositions[i].position);
    }

    void UpdateFrontCustomer()
    {
        if (customers.Count > 0)
            customers[0].SetBeingServed();
    }

    CustomerOrder GenerateRandomOrder()
    {
        var order = new CustomerOrder();
        int types = Random.Range(1, 3);
        var pool = new List<PizzaType> { PizzaType.Margherita, PizzaType.Pepperoni/*, PizzaType.MeatLovers*/ };
        for (int i = 0; i < types && pool.Count > 0; i++)
        {
            int idx = Random.Range(0, pool.Count);
            PizzaType t = pool[idx];
            pool.RemoveAt(idx);
            order.items.Add(new OrderLine { pizzaType = t, quantity = Random.Range(1, 3) });
        }
        return order;
    }
}