using UnityEngine;
using Photon.Pun;

public class PlayerCameraDisabler : MonoBehaviour
{
    public Camera playerCam;
    public AudioListener audioListener;

    void Start()
    {
        PhotonView pv = GetComponent<PhotonView>();
        if (pv != null && !pv.IsMine)
        {
            if (playerCam != null) playerCam.enabled = false;
            if (audioListener != null) audioListener.enabled = false;
        }
    }
}