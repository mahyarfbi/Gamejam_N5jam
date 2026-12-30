using Photon.Pun;
using UnityEngine;

public class PodiumManager : MonoBehaviour
{
    public static PodiumManager Instance { get; private set; }

    [Header("Podium Points")]
    public Transform podium1;
    public Transform podium2;
    public Transform podium3Left;
    public Transform podium3Right;
    public GameObject CustomerPanel;
    public AudioSource audio;
    public AudioClip clip_End;
    [Header("Tie Settings")]
    [Tooltip("اختلاف امتیاز کمتر از این مقدار مساوی حساب می‌شود")]
    public float tieThreshold = 1f;

    [Header("Podium Animation (Optional)")]
    public bool playDanceOnPodium = true;
    [Header("Podium Camera")]
    public GameObject podiumCameraObject;
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (podiumCameraObject != null)
            podiumCameraObject.SetActive(false);
    }

    public void MoveLocalPlayerToPodium()
    {
        if (EconomyManager.Instance == null) return;

        var eco = EconomyManager.Instance;

        // محاسبه امتیازها دقیقاً طبق فرمول قبلی
        float myAvg = eco.AverageStars;
        int myCustomers = eco.reviewCount;
        int myPromo = PromotionManager.Instance != null ? PromotionManager.Instance.MyPromoLevel : 0;

        float rivalAvg = eco.RivalAverageStars;
        int rivalCustomers = eco.rivalReviewCount;
        int rivalPromo = PromotionManager.Instance != null ? PromotionManager.Instance.RivalPromoLevel : 0;

        float myScore = (myAvg * 2000f) + (myCustomers * 20f) + (myPromo * 10f);
        float rivalScore = (rivalAvg * 2000f) + (rivalCustomers * 20f) + (rivalPromo * 10f);

        Transform targetPoint = podium1;
        bool isTie = Mathf.Abs(myScore - rivalScore) < tieThreshold;
        bool localWon = myScore > rivalScore;

        if (isTie)
        {
            // مساوی: هر دو روی سکوی 3 با فاصله‌ی کم
            // بر اساس ActorNumber تعیین می‌کنیم کی چپ و کی راست بره تا هر دو کلاینت یکسان عمل کنن
            int myActor = PhotonNetwork.InRoom ? PhotonNetwork.LocalPlayer.ActorNumber : 1;
            int rivalActor = 2;
            if (PhotonNetwork.InRoom)
            {
                foreach (var p in PhotonNetwork.PlayerList)
                {
                    if (p.ActorNumber != myActor)
                    {
                        rivalActor = p.ActorNumber;
                        break;
                    }
                }
            }

            if (myActor <= rivalActor)
                targetPoint = podium3Left;
            else
                targetPoint = podium3Right;

            Debug.Log($"[Podium] TIE! Placing local player at {(myActor <= rivalActor ? "3_Left" : "3_Right")}");
        }
        else if (localWon)
        {
            targetPoint = podium1;
            Debug.Log("[Podium] YOU WON -> Podium 1");
        }
        else
        {
            targetPoint = podium2;
            Debug.Log("[Podium] YOU LOST -> Podium 2");
        }

        if (targetPoint == null)
        {
            Debug.LogWarning("[PodiumManager] Podium point is null!");
            return;
        }

        // پیدا کردن بازیکن لوکال
        PlayerMovement localPlayer = FindLocalPlayer();
        if (localPlayer == null)
        {
            Debug.LogWarning("[PodiumManager] Local player not found!");
            return;
        }

        TeleportPlayer(localPlayer, targetPoint);
    }

    PlayerMovement FindLocalPlayer()
    {
        PlayerMovement[] all = FindObjectsOfType<PlayerMovement>();
        foreach (var pm in all)
        {
            PhotonView pv = pm.GetComponent<PhotonView>();
            if (pv == null || pv.IsMine)
                return pm;
        }
        return null;
    }

    void TeleportPlayer(PlayerMovement pm, Transform target)
    {
        // 🆕 خاموش کردن دوربین بازیکن خودت و روشن کردن دوربین سکو
        DisableLocalPlayerCamera(pm);
        EnablePodiumCamera();
        CustomerPanel.SetActive(false);
        audio.Stop();
        audio.PlayOneShot(clip_End);
        CharacterController cc = pm.GetComponent<CharacterController>();
        PlayerPicks picks = pm.GetComponent<PlayerPicks>();
        if (picks != null)
            picks.enabled = false;
        if (cc != null) cc.enabled = false;

        pm.transform.position = target.position;
        pm.transform.rotation = target.rotation;

        if (pm.Body != null)
            pm.Body.rotation = target.rotation;

        if (cc != null) cc.enabled = true;

        pm.SetPodiumMode(true);

        if (playDanceOnPodium)
        {
            Animator anim = pm.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                anim.SetBool("Running", false);
                anim.SetBool("Dance 1", true);
            }
        }

        Debug.Log($"[Podium] Local player teleported to {target.name}");
    }
    void DisableLocalPlayerCamera(PlayerMovement pm)
    {
        // خاموش کردن همه دوربین‌های زیرمجموعه بازیکن لوکال
        Camera[] cams = pm.GetComponentsInChildren<Camera>(true);
        foreach (var cam in cams)
            if (cam != null) cam.enabled = false;

        // خاموش کردن AudioListener بازیکن تا با دوربین سکو تداخل نکنه
        AudioListener[] listeners = pm.GetComponentsInChildren<AudioListener>(true);
        foreach (var l in listeners)
            if (l != null) l.enabled = false;
    }

    void EnablePodiumCamera()
    {
        if (podiumCameraObject == null)
        {
            Debug.LogWarning("[PodiumManager] podiumCameraObject ست نشده!");
            return;
        }

        podiumCameraObject.SetActive(true);

        Camera podiumCam = podiumCameraObject.GetComponentInChildren<Camera>(true);
        if (podiumCam != null) podiumCam.enabled = true;

        AudioListener podiumListener = podiumCameraObject.GetComponentInChildren<AudioListener>(true);
        if (podiumListener != null) podiumListener.enabled = true;
    }
}