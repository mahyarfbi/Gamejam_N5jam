using Photon.Realtime;
using System;
using UnityEngine;
using UnityEngine.UI;

public class LobbyRowUI : MonoBehaviour
{
    public Text lobbyNameText;
    public Text playersText;
    public Button joinButton;

    string roomName;
    Action<string> onJoinClicked;

    void Awake()
    {
        AutoFind();
    }

    void AutoFind()
    {
        if (lobbyNameText == null)
        {
            Transform t = transform.Find("LobbyNameTXT");
            if (t != null) lobbyNameText = t.GetComponent<Text>();
        }
        if (playersText == null)
        {
            Transform t = transform.Find("PlayerCount");
            if (t != null) playersText = t.GetComponent<Text>();
        }
        if (joinButton == null)
        {
            Transform t = transform.Find("JoinBTN");
            if (t != null) joinButton = t.GetComponent<Button>();
        }
    }

    public void Setup(RoomInfo room, int displayIndex, Action<string> joinCallback)
    {
        AutoFind(); // 🆕 دوباره پیدا کن

        roomName = room.Name;
        onJoinClicked = joinCallback;

        if (lobbyNameText != null)
            lobbyNameText.text = $"Lobby {displayIndex + 1}";

        if (playersText != null)
            playersText.text = $"Player: {room.PlayerCount}/{room.MaxPlayers}";

        if (joinButton != null)
        {
            joinButton.interactable = true;
            joinButton.onClick.RemoveAllListeners();
            joinButton.onClick.AddListener(() =>
            {
                Debug.Log($"[LobbyRowUI] Clicked JOIN for room: {roomName}");
                onJoinClicked?.Invoke(roomName);
            });
        }
        else
        {
            Debug.LogError("[LobbyRowUI] joinButton پیدا نشد!");
        }

        gameObject.SetActive(true);
    }
}