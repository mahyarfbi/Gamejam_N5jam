using UnityEngine;
using Photon.Pun;

public class PlayerHandVisual : MonoBehaviourPun
{
    public Transform visualHandPoint;

    GameObject currentVisual;

    // از طرف خودت صدا زده می‌شه وقتی آیتم برداشتی
    public void ShowItem(string prefabName)
    {
        if (PhotonNetwork.InRoom && photonView != null)
           photonView.RPC(nameof(RPC_ShowItem), RpcTarget.Others, prefabName);
    }

    // از طرف خودت صدا زده می‌شه وقتی آیتم رو گذاشتی/سرو کردی/انداختی
    public void ClearItem()
    {
        if (PhotonNetwork.InRoom && photonView != null)
           photonView.RPC(nameof(RPC_ClearItem), RpcTarget.Others);
    }

    [PunRPC]
    void RPC_ShowItem(string prefabName)
    {
        if (currentVisual != null) Destroy(currentVisual);

        GameObject prefab = Resources.Load<GameObject>(prefabName);
        if (prefab == null)
        {
            Debug.LogWarning("[PlayerHandVisual] Prefab not found in Resources: " + prefabName);
            return;
        }

        currentVisual = Instantiate(prefab, visualHandPoint);
        currentVisual.transform.localPosition = Vector3.zero;
        currentVisual.transform.localRotation = Quaternion.identity;

        // غیرفعال کردن فیزیک و اسکریپت‌ها در نسخه‌ی نمایشی
        foreach (var c in currentVisual.GetComponentsInChildren<Collider>(true))
            c.enabled = false;
        foreach (var rb in currentVisual.GetComponentsInChildren<Rigidbody>(true))
            rb.isKinematic = true;
        foreach (var mono in currentVisual.GetComponentsInChildren<MonoBehaviour>(true))
            mono.enabled = false;
    }

    [PunRPC]
    void RPC_ClearItem()
    {
        if (currentVisual != null) Destroy(currentVisual);
        currentVisual = null;
    }
}