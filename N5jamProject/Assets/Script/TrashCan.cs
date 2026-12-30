using Photon.Pun;
using UnityEngine;

public class TrashCan : MonoBehaviour
{
    [Header("Physical Drop")]
    [Tooltip("اگر آیتم به صورت پرتابی داخل سطل بیفتد و وارد تریگر شود نابود می‌شود")]
    public bool destroyOnTriggerEnter = true;

    void OnTriggerEnter(Collider other)
    {
        if (!destroyOnTriggerEnter) return;

        // بررسی اینکه آبجکت یک آیتم است (نه بازیکن یا مشتری)
        AllItem allItem = other.GetComponentInParent<AllItem>();
        CookableItem cookable = other.GetComponentInParent<CookableItem>();

        if (allItem == null && cookable == null) return;

        GameObject target = allItem != null ? allItem.gameObject : cookable.gameObject;

        // اگر آنلاین هستیم و مالک این آیتم نیستیم، اجازه نابودی نداشته باشیم
        PhotonView itemPv = target.GetComponent<PhotonView>();
        if (itemPv != null)
        {
            if (PhotonNetwork.InRoom && !itemPv.IsMine) return;
            PhotonNetwork.Destroy(target);
        }
        else
        {
            Destroy(target);
        }

        Debug.Log($"[TrashCan] Destroyed item: {target.name}");
    }
}