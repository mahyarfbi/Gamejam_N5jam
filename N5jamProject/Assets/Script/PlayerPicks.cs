
using Photon.Pun;
using System.Collections;
using UnityEngine;

public class PlayerPicks : MonoBehaviour
{
    public Camera playerCamera;
    public Transform handPoint;

    [Header("Interaction")]
    public float interactDistance = 1f;
    public float uiDistance = 3f;
    GameObject interactPanel;

    public PhotonView pv;
    public LayerMask interactMask;

    [Header("Audio")]
    public AudioClip clip_Item;
    AudioSource audio;

    PlayerHandVisual handVisual;
    GameObject holdingItem;
    [Header("UI Panels (Assign in Inspector)")]
    public GameObject gamePanel;
    public GameObject pitzaNotCookedPanel;
    public GameObject unpackingPanel;
    // 🆕 آنلاین هستیم یا آفلاین تست می‌کنیم
    bool IsOnline => PhotonNetwork.InRoom && PhotonNetwork.IsConnected;
  
    private void Start()
    {
      

        audio = GetComponent<AudioSource>();
        handVisual = GetComponent<PlayerHandVisual>();
        interactPanel = GameObject.Find("Item Interaction Panel");
        if (interactPanel == null)
            interactPanel = GameObject.Find("InteractionPanel");
        handVisual = GetComponent<PlayerHandVisual>();
        audio = GetComponent<AudioSource>();
        if (audio == null) audio = GetComponentInChildren<AudioSource>();
        if (audio == null) audio = gameObject.AddComponent<AudioSource>();

        audio.playOnAwake = false;
        audio.spatialBlend = 0f; // 2D تا از هر فاصله‌ای شنیده شود
        audio.volume = 1f;

        if (clip_Item == null)
            Debug.LogWarning("[PlayerPicks] clip_Item در Inspector ست نشده!");
    }

    void PlayItemSound()
    {
        if (audio == null)
        {
            audio = GetComponent<AudioSource>();
            if (audio == null) audio = gameObject.AddComponent<AudioSource>();
            audio.spatialBlend = 0f;
        }

        if (clip_Item != null)
            audio.PlayOneShot(clip_Item);
        else
            Debug.LogWarning("[PlayerPicks] PlayItemSound: clip_Item null است!");
    }

    string GetCleanPrefabName(GameObject obj)
    {
        if (obj == null) return "";
        return obj.name.Replace("(Clone)", "");
    }

    void Update()
    {
        void Update()
        {
            if (pv == null) pv = GetComponent<PhotonView>();
            if (pv != null && !pv.IsMine) return;

            if (PromotionUI.Instance != null && PromotionUI.Instance.IsOpen)
            {
                if (Input.GetKeyDown(KeyCode.E))
                    PromotionUI.Instance.Close();
                return;
            }

            CheckUI();
            if (Input.GetKeyDown(KeyCode.E))
                Interact();
        }
    }

