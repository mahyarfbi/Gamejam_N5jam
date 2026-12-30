using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;

public class CutsceneManager : MonoBehaviourPunCallbacks
{
    [Header("CAMERAS")]
    public GameObject[] Cameras = new GameObject[10];

    [Header("TEXTS")]
    public TMP_Text[] Texts = new TMP_Text[10];

    [Header("TYPING SETTINGS")]
    public float CharactersPerSecond = 30f;
    public float ExtraHoldTime = 1f;

    [Header("UI")]
    public GameObject CutSceneUI;
    public GameObject GameUI;
    public TMP_Text readyText; // 🆕 متن نمایش Ready Players: X/Y

    [Header("TYPING SOUND")]
    public AudioSource AudioSource;
    public AudioClip TypingSound;

    [Header("Skip / Ready")]
    public KeyCode readyKey = KeyCode.E;

    public PhotonView photonView;

    bool cutsceneFinished = false;
    bool localReady = false;
    HashSet<int> readyActors = new HashSet<int>();

    bool IsOnline => PhotonNetwork.InRoom && PhotonNetwork.IsConnected;

    void Awake()
    {
        if (photonView == null)
            photonView = GetComponent<PhotonView>();
    }

    void Start()
    {
        cutsceneFinished = false;
        localReady = false;
        readyActors.Clear();

        if (CutSceneUI != null)
            CutSceneUI.SetActive(true);

        if (GameUI != null)
            GameUI.SetActive(false);

        if (readyText != null)
            readyText.gameObject.SetActive(true);

        UpdateReadyText();

        if (AudioSource != null)
        {
            AudioSource.clip = TypingSound;
            AudioSource.loop = true;
            AudioSource.playOnAwake = false;
        }

        StartCoroutine(PlayCutscene());
    }

    void Update()
    {
        if (cutsceneFinished) return;

        if (Input.GetKeyDown(readyKey))
        {
            LocalReady();
        }
    }

    // 🆕 نمایش تعداد بازیکن‌های آماده
    void UpdateReadyText()
    {
        if (readyText == null) return;

        int total = IsOnline ? PhotonNetwork.PlayerList.Length : 1;
        readyText.text = $"Ready Players: {readyActors.Count}/{total}";
    }

    void LocalReady()
    {
        if (localReady) return;
        localReady = true;

        Debug.Log("[Cutscene] Local player pressed Ready.");

        if (!IsOnline)
        {
            readyActors.Add(1);
            UpdateReadyText();
            FinishCutscene();
            return;
        }

        if (photonView != null)
        {
            // 🆕 به همه اعلام کن تا همگی Ready Players: X/Y رو ببینن
            photonView.RPC(nameof(RPC_OnPlayerReady), RpcTarget.All,
                PhotonNetwork.LocalPlayer.ActorNumber);
        }
    }

    [PunRPC]
    void RPC_OnPlayerReady(int actorNumber)
    {
        if (readyActors.Contains(actorNumber)) return;

        readyActors.Add(actorNumber);
        UpdateReadyText();

        int totalPlayers = PhotonNetwork.PlayerList.Length;
        Debug.Log($"[Cutscene] Ready {readyActors.Count}/{totalPlayers}");

        if (readyActors.Count >= totalPlayers)
        {
            if (PhotonNetwork.IsMasterClient && photonView != null)
            {
                photonView.RPC(nameof(RPC_FinishCutscene), RpcTarget.All);
            }
        }
    }

    [PunRPC]
    void RPC_FinishCutscene()
    {
        FinishCutscene();
    }

    void FinishCutscene()
    {
        if (cutsceneFinished) return;
        cutsceneFinished = true;

        StopAllCoroutines();

        if (AudioSource != null)
            AudioSource.Stop();

        if (Cameras != null)
        {
            foreach (var cam in Cameras)
                if (cam != null) cam.SetActive(false);
        }

        if (Texts != null)
        {
            foreach (var txt in Texts)
                if (txt != null) txt.gameObject.SetActive(false);
        }

        if (readyText != null)
            readyText.gameObject.SetActive(false);

        if (CutSceneUI != null)
            CutSceneUI.SetActive(false);

        if (GameUI != null)
            GameUI.SetActive(true);

        if (CustomerQueue.Instance != null)
            CustomerQueue.Instance.BeginAfterCutscene();

        Debug.Log("[Cutscene] Finished / Skipped.");
    }

