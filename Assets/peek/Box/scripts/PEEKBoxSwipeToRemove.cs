
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PEEKBoxSwipeToRemove : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera arCamera;
    [SerializeField] private Collider sealCollider;
    [SerializeField] private GameObject nextStage;

    [Header("Swipe Settings")]
    [SerializeField] private float swipeThreshold = 0.12f;

    [Header("Peel Animation")]
    [SerializeField] private float peelDuration = 0.45f;
    [SerializeField] private float peelOutDistance = 0.25f;
    [SerializeField] private float fallDistance = 0.4f;
    [SerializeField] private float peelRotation = 110f;

    private bool isDragging;
    private bool isRemoved;

    private Vector2 startPointerPosition;

    private Vector3 startWorldPosition;
    private Quaternion startWorldRotation;

    private Vector3 startHitPoint;
    private Vector3 dragDirectionWorld;

    private Plane dragPlane;

    private void Awake()
    {
        if (arCamera == null)
            arCamera = Camera.main;

        if (sealCollider == null)
            sealCollider = GetComponentInChildren<Collider>(true);
    }

    private void Update()
    {
        if (isRemoved)
            return;

        if (!TryGetPointer(
            out Vector2 position,
            out bool down,
            out bool held,
            out bool up))
            return;

        if (down)
            BeginDrag(position);

        if (isDragging && held)
            UpdateDrag(position);

        if (isDragging && up)
            EndDrag(position);
    }

    private bool TryGetPointer(
        out Vector2 position,
        out bool down,
        out bool held,
        out bool up)
    {
        position = Vector2.zero;
        down = false;
        held = false;
        up = false;

        // Mouse input - Unity Editor
        if (Mouse.current != null)
        {
            var mouse = Mouse.current;

            bool active =
                mouse.leftButton.isPressed ||
                mouse.leftButton.wasPressedThisFrame ||
                mouse.leftButton.wasReleasedThisFrame;

            if (active)
            {
                position = mouse.position.ReadValue();
                down = mouse.leftButton.wasPressedThisFrame;
                held = mouse.leftButton.isPressed;
                up = mouse.leftButton.wasReleasedThisFrame;

                return true;
            }
        }

        // Touch input - iPhone
        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;

            bool active =
                touch.press.isPressed ||
                touch.press.wasPressedThisFrame ||
                touch.press.wasReleasedThisFrame;

            if (active)
            {
                position = touch.position.ReadValue();
                down = touch.press.wasPressedThisFrame;
                held = touch.press.isPressed;
                up = touch.press.wasReleasedThisFrame;

                return true;
            }
        }

        return false;
    }

    private void BeginDrag(Vector2 position)
    {
        if (arCamera == null || sealCollider == null)
            return;

        Ray ray = arCamera.ScreenPointToRay(position);

        // Directly test the seal collider.
        // Other colliders will not block this test.
        if (!sealCollider.Raycast(ray, out RaycastHit hit, 100f))
            return;

        isDragging = true;

        startPointerPosition = position;

        startWorldPosition = transform.position;
        startWorldRotation = transform.rotation;

        startHitPoint = hit.point;

        dragPlane = new Plane(
            sealCollider.transform.forward,
            hit.point
        );

        dragDirectionWorld = transform.right;
    }

    private bool TryGetWorldPoint(
        Vector2 screenPosition,
        out Vector3 worldPoint)
    {
        worldPoint = Vector3.zero;

        if (arCamera == null)
            return false;

        Ray ray = arCamera.ScreenPointToRay(screenPosition);

        if (dragPlane.Raycast(ray, out float distance))
        {
            worldPoint = ray.GetPoint(distance);
            return true;
        }

        return false;
    }

    private void UpdateDrag(Vector2 position)
    {
        if (!TryGetWorldPoint(position, out Vector3 currentPoint))
            return;

        Vector3 delta = currentPoint - startHitPoint;

        delta = Vector3.ProjectOnPlane(
            delta,
            dragPlane.normal
        );

        // Follow the actual dragging direction.
        transform.position = startWorldPosition + delta;

        if (delta.sqrMagnitude > 0.0001f)
            dragDirectionWorld = delta.normalized;
    }

    private void EndDrag(Vector2 position)
    {
        UpdateDrag(position);

        float screenDistance =
            Vector2.Distance(position, startPointerPosition) /
            Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height));

        isDragging = false;

        if (screenDistance >= swipeThreshold)
        {
            isRemoved = true;
            StartCoroutine(PeelAndRemove());
        }
        else
        {
            StartCoroutine(ReturnToStart());
        }
    }

    private IEnumerator ReturnToStart()
    {
        Vector3 currentPosition = transform.position;
        Quaternion currentRotation = transform.rotation;

        float elapsed = 0f;
        float duration = 0.2f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            transform.position = Vector3.Lerp(
                currentPosition,
                startWorldPosition,
                t
            );

            transform.rotation = Quaternion.Slerp(
                currentRotation,
                startWorldRotation,
                t
            );

            yield return null;
        }

        transform.position = startWorldPosition;
        transform.rotation = startWorldRotation;
    }

    private IEnumerator PeelAndRemove()
    {
        Vector3 startPosition = transform.position;
        Quaternion startRotation = transform.rotation;

        Vector3 direction = Vector3.ProjectOnPlane(
            dragDirectionWorld,
            dragPlane.normal
        ).normalized;

        if (direction.sqrMagnitude < 0.001f)
            direction = transform.right;

        Vector3 rotationAxis = Vector3.Cross(
            direction,
            dragPlane.normal
        ).normalized;

        if (rotationAxis.sqrMagnitude < 0.001f)
            rotationAxis = transform.up;

        Vector3 endPosition =
            startPosition +
            direction * peelOutDistance +
            Vector3.down * fallDistance;

        Quaternion endRotation =
            Quaternion.AngleAxis(
                -peelRotation,
                rotationAxis
            ) * startRotation;

        float elapsed = 0f;

        while (elapsed < peelDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / peelDuration);

            float eased = 1f - Mathf.Pow(1f - t, 3f);

            transform.position = Vector3.Lerp(
                startPosition,
                endPosition,
                eased
            );

            transform.rotation = Quaternion.Slerp(
                startRotation,
                endRotation,
                eased
            );

            yield return null;
        }

        transform.position = endPosition;
        transform.rotation = endRotation;

        // Activate the next stage first.
        if (nextStage != null)
            nextStage.SetActive(true);

        // Hide the entire seal, including its text.
        gameObject.SetActive(false);
    }
}
