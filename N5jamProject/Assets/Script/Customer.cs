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
    public float rotationSpeed = 12f;

    [Header("Visual Rotation Fix")]
    public Transform visualRoot;                 // مدل کاراکتر (فرزند)
    public Vector3 visualForwardFixEuler = Vector3.zero; // 0/90/180/-90 تست کن

    [Header("Animation")]
    public Animator animator;
    public float greetingDuration = 1.2f;

    List<Vector3> waypoints = new List<Vector3>();
    int currentWaypointIndex = 0;
    bool isFrontCustomer = false;
    Vector3 pendingExitPos;

    bool hasTarget => currentWaypointIndex < waypoints.Count;

    Dictionary<PizzaType, int> remaining = new Dictionary<PizzaType, int>();

    void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (visualRoot != null)
            visualRoot.localRotation = Quaternion.Euler(visualForwardFixEuler);
    }

    void Update()
    {
        if (!hasTarget) return;

        Vector3 targetPos = waypoints[currentWaypointIndex];
        Vector3 dir = targetPos - transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude > 0.01f)
        {
            // حرکت
            transform.position += dir.normalized * moveSpeed * Time.deltaTime;

            // چرخش دقیق رو به مسیر (بدون آفست!)
            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }
        else
        {
            // رسید به این پوینت
            currentWaypointIndex++;

            if (!hasTarget)
            {
                if (state == CustomerState.WalkingToExit)
                {
                    state = CustomerState.Done;
                    Destroy(gameObject);
                }
                else if (state == CustomerState.WalkingToQueue)
                {
                    state = isFrontCustomer ? CustomerState.BeingServed : CustomerState.WaitingInQueue;
                    SetWalkingAnim(false);
                }
            }
        }
    }

    public void Initialize(int id, CustomerOrder newOrder, Vector3 spawnPos, List<Vector3> path, bool front)
    {
        customerId = id;
        order = newOrder;
        transform.position = spawnPos;
        isFrontCustomer = front;

        if (orderText == null)
            orderText = GetComponentInChildren<TMP_Text>();

        remaining.Clear();
        foreach (var line in order.items)
            remaining[line.pizzaType] = line.quantity;

        RefreshUI();

        state = CustomerState.WalkingToQueue;
        FollowPath(path);
    }

    public void FollowPath(List<Vector3> path)
    {
        waypoints.Clear();
        currentWaypointIndex = 0;

        if (path != null)
            waypoints.AddRange(path);

        if (hasTarget)
        {
            SetWalkingAnim(true);
            SetHappyWalkAnim(false);

            Vector3 firstDir = waypoints[0] - transform.position;
            firstDir.y = 0f;
            if (firstDir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(firstDir);
        }
    }

    public void GoToQueuePosition(Vector3 pos, bool front)
    {
        if (state == CustomerState.WalkingToExit || state == CustomerState.Done) return;

        isFrontCustomer = front;

        if (Vector3.Distance(transform.position, pos) > 0.1f)
        {
            state = CustomerState.WalkingToQueue;
            FollowPath(new List<Vector3> { pos });
        }
        else
        {
            state = isFrontCustomer ? CustomerState.BeingServed : CustomerState.WaitingInQueue;
            waypoints.Clear();
            currentWaypointIndex = 0;
            SetWalkingAnim(false);
        }
    }

    public void SetBeingServed()
    {
        if (state == CustomerState.WalkingToExit || state == CustomerState.Done) return;

        isFrontCustomer = true;

        if (!hasTarget)
        {
            state = CustomerState.BeingServed;
            SetWalkingAnim(false);
            RefreshUI();
        }
    }

    public void Leave(Vector3 exitPos)
    {
        isFrontCustomer = false;
        SetWalkingAnim(false);
        SetHappyWalkAnim(false);

        waypoints.Clear();
        currentWaypointIndex = 0;

        pendingExitPos = exitPos;

        if (animator != null)
            animator.SetTrigger("Greeting");

        StartCoroutine(GreetingThenExit());
    }
    System.Collections.IEnumerator GreetingThenExit()
    {
        // صبر کن تا Greeting وارد بشه و تموم بشه
        yield return new WaitForSeconds(0.1f); // یک فریم برای تریگر

        if (animator != null)
        {
            while (true)
            {
                AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
                if (stateInfo.IsName("Greeting"))
                {
                    // اگر نرمالایز تایم >= 1 شد یعنی تموم شده
                    if (stateInfo.normalizedTime >= 1f && !animator.IsInTransition(0))
                        break;
                }
                else if (!animator.IsInTransition(0))
                {
                    // اگر از Greeting خارج شد، یعنی تموم شده
                    break;
                }
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(greetingDuration);
        }

        // حالا راه بیفت
        state = CustomerState.WalkingToExit;
        SetHappyWalkAnim(true);
        SetWalkingAnim(false);

        if (orderText != null)
            orderText.gameObject.SetActive(false);

        FollowPath(new List<Vector3> { pendingExitPos });
    }

    void StartHappyExit()
    {
        state = CustomerState.WalkingToExit;
        SetHappyWalkAnim(true);
        SetWalkingAnim(false);

        if (orderText != null)
            orderText.gameObject.SetActive(false);

        FollowPath(new List<Vector3> { pendingExitPos });
    }

    void SetWalkingAnim(bool value)
    {
        if (animator != null) animator.SetBool("Walking", value);
    }

    void SetHappyWalkAnim(bool value)
    {
        if (animator != null) animator.SetBool("HappyWalk", value);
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