    void OnDisable()
    {
        StopAllCoroutines();

        if (AudioSource != null)
            AudioSource.Stop();

        if (Cameras != null)
            foreach (var cam in Cameras)
                if (cam != null) cam.SetActive(false);

        if (Texts != null)
            foreach (var txt in Texts)
                if (txt != null) txt.gameObject.SetActive(false);

        if (readyText != null)
            readyText.gameObject.SetActive(false);

        if (CutSceneUI != null)
            CutSceneUI.SetActive(false);
    }

    IEnumerator PlayCutscene()
    {
        foreach (GameObject cam in Cameras)
            if (cam != null) cam.SetActive(false);

        foreach (TMP_Text txt in Texts)
            if (txt != null) txt.gameObject.SetActive(false);

        for (int i = 0; i < Cameras.Length; i++)
        {
            if (cutsceneFinished) yield break;

            if (Cameras[i] == null || Texts[i] == null) continue;

            Cameras[i].SetActive(true);
            Texts[i].gameObject.SetActive(true);

            yield return StartCoroutine(PlayCamera(i));

            if (cutsceneFinished) yield break;

            Cameras[i].SetActive(false);
            Texts[i].gameObject.SetActive(false);
        }

        if (IsOnline)
        {
            if (PhotonNetwork.IsMasterClient && photonView != null)
                photonView.RPC(nameof(RPC_FinishCutscene), RpcTarget.All);
        }
        else
        {
            FinishCutscene();
        }
    }

    IEnumerator PlayCamera(int index)
    {
        GameObject cam = Cameras[index];
        TMP_Text txt = Texts[index];

        Transform camTransform = cam.transform;

        Vector3 startPosition = camTransform.localPosition;
        Vector3 targetPosition = startPosition;

        Vector3 startRotation = camTransform.eulerAngles;
        Vector3 targetRotation = startRotation;

        switch (index)
        {
            case 0: targetRotation.x = -25f; break;
            case 1: targetPosition.x = 19f; targetPosition.z = -50f; break;
            case 2: targetPosition.x = 13f; targetPosition.z = -44f; break;
            case 3: targetPosition.x = 32f; break;
            case 4: targetPosition.x = 30f; break;
            case 5: targetPosition.x = 24f; break;
            case 6: targetPosition = new Vector3(25.8f, 3f, -57f); break;
            case 7: targetPosition = new Vector3(24.998f, 3.587f, -52.542f); break;
            case 8: targetPosition.z = -26f; break;
            case 9: targetPosition.z = -20f; break;
        }

        string fullText = txt.text;
        txt.text = "";

        float typingDuration = CharactersPerSecond > 0f
            ? fullText.Length / CharactersPerSecond
            : 0f;

        float totalDuration = typingDuration + ExtraHoldTime;

        float elapsed = 0f;
        int displayedCharacters = 0;

        while (elapsed < totalDuration)
        {
            if (cutsceneFinished) yield break;

            float movementProgress = totalDuration > 0f
                ? Mathf.Clamp01(elapsed / totalDuration)
                : 1f;

            camTransform.localPosition = Vector3.Lerp(startPosition, targetPosition, movementProgress);
            camTransform.rotation = Quaternion.Slerp(
                Quaternion.Euler(startRotation),
                Quaternion.Euler(targetRotation),
                movementProgress);

            int characters = Mathf.Min(
                Mathf.FloorToInt(elapsed * CharactersPerSecond),
                fullText.Length);

            if (characters != displayedCharacters)
            {
                displayedCharacters = characters;
                txt.text = fullText.Substring(0, displayedCharacters);
            }

            if (elapsed < typingDuration && AudioSource != null)
            {
                if (!AudioSource.isPlaying && TypingSound != null)
                    AudioSource.Play();
            }
            else if (AudioSource != null && AudioSource.isPlaying)
            {
                AudioSource.Stop();
            }

            yield return null;
            elapsed += Time.deltaTime;
        }

        txt.text = fullText;
        camTransform.localPosition = targetPosition;
        camTransform.rotation = Quaternion.Euler(targetRotation);

        if (AudioSource != null)
            AudioSource.Stop();
    }
}