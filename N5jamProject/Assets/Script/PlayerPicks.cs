using Photon.Pun;
using UnityEngine;

public class PlayerPicks : MonoBehaviour
{
    public Camera playerCamera;
    public Transform handPoint;

    [Header("Interaction")]
    public float interactDistance = 1.5f;
    public float uiDistance = 3f;
    public LayerMask interactMask;
    public PhotonView pv;

    [Header("Audio")]
    public AudioClip clip_Item;
    AudioSource audio;

    GameObject interactPanel;
    PlayerHandVisual handVisual;
    GameObject holdingItem;

    bool IsOnline => PhotonNetwork.InRoom && PhotonNetwork.IsConnected;

    void Awake()
    {
        if (pv == null) pv = GetComponent<PhotonView>();
        if (handVisual == null) handVisual = GetComponent<PlayerHandVisual>();
        if (audio == null) audio = GetComponent<AudioSource>();
    }

    private void Start()
    {
        // fallback دوربین و دست
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>(true);
        if (playerCamera == null) playerCamera = Camera.main;

        if (handPoint == null)
        {
            Transform t = transform.Find("HandPoint");
            if (t == null)
            {
                foreach (Transform child in GetComponentsInChildren<Transform>(true))
                {
                    if (child.name.ToLower().Contains("hand"))
                    {
                        t = child;
                        break;
                    }
                }
            }
            if (t != null) handPoint = t;
        }

        if (audio == null)
        {
            audio = GetComponent<AudioSource>();
            if (audio == null) audio = GetComponentInChildren<AudioSource>();
        }

        FindInteractPanel();
        if (interactPanel != null) interactPanel.SetActive(false);
    }