    void CheckUI()
    {
        if (pv != null && !pv.IsMine) return;
        if (playerCamera == null) return;

        // 🆕 تلاش مجدد برای پیدا کردن پنل وقتی GameUI بعد از کات‌سین فعال شد
        if (interactPanel == null)
        {
            interactPanel = GameObject.Find("Item Interaction Panel");
            if (interactPanel == null)
                interactPanel = GameObject.Find("InteractionPanel");
            if (interactPanel == null)
                return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, uiDistance, interactMask))
            interactPanel.SetActive(true);
        else
            interactPanel.SetActive(holdingItem != null);
    }

    // 🆕 ساخت آیتم: آنلاین با Photon، آفلاین با Instantiate معمولی
    GameObject SpawnItem(GameObject prefab)
    {
        if (IsOnline)
            return PhotonNetwork.Instantiate(prefab.name, handPoint.position, handPoint.rotation);
        else
            return Instantiate(prefab, handPoint.position, handPoint.rotation);
    }

    // 🆕 نابودی آیتم با توجه به وضعیت
    void SafeDestroy(GameObject obj)
    {
        if (obj == null) return;

        if (IsOnline && obj.GetComponent<PhotonView>() != null)
            PhotonNetwork.Destroy(obj);
        else
            Destroy(obj);
    }

    // 🆕 انتقال مالکیت فقط آنلاین
    void SafeTakeOwnership(GameObject obj)
    {
        if (!IsOnline || obj == null) return;

        PhotonView itemPv = obj.GetComponent<PhotonView>();
        if (itemPv != null && !itemPv.IsMine)
            itemPv.TransferOwnership(PhotonNetwork.LocalPlayer);
    }

    // 🆕 نمایش آیتم در دست فقط آنلاین (آفلاین خودت می‌بینی نیازی به dummy نیست)
    void ShowHandVisual()
    {
        if (IsOnline && handVisual != null && holdingItem != null)
            handVisual.ShowItem(GetCleanPrefabName(holdingItem));
    }

    void ClearHandVisual()
    {
        if (IsOnline && handVisual != null)
            handVisual.ClearItem();
    }

    void ParentToHand(GameObject item)
    {
        item.transform.SetParent(handPoint, false);
        item.transform.localPosition = Vector3.zero;
        item.transform.localRotation = Quaternion.identity;
    }

    void DisablePhysicsAndColliders(GameObject item)
    {
        if (item == null) return;

        foreach (var rb in item.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        foreach (var col in item.GetComponentsInChildren<Collider>(true))
            col.enabled = false;
    }

    void EnablePhysicsAndColliders(GameObject item)
    {
        foreach (var rb in item.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        foreach (var col in item.GetComponentsInChildren<Collider>(true))
            col.enabled = true;
    }
  
    void PlaceInCarton(PizzaCarton carton)
    {
        CookableItem cookable = holdingItem.GetComponent<CookableItem>();
        if (cookable == null)
        {
            Debug.Log("Only CookableItem can go in carton");
            return;
        }

        if (!carton.CanReceive(cookable))
        {
            StartCoroutine(enum_Packing(pitzaNotCookedPanel));
            return;
        }

            carton.ReceivePizza(cookable);

        for (int i = 0; i < cookable.transform.childCount - 1; i++)
            cookable.gameObject.transform.GetChild(i).gameObject.SetActive(false);

        // 🆕 بسیار مهم: بعد از اضافه شدن کارتن، کالایدرها و فیزیک همه فرزندان را خاموش کن
        // تا Raycast دوربین به خود کارتنِ دست نخوره و به مشتری بخوره
        DisablePhysicsAndColliders(holdingItem);

        ShowHandVisual();
        PlayItemSound();
    }

    void ServePizzaToCustomer(Customer customer)
    {
        CookableItem cookable = holdingItem.GetComponent<CookableItem>();
        if (cookable == null) return;

        if (cookable.CurrentState != PizzaState.Cooked)
        {
            StartCoroutine(enum_Packing(pitzaNotCookedPanel));
            Debug.Log("Pizza is not cooked");
            return;
        }

        if (!cookable.IdentifiedType.HasValue)
        {
            StartCoroutine(enum_Packing(unpackingPanel));
            return;
        }
    
        PizzaType type = cookable.IdentifiedType.Value;

        if (CustomerQueue.Instance == null) return;
        if (CustomerQueue.Instance.FrontCustomer == null) return;

        CustomerQueue.Instance.ServeFrontCustomer(type);

        ClearHandVisual();

        GameObject toDestroy = holdingItem;
        holdingItem = null;
        SafeDestroy(toDestroy);

        PlayItemSound();

        if (CustomerOrderPanel.Instance != null)
            CustomerOrderPanel.Instance.RefreshIfShowing(CustomerQueue.Instance.FrontCustomer);
    }
    public IEnumerator enum_Packing(GameObject ga)
    {
        ga.SetActive(true);
        yield return new WaitForSeconds(2);
        ga.SetActive(false);
    }
    void TakePizzaFromTray(PizzaTray tray)
    {
        GameObject dough = TakeDough(tray);
        if (dough == null) return;

        holdingItem = dough;
        SafeTakeOwnership(holdingItem);

        ParentToHand(holdingItem);
        DisablePhysicsAndColliders(holdingItem);

        ShowHandVisual();
        PlayItemSound();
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

                IngredientMachine machine = hit.collider.GetComponentInParent<IngredientMachine>();
                if (machine != null) { TakeNewItem(machine.itemPrefab); return; }

                // 🆕 اول ببین کارتن روی زمینه؟
                PizzaCarton cartonOnGround = hit.collider.GetComponentInParent<PizzaCarton>();
                if (cartonOnGround != null)
                {
                    // پیتزای داخل کارتن (والد کارتن) رو به دست بگیر
                    CookableItem cookableParent = cartonOnGround.GetComponentInParent<CookableItem>();

                    if (cookableParent != null)
                    {
                        PickGroundItem(cookableParent.gameObject);
                        return;
                    }
                    else
                    {
                        // اگر کارتن خالی بود (بدون پیتزا) خود کارتن رو بردار
                        PickGroundItem(cartonOnGround.gameObject);
                        return;
                    }
                }

                // در غیر این صورت AllItem معمولی (خمیر، تاپینگ، پیتزای بدون کارتن)
                AllItem groundItem = hit.collider.GetComponentInParent<AllItem>();
                if (groundItem != null) { PickGroundItem(groundItem.gameObject); return; }
            }
            // ---- دست پر ----
            else
            {
                // 🆕 بررسی سطل اشغال (باید داخل بلاک دست پر و داخل if Raycast باشه)
                TrashCan trash = hit.collider.GetComponentInParent<TrashCan>();
                if (trash != null)
                {
                    ThrowInTrash(trash);
                    return;
                }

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
    void ThrowInTrash(TrashCan trash)
    {
        if (holdingItem == null) return;

        ClearHandVisual();

        GameObject toDestroy = holdingItem;
        holdingItem = null;

        SafeDestroy(toDestroy);
        PlayItemSound();

        Debug.Log("[PlayerPicks] Item thrown in trash.");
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

        ClearHandVisual();
        oven.PlacePizza(cookable);
        holdingItem = null;

        PlayItemSound();
    }

    void TakeFromOven(Oven oven)
    {
        CookableItem pizza = oven.TakePizza();
        if (pizza == null) return;

        PickGroundItem(pizza.gameObject);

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
        holdingItem = SpawnItem(prefab);

        SafeTakeOwnership(holdingItem);
        ParentToHand(holdingItem);
        DisablePhysicsAndColliders(holdingItem);

        ShowHandVisual();
        PlayItemSound();
    }

    void PickGroundItem(GameObject obj)
    {
        holdingItem = obj;

        SafeTakeOwnership(holdingItem);
        ParentToHand(holdingItem);
        DisablePhysicsAndColliders(holdingItem);

        ShowHandVisual();
        PlayItemSound();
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

            holdingItem.transform.SetParent(tray.putPoint);
            holdingItem.transform.position = tray.putPoint.position;
            holdingItem.transform.rotation = tray.putPoint.rotation;

            foreach (var col in holdingItem.GetComponentsInChildren<Collider>(true))
                col.enabled = true;

            foreach (var rb in holdingItem.GetComponentsInChildren<Rigidbody>(true))
                rb.isKinematic = true;

            ClearHandVisual();
            holdingItem = null;

            PlayItemSound();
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
        if (visual != null)
            visual.gameObject.SetActive(true);

        ClearHandVisual();

        GameObject toDestroy = holdingItem;
        holdingItem = null;
        SafeDestroy(toDestroy);

        PlayItemSound();
    }

    void DropItem()
    {
        if (holdingItem == null) return;

        ClearHandVisual();

        holdingItem.transform.SetParent(null);
        holdingItem.transform.position =
            playerCamera.transform.position +
            playerCamera.transform.forward * 1.2f;

        SafeTakeOwnership(holdingItem);
        EnablePhysicsAndColliders(holdingItem);

        holdingItem = null;
        PlayItemSound();
    }
}