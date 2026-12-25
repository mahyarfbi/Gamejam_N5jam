using Photon.Pun;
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

    private void Start()
    {
        interactPanel = GameObject.Find("Item Interaction Panel");
        if (interactPanel == null)
            interactPanel = GameObject.Find("InteractionPanel");

        handVisual = GetComponent<PlayerHandVisual>();
        audio = GetComponent<AudioSource>();
    }

    void PlayItemSound()
    {
        if (audio != null && clip_Item != null)
            audio.PlayOneShot(clip_Item);
    }

    string GetCleanPrefabName(GameObject obj)
    {
        if (obj == null) return "";
        return obj.name.Replace("(Clone)", "");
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
        if (interactPanel == null || playerCamera == null) return;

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

        if (handVisual != null)
            handVisual.ShowItem(GetCleanPrefabName(holdingItem));

        PlayItemSound();
    }

    void ServePizzaToCustomer(Customer customer)
    {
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

        if (handVisual != null)
            handVisual.ClearItem();

        if (holdingItem != null)
        {
            if (PhotonNetwork.InRoom && holdingItem.GetComponent<PhotonView>() != null)
                PhotonNetwork.Destroy(holdingItem);
            else
                Destroy(holdingItem);
        }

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

        PhotonView itemPv = holdingItem.GetComponent<PhotonView>();
        if (itemPv != null && !itemPv.IsMine && PhotonNetwork.InRoom)
            itemPv.TransferOwnership(PhotonNetwork.LocalPlayer);

        PhotonTransformView ptv = holdingItem.GetComponent<PhotonTransformView>();
        if (ptv != null) ptv.enabled = false;

        holdingItem.transform.SetParent(handPoint, false);
        holdingItem.transform.localPosition = Vector3.zero;
        holdingItem.transform.localRotation = Quaternion.identity;

        foreach (var col in holdingItem.GetComponentsInChildren<Collider>(true))
            col.enabled = false;

        foreach (var rb in holdingItem.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (handVisual != null)
            handVisual.ShowItem(GetCleanPrefabName(holdingItem));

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

        if (handVisual != null)
            handVisual.ClearItem();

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
        string prefabName = prefab.name;

        if (PhotonNetwork.InRoom)
            holdingItem = PhotonNetwork.Instantiate(prefabName, handPoint.position, handPoint.rotation);
        else
            holdingItem = Instantiate(prefab, handPoint.position, handPoint.rotation);

        PhotonView itemPv = holdingItem.GetComponent<PhotonView>();
        if (itemPv != null && !itemPv.IsMine && PhotonNetwork.InRoom)
            itemPv.TransferOwnership(PhotonNetwork.LocalPlayer);

        PhotonTransformView ptv = holdingItem.GetComponent<PhotonTransformView>();
        if (ptv != null) ptv.enabled = false;

        holdingItem.transform.SetParent(handPoint, false);
        holdingItem.transform.localPosition = Vector3.zero;
        holdingItem.transform.localRotation = Quaternion.identity;

        foreach (var rb in holdingItem.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        foreach (var col in holdingItem.GetComponentsInChildren<Collider>(true))
            col.enabled = false;

        if (handVisual != null)
            handVisual.ShowItem(GetCleanPrefabName(holdingItem));

        PlayItemSound();
    }

    void PickGroundItem(GameObject obj)
    {
        holdingItem = obj;

        PhotonView itemPv = holdingItem.GetComponent<PhotonView>();
        if (itemPv != null && !itemPv.IsMine && PhotonNetwork.InRoom)
            itemPv.TransferOwnership(PhotonNetwork.LocalPlayer);

        PhotonTransformView ptv = holdingItem.GetComponent<PhotonTransformView>();
        if (ptv != null) ptv.enabled = false;

        holdingItem.transform.SetParent(handPoint, false);
        holdingItem.transform.localPosition = Vector3.zero;
        holdingItem.transform.localRotation = Quaternion.identity;

        foreach (var rb in holdingItem.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        foreach (var col in holdingItem.GetComponentsInChildren<Collider>(true))
            col.enabled = false;

        if (handVisual != null)
            handVisual.ShowItem(GetCleanPrefabName(holdingItem));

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

            PhotonTransformView ptv = holdingItem.GetComponent<PhotonTransformView>();
            if (ptv != null) ptv.enabled = true;

            if (handVisual != null)
                handVisual.ClearItem();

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

        if (handVisual != null)
            handVisual.ClearItem();

        if (holdingItem != null)
        {
            if (PhotonNetwork.InRoom && holdingItem.GetComponent<PhotonView>() != null)
                PhotonNetwork.Destroy(holdingItem);
            else
                Destroy(holdingItem);
        }

        holdingItem = null;
        PlayItemSound();
    }

    void DropItem()
    {
        if (holdingItem == null) return;

        if (handVisual != null)
            handVisual.ClearItem();

        PhotonTransformView ptv = holdingItem.GetComponent<PhotonTransformView>();
        if (ptv != null) ptv.enabled = true;

        holdingItem.transform.SetParent(null);
        holdingItem.transform.position =
            playerCamera.transform.position +
            playerCamera.transform.forward * 1.2f;

        PhotonView itemPv = holdingItem.GetComponent<PhotonView>();
        if (itemPv != null && !itemPv.IsMine && PhotonNetwork.InRoom)
            itemPv.TransferOwnership(PhotonNetwork.LocalPlayer);

        foreach (var rb in holdingItem.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        foreach (var col in holdingItem.GetComponentsInChildren<Collider>(true))
            col.enabled = true;

        holdingItem = null;
        PlayItemSound();
    }
}