    void FindInteractPanel()
    {
        if (interactPanel != null) return;

        interactPanel = GameObject.Find("Item Interaction Panel");
        if (interactPanel == null) interactPanel = GameObject.Find("InteractionPanel");

        if (interactPanel == null)
        {
            // جستجو حتی در آبجکت‌های غیرفعال تو صحنه
            GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var go in all)
            {
                if (go == null) continue;
                if (!go.scene.IsValid()) continue; // فقط آبجکت‌های صحنه نه پریفب
                if (go.name == "Item Interaction Panel" || go.name == "InteractionPanel")
                {
                    interactPanel = go;
                    break;
                }
            }
        }
    }

    void PlayItemSound()
    {
        if (audio == null) audio = GetComponent<AudioSource>();
        if (audio != null && clip_Item != null)
        {
            audio.spatialBlend = 0f;
            audio.PlayOneShot(clip_Item);
        }
    }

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

    void CheckUI()
    {
        if (pv != null && !pv.IsMine) return;

        if (interactPanel == null) FindInteractPanel();
        if (interactPanel == null) return;

        if (playerCamera == null)
        {
            interactPanel.SetActive(holdingItem != null);
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        bool hitSomething = Physics.Raycast(ray, out _, uiDistance, interactMask);

        interactPanel.SetActive(hitSomething || holdingItem != null);
    }

    void ParentToHand(GameObject item)
    {
        if (item == null) return;
        if (handPoint == null) handPoint = transform; // fallback تا کرش نکنه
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
        if (item == null) return;
        foreach (var rb in item.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        foreach (var col in item.GetComponentsInChildren<Collider>(true))
            col.enabled = true;
    }

    GameObject SpawnItem(GameObject prefab)
    {
        if (IsOnline)
            return PhotonNetwork.Instantiate(prefab.name, handPoint != null ? handPoint.position : transform.position,
                handPoint != null ? handPoint.rotation : transform.rotation);
        else
            return Instantiate(prefab, handPoint != null ? handPoint.position : transform.position,
                handPoint != null ? handPoint.rotation : transform.rotation);
    }

    void SafeDestroy(GameObject obj)
    {
        if (obj == null) return;
        if (IsOnline && obj.GetComponent<PhotonView>() != null)
            PhotonNetwork.Destroy(obj);
        else
            Destroy(obj);
    }

    void SafeTakeOwnership(GameObject obj)
    {
        if (!IsOnline || obj == null) return;
        PhotonView itemPv = obj.GetComponent<PhotonView>();
        if (itemPv != null && !itemPv.IsMine)
            itemPv.TransferOwnership(PhotonNetwork.LocalPlayer);
    }

    void ShowHandVisual()
    {
        if (IsOnline && handVisual != null && holdingItem != null)
            handVisual.ShowItem(holdingItem.name.Replace("(Clone)", ""));
    }

    void ClearHandVisual()
    {
        if (IsOnline && handVisual != null)
            handVisual.ClearItem();
    }

    void Interact()
    {
        if (playerCamera == null)
        {
            Debug.LogWarning("[PlayerPicks] playerCamera null است!");
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactMask))
        {
            if (holdingItem == null)
            {
                Oven oven = hit.collider.GetComponentInParent<Oven>();
                if (oven != null && oven.HasPizza) { TakeFromOven(oven); return; }

                PizzaTray tray = hit.collider.GetComponentInParent<PizzaTray>();
                if (tray != null && tray.HasDough) { TakePizzaFromTray(tray); return; }

                IngredientMachine machine = hit.collider.GetComponentInParent<IngredientMachine>();
                if (machine != null) { TakeNewItem(machine.itemPrefab); return; }

                // اول کارتن روی زمین
                PizzaCarton cartonOnGround = hit.collider.GetComponentInParent<PizzaCarton>();
                if (cartonOnGround != null)
                {
                    CookableItem cookableParent = cartonOnGround.GetComponentInParent<CookableItem>();
                    if (cookableParent != null)
                    {
                        PickGroundItem(cookableParent.gameObject);
                        return;
                    }
                    PickGroundItem(cartonOnGround.gameObject);
                    return;
                }

                AllItem groundItem = hit.collider.GetComponentInParent<AllItem>();
                if (groundItem != null) { PickGroundItem(groundItem.gameObject); return; }
            }
            else
            {
                TrashCan trash = hit.collider.GetComponentInParent<TrashCan>();
                if (trash != null) { ThrowInTrash(); return; }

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

    void ThrowInTrash()
    {
        if (holdingItem == null) return;
        ClearHandVisual();
        GameObject toDestroy = holdingItem;
        holdingItem = null;
        SafeDestroy(toDestroy);
        PlayItemSound();
    }

    void TakeNewItem(GameObject prefab)
    {
        if (prefab == null) return;
        holdingItem = SpawnItem(prefab);
        SafeTakeOwnership(holdingItem);
        ParentToHand(holdingItem);
        DisablePhysicsAndColliders(holdingItem);
        ShowHandVisual();
        PlayItemSound();
    }

    void PickGroundItem(GameObject obj)
    {
        if (obj == null) return;
        holdingItem = obj;
        SafeTakeOwnership(holdingItem);
        ParentToHand(holdingItem);
        DisablePhysicsAndColliders(holdingItem);
        ShowHandVisual();
        PlayItemSound();
    }

    void DropItem()
    {
        if (holdingItem == null) return;
        ClearHandVisual();
        holdingItem.transform.SetParent(null);
        if (playerCamera != null)
            holdingItem.transform.position = playerCamera.transform.position + playerCamera.transform.forward * 1.2f;
        SafeTakeOwnership(holdingItem);
        EnablePhysicsAndColliders(holdingItem);
        holdingItem = null;
        PlayItemSound();
    }

    void TakePizzaFromTray(PizzaTray tray)
    {
        if (tray == null || !tray.HasDough) return;
        GameObject dough = tray.putPoint.GetChild(0).gameObject;
        dough.transform.SetParent(null);
        holdingItem = dough;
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

        if (item.ingredientType == IngredientType.Dough)
        {
            Debug.Log("خمیر قبلاً روی سینی قرار گرفته");
            return;
        }

        if (!tray.CanPlace(item)) return;

        Transform visual = tray.Dough.transform.Find(item.ingredientType.ToString());
        if (visual != null) visual.gameObject.SetActive(true);

        ClearHandVisual();
        GameObject toDestroy = holdingItem;
        holdingItem = null;
        SafeDestroy(toDestroy);
        PlayItemSound();
    }

    void PlaceInOven(Oven oven)
    {
        CookableItem cookable = holdingItem.GetComponentInChildren<CookableItem>();
        if (cookable == null) return;
        if (!oven.CanAccept(cookable)) return;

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
    }

    void PlaceInCarton(PizzaCarton carton)
    {
        CookableItem cookable = holdingItem.GetComponent<CookableItem>();
        if (cookable == null) return;
        if (!carton.CanReceive(cookable)) return;

        carton.ReceivePizza(cookable);
        for (int i = 0; i < cookable.transform.childCount - 1; i++)
            cookable.transform.GetChild(i).gameObject.SetActive(false);

        DisablePhysicsAndColliders(holdingItem);
        ShowHandVisual();
        PlayItemSound();
    }

    void ServePizzaToCustomer(Customer customer)
    {
        CookableItem cookable = holdingItem.GetComponent<CookableItem>();
        if (cookable == null) return;
        if (cookable.CurrentState != PizzaState.Cooked) return;
        if (!cookable.IdentifiedType.HasValue) return;

        PizzaType type = cookable.IdentifiedType.Value;
        if (CustomerQueue.Instance == null) return;
        if (!CustomerQueue.Instance.ServeFrontCustomer(type)) return;

        ClearHandVisual();
        GameObject toDestroy = holdingItem;
        holdingItem = null;
        SafeDestroy(toDestroy);
        PlayItemSound();

        if (CustomerOrderPanel.Instance != null)
            CustomerOrderPanel.Instance.RefreshIfShowing(CustomerQueue.Instance.FrontCustomer);
    }
}