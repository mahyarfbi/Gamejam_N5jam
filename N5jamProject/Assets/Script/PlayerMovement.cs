using Photon.Pun;
using UnityEngine;

public class PlayerMovement : MonoBehaviourPun
{
    [Header("Movement")]
    public float walkSpeed = 5f;
    public float gravity = -20f;

    [Header("Mouse")]
    public float mouseSensitivity = 200f;

    [Header("References")]
    public Transform cameraHolder;

    [Header("Body Rotation")]
    public Transform Body;
    public float rotationSpeed = 12f;
    public float angleOffset = 0f;

    [Header("Dance")]
    public KeyCode danceKey = KeyCode.R;
    public string dance1Param = "Dance 1";
    public string dance2Param = "Dance 2";
    private bool isDancing = false;

    private CharacterController controller;
    private float verticalVelocity;
    private float xRotation;
    public PhotonView pv;
    Animator anim;
    private bool podiumMode = false;
    public bool IsOnPodium => podiumMode;
    public void SetPodiumMode(bool active)
    {
        podiumMode = active;
        if (active)
        {
            if (anim != null)
                anim.SetBool("Running", false);
        }
    }
    void Start()
    {
        controller = GetComponent<CharacterController>();
        anim = GetComponentInChildren<Animator>();

        if (pv == null)
            pv = GetComponent<PhotonView>();
    }

    void Update()
    {
        if (pv != null && !pv.IsMine) return;

        // 🆕 اگر بازی تموم شده یا در حالت سکو هستیم، کنترل حرکت/ماوس/رقص قطع شود
        if (podiumMode || (MatchManager.Instance != null && MatchManager.Instance.matchEnded))
        {
            if (anim != null) anim.SetBool("Running", false);
            return;
        }

        Move();
        Look();
        HandleDance();
    }

    void HandleDance()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        bool isMoving = (horizontal != 0 || vertical != 0);

        // 🆕 اگر در حال رقصیدن بود و بازیکن شروع به حرکت کرد، رقص لغو شود
        if (isDancing && isMoving)
        {
            StopDance();
            return;
        }

        // 🆕 اگر ایستاده و کلید R زده شد
        if (!isMoving && Input.GetKeyDown(danceKey))
        {
            if (isDancing)
            {
                // اگر دوباره R بزند، رقص قطع یا عوض شود
                StopDance();
            }
            else
            {
                // انتخاب رندوم بین Dance 1 و Dance 2
                int randomDance = Random.Range(0, 2); // 0 یا 1
                StartDance(randomDance);
            }
        }
    }

    void StartDance(int danceIndex)
    {
        isDancing = true;

        if (anim != null)
        {
            anim.SetBool("Running", false);
            anim.SetBool(dance1Param, danceIndex == 0);
            anim.SetBool(dance2Param, danceIndex == 1);
        }

        // همگام‌سازی آنلاین برای دیده شدن توسط رقیب
        if (pv != null && PhotonNetwork.InRoom)
            pv.RPC(nameof(RPC_PlayDance), RpcTarget.Others, danceIndex);
    }

    void StopDance()
    {
        if (!isDancing) return;
        isDancing = false;

        if (anim != null)
        {
            anim.SetBool(dance1Param, false);
            anim.SetBool(dance2Param, false);
        }

        if (pv != null && PhotonNetwork.InRoom)
            pv.RPC(nameof(RPC_StopDance), RpcTarget.Others);
    }

    [PunRPC]
    void RPC_PlayDance(int danceIndex)
    {
        if (anim != null)
        {
            anim.SetBool("Running", false);
            anim.SetBool(dance1Param, danceIndex == 0);
            anim.SetBool(dance2Param, danceIndex == 1);
        }
    }

    [PunRPC]
    void RPC_StopDance()
    {
        if (anim != null)
        {
            anim.SetBool(dance1Param, false);
            anim.SetBool(dance2Param, false);
        }
    }

    void Move()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        Vector3 moveDir = new Vector3(horizontal, 0f, vertical).normalized;

        Transform refT = (cameraHolder != null) ? cameraHolder : transform;
        float yaw = refT.eulerAngles.y;

        if (moveDir.sqrMagnitude > 0.01f)
        {
            if (Body != null)
            {
                float relativeAngle = Mathf.Atan2(horizontal, vertical) * Mathf.Rad2Deg + angleOffset;
                Quaternion targetRot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, relativeAngle, 0f);
                Body.rotation = Quaternion.Slerp(Body.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }

            if (anim != null) anim.SetBool("Running", true);
        }
        else
        {
            if (Body != null)
            {
                Quaternion targetRot = Quaternion.Euler(0f, yaw + angleOffset, 0f);
                Body.rotation = Quaternion.Slerp(Body.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }

            // 🆕 فقط وقتی در حال رقص نیستیم Running خاموش شود
            if (anim != null && !isDancing)
                anim.SetBool("Running", false);
        }

        Vector3 move = transform.right * horizontal + transform.forward * vertical;
        controller.Move(move.normalized * walkSpeed * Time.deltaTime);

        if (controller.isGrounded && verticalVelocity < 0)
            verticalVelocity = -2f;

        verticalVelocity += gravity * Time.deltaTime;
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
    }

    void Look()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        transform.Rotate(Vector3.up * mouseX);

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -70f, 70f);

        if (cameraHolder != null)
            cameraHolder.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
    }
}