using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;
using Photon.Realtime;

public class Launcher : MonoBehaviourPunCallbacks
{
    [Header("Settings")]
    public string gameVersion = "1.0";
    public byte maxPlayers = 2;

    [Header("Main UI")]
    public Button createHostButton;
    public TMP_Text statusText;
    public GameObject waitingRoomPanel;

    [Header("Server List")]
    public LobbyRowUI[] preMadeRows;
    public Transform contentParent;

    [Header("Search By Code")]
    public TMP_InputField lobbyCodeInput; // اگر InputField قدیمی داری به InputField تغییر بده
    public Button searchButton;
    public Button refreshButton;

    bool isConnecting = false;
    bool isConnectedAndReady = false;

    Dictionary<string, RoomInfo> roomListCache = new Dictionary<string, RoomInfo>();

    void Awake()
    {
        // اگر آرایه ردیف‌ها ست نشده بود، خودکار از داخل Content پیدا کن
        if ((preMadeRows == null || preMadeRows.Length == 0) && contentParent != null)
            preMadeRows = contentParent.GetComponentsInChildren<LobbyRowUI>(true);

        // همه ردیف‌ها از ابتدا مخفی باشند
        if (preMadeRows != null)
        {
            foreach (var row in preMadeRows)
                if (row != null) row.gameObject.SetActive(false);
        }
    }

    void Start()
    {
        PhotonNetwork.AutomaticallySyncScene = true;
      

        if (createHostButton != null) createHostButton.onClick.AddListener(OnCreateHostClicked);
        if (searchButton != null) searchButton.onClick.AddListener(OnSearchByCodeClicked);
        if (refreshButton != null) refreshButton.onClick.AddListener(OnRefreshClicked);

        SetInteractable(false);
        SetStatus("Connecting to server...");

        PhotonNetwork.GameVersion = gameVersion;
        PhotonNetwork.ConnectUsingSettings();
    }

    void SetInteractable(bool value)
    {
        if (createHostButton != null) createHostButton.interactable = value;
        if (searchButton != null) searchButton.interactable = value;
        if (refreshButton != null) refreshButton.interactable = value;
    }

    void SetStatus(string msg)
    {
        Debug.Log("[Launcher] " + msg);
        if (statusText != null) statusText.text = msg;
    }

    string NormalizeDigits(string input)
    {
        if (string.IsNullOrEmpty(input)) return "";
        var sb = new StringBuilder();
        foreach (char c in input.Trim())
        {
            if (c >= '۰' && c <= '۹') sb.Append((char)('0' + (c - '۰')));
            else if (c >= '٠' && c <= '٩') sb.Append((char)('0' + (c - '٠')));
            else if (c >= '0' && c <= '9') sb.Append(c);
        }
        return sb.ToString();
    }

    // ---------------- HOST ----------------

    void OnCreateHostClicked()
    {
        if (isConnecting || !isConnectedAndReady) return;
        if (!PhotonNetwork.InLobby || !PhotonNetwork.IsConnectedAndReady)
        {
            SetStatus("Not ready yet. Wait a moment...");
            return;
        }

        isConnecting = true;

        // 🆕 ساخت کد ۵ رقمی با ارقام انگلیسی (مستقل از زبان سیستم)
        string code = Random.Range(10000, 99999).ToString(CultureInfo.InvariantCulture);
        SetStatus($"Creating Lobby: {code}");

        RoomOptions options = new RoomOptions
        {
            MaxPlayers = maxPlayers,
            IsVisible = true,
            IsOpen = true,
            PublishUserId = true
        };

        PhotonNetwork.CreateRoom(code, options, TypedLobby.Default);
    }

    // ---------------- JOIN BY 5-DIGIT CODE ----------------

