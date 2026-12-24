using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Photon.Pun;
using Photon.Realtime;

public class Launcher : MonoBehaviourPunCallbacks
{
    [Header("Settings")]
    public string gameVersion = "1.0";
    public string roomName = "PizzaRoom";
    public byte maxPlayers = 2;

    [Header("UI")]
    public Button createHostButton;
    public Button joinServerButton;
    public TMP_Text statusText;

    bool isConnecting = false;
    bool isConnectedToMaster = false;

    void Start()
    {
        PhotonNetwork.AutomaticallySyncScene = true;

        if (createHostButton != null)
            createHostButton.onClick.AddListener(OnCreateHostClicked);

        if (joinServerButton != null)
            joinServerButton.onClick.AddListener(OnJoinServerClicked);

        SetButtonsInteractable(false);
        SetStatus("Connecting to server...");

        PhotonNetwork.GameVersion = gameVersion;
        PhotonNetwork.ConnectUsingSettings();
    }

    void SetButtonsInteractable(bool interactable)
    {
        if (createHostButton != null) createHostButton.interactable = interactable;
        if (joinServerButton != null) joinServerButton.interactable = interactable;
    }

    void OnCreateHostClicked()
    {
        if (isConnecting || !isConnectedToMaster) return;
        isConnecting = true;
        SetStatus("Creating room...");

        RoomOptions options = new RoomOptions
        {
            MaxPlayers = maxPlayers,
            IsVisible = true,
            IsOpen = true
        };

        PhotonNetwork.CreateRoom(roomName, options);
    }

    void OnJoinServerClicked()
    {
        if (isConnecting || !isConnectedToMaster) return;
        isConnecting = true;
        SetStatus("Joining room...");

        RoomOptions options = new RoomOptions
        {
            MaxPlayers = maxPlayers,
            IsVisible = true,
            IsOpen = true
        };

        // 🆕 اگه اتاق بود join، اگه نبود خودش بساز
        PhotonNetwork.JoinOrCreateRoom(roomName, options, TypedLobby.Default);
    }

    void SetStatus(string msg)
    {
        Debug.Log("[Launcher] " + msg);
        if (statusText != null) statusText.text = msg;
    }

    // ---- Photon Callbacks ----

    public override void OnConnectedToMaster()
    {
        isConnectedToMaster = true;
        SetStatus("Connected. Choose Host or Join.");
        SetButtonsInteractable(true);
        PhotonNetwork.JoinLobby();
    }

    public override void OnJoinedLobby()
    {
        Debug.Log("[Launcher] Joined Lobby");
    }

    public override void OnJoinedRoom()
    {
        isConnecting = false;
        SetStatus($"In room. Players: {PhotonNetwork.CurrentRoom.PlayerCount}/{maxPlayers}");

        Debug.Log($"[Launcher] OnJoinedRoom. IsMaster: {PhotonNetwork.IsMasterClient}, Players: {PhotonNetwork.CurrentRoom.PlayerCount}");

        // فقط Master Client صحنه رو لود کنه
        // (مهمان همون لحظه PlayerCount 2 می‌بینه ولی Master باید لود کنه)
        TryLoadGameScene();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        SetStatus($"Player {newPlayer.NickName} joined. Total: {PhotonNetwork.CurrentRoom.PlayerCount}/{maxPlayers}");

        Debug.Log($"[Launcher] OnPlayerEnteredRoom. IsMaster: {PhotonNetwork.IsMasterClient}, Players: {PhotonNetwork.CurrentRoom.PlayerCount}");

        TryLoadGameScene();
    }

    void TryLoadGameScene()
    {
        if (!PhotonNetwork.IsMasterClient) return;
        if (PhotonNetwork.CurrentRoom.PlayerCount < maxPlayers) return;

        Debug.Log("[Launcher] Master loading GameScene for all");
        PhotonNetwork.LoadLevel("GameScene");  // ✅ مستقیم، بدون RPC و بدون SceneManager
    }

    [PunRPC]
    void RPC_LoadGameScene()
    {
        Debug.Log("[Launcher] RPC received: loading GameScene with Single mode");
        UnityEngine.SceneManagement.SceneManager.LoadScene("GameScene", UnityEngine.SceneManagement.LoadSceneMode.Single);
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        isConnecting = false;
        SetStatus($"Create failed: {message}");
        Debug.LogError($"[Launcher] CreateRoom failed: {returnCode} {message}");
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        isConnecting = false;
        SetStatus($"Join failed: {message}");
        Debug.LogError($"[Launcher] JoinRoom failed: {returnCode} {message}");
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        isConnecting = false;
        isConnectedToMaster = false;
        SetButtonsInteractable(false);
        SetStatus($"Disconnected: {cause}");
        Debug.LogWarning($"[Launcher] Disconnected: {cause}");
    }
}