using Photon.Pun;
using UnityEngine;

public class ItemNetworkSyncRPC : MonoBehaviourPun, IPunObservable
{
    [Header("Sync Settings")]
    public float lerpSpeed = 16f;

    Renderer[] renderers;
    Collider[] colliders;
    Rigidbody rb;

    bool isHeld;

    Vector3 targetPos;
    Quaternion targetRot = Quaternion.identity;
    Vector3 targetScale = Vector3.one;
    Vector3 targetVelocity;

    bool hasTarget;
    float lastPacketTime;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);
        rb = GetComponent<Rigidbody>();

        targetPos = transform.position;
        targetRot = transform.rotation;
        targetScale = transform.localScale;
    }

    /// <summary>وقتی آیتم در دست گرفته یا رها/پلاک می‌شود از PlayerPicks صدا زده می‌شود.</summary>
    public void SetHeld(bool held)
    {
        isHeld = held;

        if (photonView == null) return;

        if (photonView.IsMine)
        {
            // به بقیه اعلام کن که آیتم الان در دسته یا آزاد شده
            bool isStatic = (rb == null || rb.isKinematic);
            photonView.RPC(nameof(RPC_SetHeldState), RpcTarget.Others,
                held, transform.position, transform.rotation, transform.localScale, isStatic);
        }
    }

    [PunRPC]
    void RPC_SetHeldState(bool held, Vector3 pos, Quaternion rot, Vector3 scale, bool isStatic)
    {
        if (photonView.IsMine) return;

        isHeld = held;
        SetVisualsActive(!held);

        if (!held)
        {
            // اسنپ اولیه موقع رها شدن تا پرش نداشته باشه
            transform.position = pos;
            transform.rotation = rot;
            transform.localScale = scale;

            targetPos = pos;
            targetRot = rot;
            targetScale = scale;
            targetVelocity = Vector3.zero;
            hasTarget = true;
            lastPacketTime = Time.time;

            if (rb != null) rb.isKinematic = true;
        }
    }

    void SetVisualsActive(bool active)
    {
        foreach (var r in renderers)
            if (r != null) r.enabled = active;

        foreach (var c in colliders)
            if (c != null) c.enabled = active && !photonView.IsMine;
    }

    void Update()
    {
        if (photonView == null) return;

        if (photonView.IsMine)
        {
            // روی کلاینت صاحب آیتم هیچ سینکی لازم نیست؛ خود PlayerPicks کنترلش می‌کنه
            return;
        }

        // روی کلاینت رقیب: اگر آیتم در دسته، نمایش جهانیش خاموشه چون Dummy رو دست بازیکن ساخته می‌شه
        if (isHeld) return;

        if (rb != null && !rb.isKinematic)
            rb.isKinematic = true; // فیزیک لوکال خاموش تا با شبکه نجنگه

        if (!hasTarget) return;

        float delta = Time.time - lastPacketTime;

        // اکستراپولیشن ملایم فقط برای آیتم‌های پرتاب‌شده/متحرک
        Vector3 expectedPos = targetPos;
        if (targetVelocity.sqrMagnitude > 0.01f)
            expectedPos += targetVelocity * Mathf.Min(delta, 0.15f);

        transform.position = Vector3.Lerp(transform.position, expectedPos, Time.deltaTime * lerpSpeed);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * lerpSpeed);
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * lerpSpeed);
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            // فقط وقتی در دست نیست دیتای حرکت بفرست
            if (isHeld) return;

            bool dynamic = (rb != null && !rb.isKinematic);
            stream.SendNext(dynamic);

            stream.SendNext(transform.position);
            stream.SendNext(transform.rotation);
            stream.SendNext(transform.localScale);

            if (dynamic && rb != null)
                stream.SendNext(rb.linearVelocity);
        }
        else
        {
            if (isHeld) return;

            bool dynamic = (bool)stream.ReceiveNext();

            targetPos = (Vector3)stream.ReceiveNext();
            targetRot = (Quaternion)stream.ReceiveNext();
            targetScale = (Vector3)stream.ReceiveNext();

            if (dynamic)
                targetVelocity = (Vector3)stream.ReceiveNext();
            else
                targetVelocity = Vector3.zero;

            hasTarget = true;
            lastPacketTime = Time.time;

            if (!isHeld)
                SetVisualsActive(true);
        }
    }
}