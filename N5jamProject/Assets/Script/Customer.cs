using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public enum CustomerState
{
    WalkingToQueue,
    WaitingInQueue,
    BeingServed,
    WalkingToExit,
    Done
}

public class Customer : MonoBehaviour
{
    public int customerId;
    public CustomerOrder order = new CustomerOrder();
    public TMP_Text orderText;
    public CustomerState state = CustomerState.WalkingToQueue;

    [Header("Movement")]
    public float moveSpeed = 2f;
    public float rotationSpeed = 8f;

    Vector3 targetPosition;
    bool hasTarget;

    Dictionary<PizzaType, int> remaining = new Dictionary<PizzaType, int>();

    void Update()
    {
        if (!hasTarget) return;

        Vector3 dir = targetPosition - transform.position;
        dir.y = 0;

        if (dir.sqrMagnitude > 0.01f)
        {
            transform.position += dir.normalized * moveSpeed * Time.deltaTime;

            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion look = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, rotationSpeed * Time.deltaTime);
            }
        }
        else
        {
            hasTarget = false;

            if (state == CustomerState.WalkingToExit)
            {
                state = CustomerState.Done;
                Destroy(gameObject);
            }
            else if (state == CustomerState.WalkingToQueue)
            {
                state = CustomerState.WaitingInQueue;
            }
        }
    }

    public void Initialize(int id, CustomerOrder newOrder, Vector3 spawnPos, Vector3 firstTarget)
    {
        customerId = id;
        order = newOrder;
        transform.position = spawnPos;

        if (orderText == null)
            orderText = GetComponentInChildren<TMP_Text>();

        remaining.Clear();
        foreach (var line in order.items)
            remaining[line.pizzaType] = line.quantity;

        RefreshUI();

        state = CustomerState.WalkingToQueue;
        WalkTo(firstTarget);
    }

    void WalkTo(Vector3 pos)
    {
        targetPosition = pos;
        hasTarget = true;
    }

    public void GoToQueuePosition(Vector3 pos)
    {
        if (state == CustomerState.WalkingToExit || state == CustomerState.Done) return;

        if (Vector3.Distance(transform.position, pos) > 0.1f)
        {
            state = CustomerState.WalkingToQueue;
            WalkTo(pos);
        }
        else
        {
            state = CustomerState.WaitingInQueue;
            hasTarget = false;
        }
    }

    public void SetBeingServed()
    {
        if (state == CustomerState.WalkingToExit || state == CustomerState.Done) return;
        state = CustomerState.BeingServed;
        RefreshUI();
    }

    // ✅ این همون متد Leave هست
    public void Leave(Vector3 exitPos)
    {
        Debug.Log($"Leave called for #{customerId}, exitPos = {exitPos}");
        state = CustomerState.WalkingToExit;
        WalkTo(exitPos);
        if (orderText != null) orderText.gameObject.SetActive(false);
    }

    public bool NeedsPizza(PizzaType type)
        => remaining.TryGetValue(type, out int left) && left > 0;

    public void AcceptPizza(PizzaType type)
    {
        if (!NeedsPizza(type)) return;
        remaining[type]--;
        RefreshUI();
    }

    public bool IsOrderComplete()
    {
        foreach (var kv in remaining)
            if (kv.Value > 0) return false;
        return true;
    }

    public string GetRemainingOrderText()
    {
        var sb = new StringBuilder();
        foreach (var kv in remaining)
            if (kv.Value > 0)
                sb.AppendLine($"{kv.Key} x{kv.Value}");
        return sb.ToString();
    }

    void RefreshUI()
    {
        if (orderText == null) return;

        var sb = new StringBuilder();
        sb.AppendLine($"#{customerId}");
        foreach (var kv in remaining)
            if (kv.Value > 0)
                sb.AppendLine($"{kv.Key} x{kv.Value}");

        orderText.text = sb.ToString();
    }
}