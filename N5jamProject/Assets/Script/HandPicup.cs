using UnityEngine;

public class HandPicup : MonoBehaviour
{
    [Header("Raycast")]
    public Camera playerCamera;
    public float pickupDistance = 3f;

    [Header("Hand")]
    public Transform handPoint;

    [Header("UI")]
    public GameObject pickupPanel;

    Item currentItem;
    Item holdingItem;

    void Update()
    {
        DetectItem();

        if (Input.GetKeyDown(KeyCode.E))
        {
            // اگر چیزی دستش نیست، برداره
            if (holdingItem == null && currentItem != null)
            {
                PickItem();
            }
            // اگر چیزی دستشه، بندازه
            else if (holdingItem != null)
            {
                DropItem();
            }
        }
    }

    void DetectItem()
    {
        if (holdingItem != null)
        {
            pickupPanel.SetActive(false);
            currentItem = null;
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, pickupDistance))
        {
            Item item = hit.collider.GetComponent<Item>();

            if (item != null)
            {
                currentItem = item;
                pickupPanel.SetActive(true);
                return;
            }
        }

        currentItem = null;
        pickupPanel.SetActive(false);
    }

    void PickItem()
    {
        holdingItem = currentItem;

        Rigidbody rb = holdingItem.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        Collider col = holdingItem.GetComponent<Collider>();
        if (col != null)
            col.enabled = false;

        holdingItem.transform.SetParent(handPoint);
        holdingItem.transform.localPosition = Vector3.zero;
        holdingItem.transform.localRotation = Quaternion.identity;

        pickupPanel.SetActive(false);
        currentItem = null;
    }

    void DropItem()
    {
        Rigidbody rb = holdingItem.GetComponent<Rigidbody>();
        if (rb != null)
            rb.isKinematic = false;

        Collider col = holdingItem.GetComponent<Collider>();
        if (col != null)
            col.enabled = true;

        holdingItem.transform.SetParent(null);

        holdingItem = null;
    }
}
