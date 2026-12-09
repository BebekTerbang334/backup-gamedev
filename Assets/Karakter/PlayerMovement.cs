using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float turnSpeed = 10f;
    public float gravity = -9.81f;

    CharacterController controller;
    Animator animator;
    float verticalVelocity;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        // Input WASD / panah
        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1;
        input = Vector2.ClampMagnitude(input, 1f);

        // Arah gerak mengikuti arah kamera
        Transform cam = Camera.main.transform;
        Vector3 forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
        Vector3 move = forward * input.y + right * input.x;

        // Tahan Shift untuk lari
        bool running = kb.leftShiftKey.isPressed;
        float speed = move.magnitude * (running ? runSpeed : walkSpeed);

        // Putar karakter ke arah gerak
        if (move.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        // Gravitasi
        if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = move.normalized * speed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        // Kirim kecepatan ke Animator (idle / walk / lari)
        animator.SetFloat("Speed", speed, 0.1f, Time.deltaTime);
    }
}