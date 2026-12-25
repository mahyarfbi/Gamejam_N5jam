using UnityEngine;

public class Oven : MonoBehaviour
{
    public Transform putPoint;

    [Header("Timing")]
    public float cookTime = 5f;
    public float cookedWindow = 2f;

    [Header("Audio")]
    AudioSource audio;
    public AudioClip clip_DinAlarm;
    public AudioClip clip_OvenOn;

    float burntAfter => cookTime + cookedWindow;

    public bool HasPizza => currentPizza != null;
    public float Timer => timer;

    CookableItem currentPizza;
    float timer;
    bool isCooking;
    bool alarmPlayed; // 🆕 جلوگیری از پخش چندباره الارم

    private void Start()
    {
        audio = GetComponent<AudioSource>();
    }

    public bool CanAccept(CookableItem item)
        => !HasPizza && item != null;

    public void PlacePizza(CookableItem pizza)
    {
        if (!CanAccept(pizza)) return;

        currentPizza = pizza;
        timer = 0f;
        isCooking = true;
        alarmPlayed = false; // 🆕 ریست الارم برای پیتزای جدید
       
        pizza.transform.SetParent(putPoint);
        pizza.transform.localPosition = Vector3.zero;
        pizza.transform.localRotation = Quaternion.identity;

        var col = pizza.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        var rb = pizza.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        pizza.SetState(PizzaState.Raw);

        // 🆕 پخش صدای اتیش فر به صورت لوپ
        StartOvenSound();
    }

    public CookableItem TakePizza()
    {
        if (currentPizza == null) return null;

        CookableItem p = currentPizza;
        currentPizza = null;
        isCooking = false;

        // 🆕 خاموش کردن صدای اتیش
        StopOvenSound();

        // وضعیت نهایی بر اساس تایمر
        if (timer < cookTime)
            p.SetState(PizzaState.Raw);
        else if (timer < burntAfter)
            p.SetState(PizzaState.Cooked);
        else
            p.SetState(PizzaState.Burnt);

        p.transform.SetParent(null);
        p.gameObject.name = "Pitza" + p.CurrentState.ToString();

        var col = p.GetComponent<Collider>();
        if (col != null) col.enabled = true;

        var rb = p.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = false;

        return p;
    }

    void Update()
    {
        if (!isCooking || currentPizza == null) return;

        timer += Time.deltaTime;

        if (timer >= burntAfter)
        {
            if (currentPizza.CurrentState != PizzaState.Burnt)
                currentPizza.SetState(PizzaState.Burnt);
        }
        else if (timer >= cookTime && currentPizza.CurrentState == PizzaState.Raw)
        {
            currentPizza.SetState(PizzaState.Cooked);

            // 🆕 وقتی تازه پخته شد، الارم رو یک بار بزن
            if (!alarmPlayed)
            {
                alarmPlayed = true;
                PlayAlarmOnce();
            }
        }
    }

    // 🆕 شروع صدای ملایم اتیش (لوپ)
    void StartOvenSound()
    {
        if (audio == null || clip_OvenOn == null) return;

        audio.clip = clip_OvenOn;
        audio.loop = true;
        audio.Play();
    }

    // 🆕 قطع صدای اتیش
    void StopOvenSound()
    {
        if (audio == null) return;

        audio.loop = false;
        audio.Stop();
    }

    // 🆕 پخش یک‌باره صدای الارم
    void PlayAlarmOnce()
    {
        if (audio == null || clip_DinAlarm == null) return;

        audio.PlayOneShot(clip_DinAlarm);
    }
}