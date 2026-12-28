using Photon.Pun;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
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

    private CharacterController controller;
    private float verticalVelocity;
    private float xRotation;

    public PhotonView pv;
    Animator anim;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        anim = GetComponentInChildren<Animator>();
        // Cursor.lockState = CursorLockMode.Locked;
        // Cursor.visible = false;
    }

    void Update()
    {
        if (pv != null && !pv.IsMine) return;

        Move();
        Look();
    }

    void Move()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        Vector3 moveDir = new Vector3(horizontal, 0f, vertical).normalized;

        // زاویه‌ی افقی دوربین/بازیکن
        Transform refT = (cameraHolder != null) ? cameraHolder : transform;
        float yaw = refT.eulerAngles.y;

        if (moveDir.sqrMagnitude > 0.01f)
        {
            // 🎯 در حال راه رفتن: بدن به سمت جهت حرکت می‌چرخد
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
            // 🆕 وقتی کلیدهای حرکت رها شد: بدن نرم به سمت جلوی دوربین برمی‌گردد
            if (Body != null)
            {
                Quaternion targetRot = Quaternion.Euler(0f, yaw + angleOffset, 0f);
                Body.rotation = Quaternion.Slerp(Body.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }

            if (anim != null) anim.SetBool("Running", false);
        }

        // حرکت نسبت به جهت فعلی بازیکن
        Vector3 move = transform.right * horizontal + transform.forward * vertical;
        controller.Move(move.normalized * walkSpeed * Time.deltaTime);

        // گرانش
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
        xRotation = Mathf.Clamp(xRotation, -70, 70);

        if (cameraHolder != null)
            cameraHolder.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
    }
}