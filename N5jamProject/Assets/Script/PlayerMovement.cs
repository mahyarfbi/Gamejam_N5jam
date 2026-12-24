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

    private CharacterController controller;

    private float verticalVelocity;
    private float xRotation;
    public PhotonView pv;
    void Start()
    {
        controller = GetComponent<CharacterController>();

      //  Cursor.lockState = CursorLockMode.Locked;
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
        float mouseY = Input.GetAxis("Mouse Y") * Time.deltaTime * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -70, 70);

        cameraHolder.localRotation = Quaternion.Euler(xRotation, 0f, 0);
    }

}