    void OnSearchByCodeClicked()
    {
        if (isConnecting || !isConnectedAndReady) return;

        string raw = lobbyCodeInput != null ? lobbyCodeInput.text : "";
        string code = NormalizeDigits(raw);

        if (string.IsNullOrEmpty(code) || code.Length != 5)
        {
            SetStatus("Enter a valid 5-digit code!");
            return;
        }

        isConnecting = true;
        SetStatus($"Joining Lobby: {code}");

        // 🆕 فقط JoinRoom (نه JoinOrCreateRoom) تا اگر کد اشتباه بود ارور بده و اتاق الکی نسازد
        PhotonNetwork.JoinRoom(code);
    }

    // ---------------- REFRESH LIST ----------------

    void OnRefreshClicked()
    {
        if (!isConnectedAndReady) return;

        SetStatus("Refreshing...");

        if (PhotonNetwork.InLobby)
        {
            // خروج و ورود مجدد برای گرفتن لیست کامل جدید
            PhotonNetwork.LeaveLobby();
        }
        else
        {
            PhotonNetwork.JoinLobby(TypedLobby.Default);
        }
    }

    void JoinRoomByName(string roomName)
    {
        if (isConnecting || !isConnectedAndReady) return;
        isConnecting = true;
        SetStatus($"Joining {roomName}...");
        PhotonNetwork.JoinRoom(roomName);
    }

    // ---------------- PHOTON CALLBACKS ----------------

    public override void OnConnectedToMaster()
    {
        SetStatus("Joining lobby...");
        PhotonNetwork.JoinLobby(TypedLobby.Default);
    }

    public override void OnJoinedLobby()
    {
        Debug.Log("[Launcher] Joined Lobby");
        isConnectedAndReady = true;
        SetInteractable(true);
        SetStatus("Connected.");
        RefreshRoomListUI();
    }

    public override void OnLeftLobby()
    {
        roomListCache.Clear();
        RefreshRoomListUI();
        PhotonNetwork.JoinLobby(TypedLobby.Default);
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        foreach (var info in roomList)
        {
            if (info.RemovedFromList || !info.IsOpen || !info.IsVisible || info.PlayerCount >= info.MaxPlayers)
                roomListCache.Remove(info.Name);
            else
                roomListCache[info.Name] = info;
        }

        RefreshRoomListUI();
    }

    void RefreshRoomListUI()
    {
        List<RoomInfo> validRooms = new List<RoomInfo>();
        foreach (var kv in roomListCache)
        {
            if (kv.Value != null && kv.Value.IsOpen && kv.Value.IsVisible && kv.Value.PlayerCount < kv.Value.MaxPlayers)
                validRooms.Add(kv.Value);
        }

        if (preMadeRows == null) return;

        for (int i = 0; i < preMadeRows.Length; i++)
        {
            if (preMadeRows[i] == null) continue;

            if (i < validRooms.Count)
                preMadeRows[i].Setup(validRooms[i], i, JoinRoomByName);
            else
                preMadeRows[i].gameObject.SetActive(false);
        }
    }

    public override void OnJoinedRoom()
    {
        isConnecting = false;
        SetStatus($"In room {PhotonNetwork.CurrentRoom.Name} ({PhotonNetwork.CurrentRoom.PlayerCount}/{maxPlayers})");

        if (waitingRoomPanel != null) waitingRoomPanel.SetActive(true);

        TryLoadGameScene();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        SetStatus($"Player joined ({PhotonNetwork.CurrentRoom.PlayerCount}/{maxPlayers})");
        TryLoadGameScene();
    }

    void TryLoadGameScene()
    {
        if (!PhotonNetwork.IsMasterClient) return;
        if (PhotonNetwork.CurrentRoom.PlayerCount < maxPlayers) return;

        Debug.Log("[Launcher] Master loading GameScene for all");
        PhotonNetwork.LoadLevel("GameScene");
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        isConnecting = false;
        SetStatus($"Create failed: {message}");
        Debug.LogWarning($"[Launcher] CreateRoom failed: {returnCode} {message}");
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        isConnecting = false;
        SetStatus($"Join failed: {message}");
        Debug.LogWarning($"[Launcher] JoinRoom failed: {returnCode} {message}");
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        isConnecting = false;
        isConnectedAndReady = false;
        SetInteractable(false);
        SetStatus($"Disconnected: {cause}");
    }
}