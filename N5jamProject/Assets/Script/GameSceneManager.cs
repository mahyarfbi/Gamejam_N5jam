using UnityEngine;
using Photon.Pun;
using UnityEngine.SceneManagement;

public class GameSceneManager : MonoBehaviourPunCallbacks
{
    public Transform[] spawnPoints;

    void Start()
    {
        if (!PhotonNetwork.IsConnected) return;

        // فقط یه بار Instantiate — Photon خودش روی همه sync می‌کنه
        int actor = PhotonNetwork.LocalPlayer.ActorNumber;
        int index = (actor - 1) % spawnPoints.Length;

        Vector3 pos = spawnPoints[index].position;
        Quaternion rot = spawnPoints[index].rotation;

        Debug.Log($"[GameScene] Instantiating Player for actor {actor} at {pos}");
        PhotonNetwork.Instantiate("Player", pos, rot);
    }
    public void EnterMenue()
    {
        SceneManager.LoadScene(0);
    }
}