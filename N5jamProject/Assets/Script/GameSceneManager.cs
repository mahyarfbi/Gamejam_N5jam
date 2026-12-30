using UnityEngine;
using Photon.Pun;
using UnityEngine.SceneManagement;

public class GameSceneManager : MonoBehaviourPunCallbacks
{
    public Transform[] spawnPoints;
    public string menuSceneName = "MenuScene"; // اگر می‌خوای با اسم صحنه بره؛ خالی بذار تا ایندکس 0 بره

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

    // این متد به دکمه‌ی UI وصل می‌شود
    public void EnterMenu()
    {
        // آزاد کردن ماوس برای اطمینان از کلیک
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom(); // بعد از خروج، OnLeftRoom صدا زده می‌شود
        }
        else
        {
            LoadMenu();
        }
    }

    // 🆕 وقتی واقعاً از اتاق خارج شد
    public override void OnLeftRoom()
    {
        Debug.Log("[GameSceneManager] Left room -> loading menu");
        LoadMenu();
    }

    void LoadMenu()
    {
        if (!string.IsNullOrEmpty(menuSceneName))
            SceneManager.LoadScene(menuSceneName);
        else
            SceneManager.LoadScene(0);
    }
}