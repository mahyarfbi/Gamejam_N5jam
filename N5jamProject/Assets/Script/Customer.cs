using Photon.Pun;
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
    [Header("Audio")]
    private List<Vector3> pendingExitPath = new List<Vector3>();
    public AudioSource audioSource;
    public AudioClip orderCompleteClip;
    public int customerId;
    public CustomerOrder order = new CustomerOrder();
    public TMP_Text orderText;
    public CustomerState state = CustomerState.WalkingToQueue;
    public bool isLeaving = false;
    public bool reviewGiven = false;
    [Header("Movement")]
    public float moveSpeed = 2f;
    public float rotationSpeed = 12f;
    public bool timerStarted = false;

    [Header("Visual Rotation Fix")]
    public Transform visualRoot;
    public Vector3 visualForwardFixEuler = Vector3.zero;

    [Header("Animation")]
    public Animator animator;
    public float greetingDuration = 1.2f;

    [Header("Review System")]
    public float spawnTime;
    public int starPenalty = 0;
    public int moneyEarned = 0;
    public bool isFrontCustomer = false;
    public PhotonView photonView;
    List<Vector3> waypoints = new List<Vector3>();
    int currentWaypointIndex = 0;
    Vector3 pendingExitPos;

    // 🆕 کالبک لحظه‌ای که Greeting تموم شد و راه افتاد سمت خروج
    System.Action onStartWalkingOut;

    bool hasTarget => currentWaypointIndex < waypoints.Count;

    Dictionary<PizzaType, int> remaining = new Dictionary<PizzaType, int>();
    public int GetRemainingCount(PizzaType type)
    => remaining.TryGetValue(type, out int left) ? left : 0;
   void Awake()
{
    if (photonView == null) photonView = GetComponent<PhotonView>();
    if (animator == null) animator = GetComponentInChildren<Animator>();
    if (visualRoot != null)
        visualRoot.localRotation = Quaternion.Euler(visualForwardFixEuler);
}
    void PlayOrderCompleteSound()
    {
        if (audioSource != null && orderCompleteClip != null)
            audioSource.PlayOneShot(orderCompleteClip);
    }
    void Update()
    {
        if (hasTarget)
        {
            Vector3 targetPos = waypoints[currentWaypointIndex];

            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;

            if (dir.sqrMagnitude > 0.01f)
            {
                transform.position += dir.normalized * moveSpeed * Time.deltaTime;

                // هم‌سطح‌کردن Y با مقصد
                float newY = Mathf.MoveTowards(transform.position.y, targetPos.y, moveSpeed * Time.deltaTime);
                transform.position = new Vector3(transform.position.x, newY, transform.position.z);

                Quaternion targetRot = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }
            else
            {
                // رسیدن دقیق به Y مقصد
                transform.position = new Vector3(transform.position.x, targetPos.y, transform.position.z);

                currentWaypointIndex++;

                if (!hasTarget)
                {
                    if (state == CustomerState.WalkingToExit)
                    {
                        state = CustomerState.Done;
                        Destroy(gameObject);
                        return;
                    }
                    else if (state == CustomerState.WalkingToQueue)
                    {
                        state = isFrontCustomer ? CustomerState.BeingServed : CustomerState.WaitingInQueue;
                        SetWalkingAnim(false);
                    }
                }
            }
        }

        // شروع تایمر انتظار وقتی به Point 1 رسید
        if (state == CustomerState.BeingServed && !timerStarted)
        {
            timerStarted = true;
            spawnTime = Time.time;
            Debug.Log($"[Customer #{customerId}] Reached POINT 1 → wait timer started");
        }
    }

    public void CompleteOneRemainingItem()
    {
        foreach (var kv in remaining)
        {
            if (kv.Value > 0)
            {
                remaining[kv.Key]--;
                RefreshUI();
                return;
            }
        }
    }

    public int CalculateBaseStarsByTime(float timeTaken)
    {
        if (timeTaken > 120f) return 0;
        if (timeTaken <= 20f) return 5;
        if (timeTaken <= 30f) return 4;
        if (timeTaken <= 40f) return 3;
        if (timeTaken <= 60f) return 2;
        return 1;
    }

    public void Initialize(int id, CustomerOrder newOrder, Vector3 spawnPos, List<Vector3> path, bool front)
    {
        timerStarted = false;
        spawnTime = 0f;
        starPenalty = 0;
        moneyEarned = 0;
        isLeaving = false;  
        reviewGiven = false;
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

        timerStarted = false;
        spawnTime = 0f;
        starPenalty = 0;
        moneyEarned = 0;
        onStartWalkingOut = null;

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

    // 🆕 اضافه شدن کالبک اختیاری
    public void Leave(List<Vector3> exitPath, System.Action onWalkingOut = null, bool playCompleteSound = true)
    {
        if (isLeaving) return;
        isLeaving = true;

        if (playCompleteSound)
            PlayOrderCompleteSound();

        isFrontCustomer = false;
        SetWalkingAnim(false);
        SetHappyWalkAnim(false);

        waypoints.Clear();
        currentWaypointIndex = 0;

        pendingExitPath.Clear();
        if (exitPath != null && exitPath.Count > 0)
            pendingExitPath.AddRange(exitPath);
        else
            pendingExitPath.Add(transform.position + Vector3.forward * 5f);

        onStartWalkingOut = onWalkingOut;

        if (animator != null)
            animator.SetTrigger("Greeting");

        StartCoroutine(GreetingThenExit());
    }

    // نسخه‌ی قبلی برای سازگاری (اگر جایی تک‌نقطه‌ای صدا زده شد)
    public void Leave(Vector3 exitPos, System.Action onWalkingOut = null, bool playCompleteSound = true)
    {
        Leave(new List<Vector3> { exitPos }, onWalkingOut, playCompleteSound);
    }

    System.Collections.IEnumerator GreetingThenExit()
    {
        yield return new WaitForSeconds(0.1f);

        if (animator != null)
        {
            while (true)
            {
                AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
                if (stateInfo.IsName("Greeting"))
                {
                    if (stateInfo.normalizedTime >= 1f && !animator.IsInTransition(0))
                        break;
                }
                else if (!animator.IsInTransition(0))
                {
                    break;
                }
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(greetingDuration);
        }

        // شروع راه رفتن به سمت خروج
        state = CustomerState.WalkingToExit;

        if (orderText != null)
            orderText.gameObject.SetActive(false);

        FollowPath(pendingExitPath);

        // انیمیشن راه رفتن پخش بشه (نه بدون انیمیشن)
        SetHappyWalkAnim(false);
        SetWalkingAnim(true);

        // 🆕 به صف خبر بده که مشتری داره راه می‌افته تا بعدی جلو بیاد
        var cb = onStartWalkingOut;
        onStartWalkingOut = null;
        cb?.Invoke();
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