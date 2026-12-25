using Photon.Pun;
using UnityEngine;

public class PlayerPicks : MonoBehaviour
{
    public Camera playerCamera;
    public Transform handPoint;
    [Header("Interaction")]
    public float interactDistance = 1f;   // فاصله‌ی واقعی برداشتن/گذاشتن
    public float uiDistance = 3f;
    public GameObject interactPanel;
    public PhotonView pv;
    public LayerMask interactMask;
    [Header("Audio")]
    public AudioClip clip_Item;
    AudioSource audio;

    GameObject holdingItem;

    private void Start()
    {
        audio = GetComponent<AudioSource>();
    }

    void PlayItemSound()
    {
        if (audio != null && clip_Item != null)
            audio.PlayOneShot(clip_Item);
    }

    void Update()
    {
        if (pv != null && !pv.IsMine) return;

        CheckUI();
        if (Input.GetKeyDown(KeyCode.E))
            Interact();
    }

    void CheckUI()
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, uiDistance, interactMask))
            interactPanel.SetActive(true);
        else
            interactPanel.SetActive(holdingItem != null);
    }


    void PlaceInCarton(PizzaCarton carton)
    {
        CookableItem cookable = holdingItem.GetComponent<CookableItem>();
        if (cookable == null)
        {
            Debug.Log("Only CookableItem can go in carton");
            return;
        }

        if (!carton.CanReceive(cookable)) return;
       
    
        carton.ReceivePizza(cookable);
        for (int i = 0; i < cookable.transform.childCount - 1; i++)
        {
            cookable.gameObject.transform.GetChild(i).gameObject.SetActive(false);
        }
        PlayItemSound(); 
      
    }

    void ServePizzaToCustomer(Customer customer)
    {
        // فقط مشتری اول صف قبول می‌کنه
        CookableItem cookable = holdingItem.GetComponent<CookableItem>();
        if (cookable == null) return;

        if (cookable.CurrentState != PizzaState.Cooked)
        {
            Debug.Log("Pizza is not cooked");
            return;
        }

        if (!cookable.IdentifiedType.HasValue)
        {
            Debug.Log("Pizza is SHEET or not packaged");
            return;
        }

        PizzaType type = cookable.IdentifiedType.Value;

        if (CustomerQueue.Instance == null) return;

        if (!CustomerQueue.Instance.ServeFrontCustomer(type))
            return;

        Destroy(holdingItem);
        holdingItem = null;
        PlayItemSound();

        if (DebtManager.Instance != null)
            DebtManager.Instance.OnPizzaSold(type);

        if (CustomerOrderPanel.Instance != null)
            CustomerOrderPanel.Instance.RefreshIfShowing(CustomerQueue.Instance.FrontCustomer);
    }

    void TakePizzaFromTray(PizzaTray tray)
    {
        GameObject dough = TakeDough(tray);
        if (dough == null) return;
        
        holdingItem = dough;
     //   Vector3 worldScale = holdingItem.transform.lossyScale;
        holdingItem.transform.SetParent(handPoint);
      //  holdingItem.transform.localScale = new Vector3(worldScale.x / handPoint.lossyScale.x, worldScale.y / handPoint.lossyScale.y, worldScale.z / handPoint.lossyScale.z);
        holdingItem.transform.localPosition = Vector3.zero;
        holdingItem.transform.localRotation = Quaternion.identity;

        var col = holdingItem.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        var rb = holdingItem.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        PlayItemSound(); // 🔊 برداشتن خمیر از سینی
    }

    public GameObject TakeDough(PizzaTray tray)
    {
        if (!tray.HasDough) return null;
        GameObject dough = tray.putPoint.GetChild(0).gameObject;
        dough.transform.SetParent(null);
        return dough;
    }

    void Interact()
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactMask))
        {
            // ---- دست خالی ----
            if (holdingItem == null)
            {
                Oven oven = hit.collider.GetComponentInParent<Oven>();
                if (oven != null && oven.HasPizza) { TakeFromOven(oven); return; }

                PizzaTray tray = hit.collider.GetComponentInParent<PizzaTray>();
                if (tray != null && tray.HasDough) { TakePizzaFromTray(tray); return; }

                IngredientMachine machine = hit.collider.GetComponent<IngredientMachine>();
                if (machine != null) { TakeNewItem(machine.itemPrefab); return; }

                AllItem groundItem = hit.collider.GetComponent<AllItem>();
                if (groundItem != null) { PickGroundItem(groundItem.gameObject); return; }
            }
            // ---- دست پر ----
            else
            {
                Customer customer = hit.collider.GetComponentInParent<Customer>();
                if (customer != null) { ServePizzaToCustomer(customer); return; }

                Oven oven = hit.collider.GetComponentInParent<Oven>();
                if (oven != null) { PlaceInOven(oven); return; }

                PizzaCarton carton = hit.collider.GetComponentInParent<PizzaCarton>();
                if (carton != null && !carton.HasPizza) { PlaceInCarton(carton); return; }

                PizzaTray tray = hit.collider.GetComponentInParent<PizzaTray>();
                if (tray != null) { PlaceOnTray(tray); return; }
            }
        }

        if (holdingItem != null) DropItem();
    }

    void PlaceInOven(Oven oven)
    {
        CookableItem cookable = holdingItem.GetComponentInChildren<CookableItem>();
        if (cookable == null)
        {
            Debug.Log("این آیتم قابل پختن نیست");
            return;
        }

        if (!oven.CanAccept(cookable))
        {
            Debug.Log("تنور پره");
            return;
        }

        oven.PlacePizza(cookable);
        holdingItem = null;

        PlayItemSound(); // 🔊 گذاشتن توی تنور
    }

    void TakeFromOven(Oven oven)
    {
        CookableItem pizza = oven.TakePizza();
        if (pizza == null) return;

        PickGroundItem(pizza.gameObject); // صدای برداشتن داخل PickGroundItem پخش می‌شه

        string stateStr = pizza.CurrentState switch
        {
            PizzaState.Raw => "خام",
            PizzaState.Cooked => "پخته",
            PizzaState.Burnt => "سوخته",
            _ => "?"
        };
        Debug.Log("پیتزا از تنور درآمد: " + stateStr);
    }

    void TakeNewItem(GameObject prefab)
    {
      
        holdingItem = Instantiate(prefab, handPoint.position, handPoint.rotation);
        Vector3 worldScale = holdingItem.transform.lossyScale;
        holdingItem.transform.SetParent(handPoint);
      
        holdingItem.transform.localScale = new Vector3(worldScale.x / handPoint.lossyScale.x, worldScale.y / handPoint.lossyScale.y, worldScale.z / handPoint.lossyScale.z);
        Rigidbody rb = holdingItem.GetComponent<Rigidbody>();
        if (rb != null) { rb.isKinematic = true; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }

        Collider col = holdingItem.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        PlayItemSound(); // 🔊 برداشتن آیتم از ماشین
    }

    void PickGroundItem(GameObject obj)
    {
        holdingItem = obj;
     //   Vector3 worldScale = obj.transform.lossyScale;
        holdingItem.transform.SetParent(handPoint);
        holdingItem.transform.localPosition = Vector3.zero;
        holdingItem.transform.localRotation = Quaternion.identity;
    //   obj.transform.localScale = new Vector3(worldScale.x / handPoint.lossyScale.x, worldScale.y / handPoint.lossyScale.y, worldScale.z / handPoint.lossyScale.z);
        foreach (var rb in holdingItem.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        foreach (var col in holdingItem.GetComponentsInChildren<Collider>(true))
        {
            col.enabled = false;
        }

        PlayItemSound(); // 🔊 برداشتن از زمین یا تنور
    }

    void PlaceOnTray(PizzaTray tray)
    {
        AllItem item = holdingItem.GetComponent<AllItem>();
        if (item == null) return;

        // ---- حالت ۱: سینی خالیه → فقط خمیر ----
        if (!tray.HasDough)
        {
            if (item.ingredientType != IngredientType.Dough)
            {
                Debug.Log("اول باید خمیر روی سینی گذاشته شود");
                return;
            }
            if (item.gameObject.name != "Pitza(Clone)" && item.gameObject.name != "PitzaRaw") return;
        //    Vector3 worldScale = holdingItem.transform.lossyScale;
            holdingItem.transform.SetParent(tray.putPoint);
      //      holdingItem.transform.localScale = new Vector3(worldScale.x / handPoint.lossyScale.x, worldScale.y / handPoint.lossyScale.y, worldScale.z / handPoint.lossyScale.z);
            holdingItem.transform.position = tray.putPoint.position;
            holdingItem.transform.rotation = tray.putPoint.rotation;

            Collider col = holdingItem.GetComponent<Collider>();
            if (col != null) col.enabled = true;

            Rigidbody rb = holdingItem.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;

            holdingItem = null;
            PlayItemSound(); // 🔊 گذاشتن خمیر روی سینی
            return;
        }

        // ---- حالت ۲: خمیر از قبل هست ----
        if (item.ingredientType == IngredientType.Dough)
        {
            Debug.Log("خمیر قبلاً روی سینی قرار گرفته");
            return;
        }

        if (!tray.CanPlace(item))
        {
            Debug.Log("این ماده قبلاً روی پیتزا قرار گرفته");
            return;
        }

        Transform visual = tray.Dough.transform.Find(item.ingredientType.ToString());
        visual.gameObject.SetActive(true);

        Destroy(holdingItem);
        holdingItem = null;
        PlayItemSound(); // 🔊 اضافه کردن تاپینگ روی پیتزا
    }

    void DropItem()
    {
        if (holdingItem == null) return;

        holdingItem.transform.SetParent(null);
        holdingItem.transform.position =
            playerCamera.transform.position +
            playerCamera.transform.forward * 1.2f;

        foreach (var rb in holdingItem.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        foreach (var col in holdingItem.GetComponentsInChildren<Collider>(true))
        {
            col.enabled = true;
        }

        holdingItem = null;
        PlayItemSound(); // 🔊 انداختن آیتم
    }
}