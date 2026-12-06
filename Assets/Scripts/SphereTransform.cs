using UnityEngine;
using UnityEngine.InputSystem;

public class SphereTransform : MonoBehaviour
{
    [Header("Breathing Settings")]
    [Tooltip("Speed of the pulse/breathing animation")]
    public float pulseSpeed = 3.0f;

    [Tooltip("How much the sphere expands during breathing")]
    public float pulseAmount = 0.5f;

    [Tooltip("Speed at which the color changes while held")]
    public float colorChangeSpeed = 0.5f;

    private Vector3 currentBaseScale;
    private Renderer sphereRenderer;
    private Material sphereMaterial;
    private bool isHolding = false;
    private float holdTimer = 0f;

    private void Awake()
    {
        currentBaseScale = transform.localScale;
        sphereRenderer = GetComponent<Renderer>();

        if (sphereRenderer != null)
        {
            // Instantiate material instance to avoid modifying project asset files
            sphereMaterial = sphereRenderer.material;
        }
    }

    private void Update()
    {
        HandleHoldInteraction();
    }

    private void HandleHoldInteraction()
    {
        // Check if user is actively touching or holding the screen/mouse
        if (IsPressHeld(out Vector2 pointerPosition))
        {
            Ray ray = Camera.main.ScreenPointToRay(pointerPosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                // Verify raycast hits THIS sphere instance
                if (hit.transform == this.transform)
                {
                    isHolding = true;
                    holdTimer += Time.deltaTime;

                    // 1. Expand / Breathing scale transformation relative to current scale
                    float scaleFactor = 1f + Mathf.Sin(holdTimer * pulseSpeed) * pulseAmount;
                    transform.localScale = currentBaseScale * scaleFactor;

                    // 2. Smooth Rainbow Color Shifting (HSV)
                    if (sphereMaterial != null)
                    {
                        float hue = Mathf.Repeat(holdTimer * colorChangeSpeed, 1f);
                        sphereMaterial.color = Color.HSVToRGB(hue, 0.85f, 1f);
                    }

                    return;
                }
            }
        }

        // When released or pointer moves off, lock in the current scale
        if (isHolding)
        {
            SaveCurrentState();
        }
    }

    private void SaveCurrentState()
    {
        isHolding = false;
        holdTimer = 0f;

        // Lock in the newly expanded size as the base scale for future holds
        currentBaseScale = transform.localScale;
    }

    private bool IsPressHeld(out Vector2 position)
    {
        position = Vector2.zero;

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            position = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            position = Mouse.current.position.ReadValue();
            return true;
        }

        return false;
    }

    private void OnDestroy()
    {
        // Clean up material instance to prevent memory leaks
        if (sphereMaterial != null)
        {
            Destroy(sphereMaterial);
        }
    }
}