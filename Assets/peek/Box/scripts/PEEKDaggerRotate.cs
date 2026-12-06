
using UnityEngine;
using UnityEngine.InputSystem;

public class PEEKDaggerRotate : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera arCamera;
    [SerializeField] private Collider targetCollider;

    [Header("Rotation Settings")]
    [SerializeField] private float rotationSpeed = 0.25f;

    private bool isDragging;
    private Vector2 lastPointerPosition;

    private void Awake()
    {
        if (arCamera == null)
            arCamera = Camera.main;

        if (targetCollider == null)
            targetCollider = GetComponent<Collider>();
    }

    private void Update()
    {
        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;

            if (touch.press.wasPressedThisFrame)
            {
                BeginDrag(touch.position.ReadValue());
                return;
            }

            if (touch.press.isPressed && isDragging)
            {
                RotateObject(touch.position.ReadValue());
                return;
            }

            if (touch.press.wasReleasedThisFrame)
            {
                isDragging = false;
                return;
            }
        }

        if (Mouse.current == null)
            return;

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            BeginDrag(mousePosition);
        }
        else if (
            Mouse.current.leftButton.isPressed && isDragging)
        {
            RotateObject(mousePosition);
        }
        else if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            isDragging = false;
        }
    }

    private void BeginDrag(Vector2 position)
    {
        if (arCamera == null || targetCollider == null)
            return;

        Ray ray = arCamera.ScreenPointToRay(position);

        if (targetCollider.Raycast(
            ray, out RaycastHit hit, 100f))
        {
            isDragging = true;
            lastPointerPosition = position;
        }
    }

    private void RotateObject(Vector2 position)
    {
        Vector2 delta = position - lastPointerPosition;
        lastPointerPosition = position;

        transform.Rotate(
            arCamera.transform.up,
            -delta.x * rotationSpeed,
            Space.World
        );

        transform.Rotate(
            arCamera.transform.right,
            delta.y * rotationSpeed,
            Space.World
        );
    }
}
