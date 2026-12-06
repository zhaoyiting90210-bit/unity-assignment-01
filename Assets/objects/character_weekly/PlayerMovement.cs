using UnityEngine;
using UnityEngine.InputSystem; // Required for the New Input System

public class PlayerMovement : MonoBehaviour
{
    public float speed = 10f;
    public float jumpForce = 5f;
    public float mouseSensitivity = 0.5f; // Controls how fast the camera turns
    public bool isWalking;
    public GameObject CameraMount;
    
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        
        // Locks the mouse cursor to the center of the game window and hides it
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        // Check if a keyboard is connected and if spacebar was pressed this frame
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }

        // Mouse look logic (Left/Right rotation)
        if (Mouse.current != null)
        {
            // Read the raw mouse delta movement on the X axis
            float mouseX = Mouse.current.delta.x.ReadValue() * mouseSensitivity;
            float mouseY = Mouse.current.delta.y.ReadValue() * mouseSensitivity;
            // Rotate the character around its Y (Up) axis
            transform.Rotate(Vector3.up * mouseX);
            CameraMount.transform.Rotate(Vector3.left * mouseY);
        }
    }

    void FixedUpdate()
    {
        float moveX = 0f;
        float moveZ = 0f;

        // Read WASD key states directly
        if (Keyboard.current != null)
        {
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveX += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveX -= 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveZ += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveZ -= 1f;
        }

        // Determine if the player is walking (true if moving, false if stationary)
        isWalking = (moveX != 0f || moveZ != 0f);

        // Calculate movement relative to where the character is currently looking
        Vector3 movement = (transform.right * moveX) + (transform.forward * moveZ);
        
        // .normalized ensures diagonal movement isn't accidentally faster
        rb.AddForce(movement.normalized * speed);
    }
}