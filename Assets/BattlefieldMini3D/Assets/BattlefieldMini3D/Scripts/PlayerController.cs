using UnityEngine;

/// <summary>
/// Gerakan pemain: WASD jalan, Shift lari, Spasi lompat.
/// Badan pemain selalu menghadap arah kamera (gaya Third Person Shooter).
/// Pasang di GameObject Player (bersama CharacterController, Health, Weapon).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Referensi")]
    public ThirdPersonCamera cameraRig;

    [Header("Gerakan")]
    public float walkSpeed = 4.5f;
    public float runSpeed = 7.5f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;
    public float turnSmooth = 15f;

    public bool IsRunning { get; private set; }

    CharacterController controller;
    Health health;
    float verticalVelocity;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        health = GetComponent<Health>();
    }

    void Update()
    {
        if (!GameManager.Playing) return;
        if (health != null && health.IsDead) return;

        bool active = GameManager.InputActive;

        float h = active ? Input.GetAxisRaw("Horizontal") : 0f;
        float v = active ? Input.GetAxisRaw("Vertical") : 0f;

        float yaw = cameraRig != null ? cameraRig.Yaw : transform.eulerAngles.y;

        // Badan menghadap arah kamera
        Quaternion targetRot = Quaternion.Euler(0f, yaw, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-turnSmooth * Time.deltaTime));

        // Arah gerak relatif terhadap kamera
        Vector3 input = new Vector3(h, 0f, v);
        if (input.sqrMagnitude > 1f) input.Normalize();
        Vector3 move = Quaternion.Euler(0f, yaw, 0f) * input;

        IsRunning = active && Input.GetKey(KeyCode.LeftShift) && input.sqrMagnitude > 0.01f;
        float speed = IsRunning ? runSpeed : walkSpeed;

        // Lompat & gravitasi
        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;

        if (controller.isGrounded && active && Input.GetKeyDown(KeyCode.Space))
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = move * speed;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }
}
