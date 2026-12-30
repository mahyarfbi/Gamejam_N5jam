using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Photon.Pun;

public class GameSceneManager : MonoBehaviourPunCallbacks
{
    public Transform[] spawnPoints;
    public string menuSceneName = "MenuScene"; // اگر خالی بگذاری، ایندکس 0 لود می‌شود

    bool goingToMenu = false;

    void Start()
    {
        if (!PhotonNetwork.IsConnected) return;

        int actor = PhotonNetwork.LocalPlayer.ActorNumber;
        int index = (actor - 1) % spawnPoints.Length;

        Vector3 pos = spawnPoints[index].position;
        Quaternion rot = spawnPoints[index].rotation;

        Debug.Log($"[GameScene] Instantiating Player for actor {actor} at {pos}");
        PhotonNetwork.Instantiate("Player", pos, rot);
    }
   

    public void EnterMenu()
    {
        if (goingToMenu) return;
        goingToMenu = true;

        Debug.Log("[GameSceneManager] EnterMenu clicked");

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        StartCoroutine(LeaveAndLoadMenu());
    }
   
    IEnumerator LeaveAndLoadMenu()
    {
        PhotonNetwork.AutomaticallySyncScene = false;

        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();

            // حداکثر ۲ ثانیه صبر کن تا از اتاق خارج شویم
            float timer = 0f;
            while (PhotonNetwork.InRoom && timer < 2f)
            {
                timer += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        LoadMenuScene();
    }

   
    public override void OnLeftRoom()
    {
        if (!goingToMenu) return;
        Debug.Log("[GameSceneManager] OnLeftRoom -> loading menu");
        LoadMenuScene();
    }

    void LoadMenuScene()
    {
        if (!string.IsNullOrEmpty(menuSceneName))
            SceneManager.LoadScene(menuSceneName);
        else
            SceneManager.LoadScene(0);
    }
}