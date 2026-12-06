
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PEEKClothSwipeController : MonoBehaviour
{
    [Header("References")]
    public Camera arCamera;
    public Collider targetCollider;
    public PEEKClothSequenceManager sequenceManager;

    [Header("Drag Settings")]
    public bool isActiveLayer = false;
    public float dragSensitivity = 0.0025f;
    public float removeDistance = 120f;

    [Header("Peel Animation")]
    public float flyDistance = 0.25f;
    public float flyDuration = 0.25f;
    public float rotateAmount = 120f;

    private Vector3 startWorldPos;
    private Quaternion startWorldRot;

    private bool isDragging;
    private bool isRemoved;
    private bool poseCached;

    private Vector2 lastPointerPos;
    private float totalDragDistance;

    private Vector3 lastDragWorldDir = Vector3.right;

    private void Awake()
    {
        if (arCamera == null)
            arCamera = Camera.main;

        if (targetCollider == null)
            targetCollider = GetComponent<Collider>();

        CacheStartPose();
    }

    private void CacheStartPose()
    {
        startWorldPos = transform.position;
        startWorldRot = transform.rotation;
        poseCached = true;
    }

    private void Update()
    {
        if (!isActiveLayer || isRemoved)
            return;

        // iPhone / touchscreen input
        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;

            Vector2 touchPosition =
                touch.position.ReadValue();

            if (touch.press.wasPressedThisFrame)
            {
                TryBeginDrag(touchPosition);
                return;
            }

            if (touch.press.isPressed)
            {
                if (isDragging)
                    ContinueDrag(touchPosition);

                return;
            }

            if (touch.press.wasReleasedThisFrame)
            {
                if (isDragging)
                    EndDrag();

                return;
            }
        }

        // Unity Editor mouse input
        if (Mouse.current == null)
            return;

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryBeginDrag(mousePosition);
        }
        else if (
            Mouse.current.leftButton.isPressed &&
            isDragging)
        {
            ContinueDrag(mousePosition);
        }
        else if (
            Mouse.current.leftButton.wasReleasedThisFrame &&
            isDragging)
        {
            EndDrag();
        }
    }

    private void TryBeginDrag(Vector2 screenPosition)
    {
        if (arCamera == null ||
            targetCollider == null ||
            !targetCollider.enabled)
            return;

        Ray ray =
            arCamera.ScreenPointToRay(screenPosition);

        if (targetCollider.Raycast(
            ray, out RaycastHit hit, 100f))
        {
            isDragging = true;

            lastPointerPos = screenPosition;
            totalDragDistance = 0f;
            lastDragWorldDir = Vector3.zero;
        }
    }

    private void ContinueDrag(Vector2 currentPointerPos)
    {
        Vector2 delta =
            currentPointerPos - lastPointerPos;

        totalDragDistance += delta.magnitude;
        lastPointerPos = currentPointerPos;

        // Follow the user's actual drag direction.
        Vector3 move =
            (arCamera.transform.right * delta.x +
             arCamera.transform.up * delta.y)
            * dragSensitivity;

        transform.position += move;

        if (move.sqrMagnitude > 0.000001f)
        {
            lastDragWorldDir = move.normalized;

            Vector3 rotationAxis =
                Vector3.Cross(
                    arCamera.transform.forward,
                    lastDragWorldDir
                ).normalized;

            if (rotationAxis.sqrMagnitude > 0.000001f)
            {
                transform.Rotate(
                    rotationAxis,
                    delta.magnitude * 0.15f,
                    Space.World
                );
            }
        }
    }

    private void EndDrag()
    {
        isDragging = false;

        if (totalDragDistance >= removeDistance)
        {
            isRemoved = true;
            StartCoroutine(RemoveRoutine());
        }
        else
        {
            StartCoroutine(ReturnRoutine());
        }
    }

    private IEnumerator ReturnRoutine()
    {
        Vector3 fromPosition = transform.position;
        Quaternion fromRotation = transform.rotation;

        float elapsed = 0f;
        float duration = 0.2f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            transform.position = Vector3.Lerp(
                fromPosition,
                startWorldPos,
                eased
            );

            transform.rotation = Quaternion.Slerp(
                fromRotation,
                startWorldRot,
                eased
            );

            yield return null;
        }

        transform.position = startWorldPos;
        transform.rotation = startWorldRot;
    }

    private IEnumerator RemoveRoutine()
    {
        if (targetCollider != null)
            targetCollider.enabled = false;

        Vector3 fromPosition = transform.position;
        Quaternion fromRotation = transform.rotation;

        Vector3 direction =
            lastDragWorldDir.sqrMagnitude > 0.001f
            ? lastDragWorldDir
            : arCamera.transform.right;

        Vector3 targetPosition =
            fromPosition + direction * flyDistance;

        Quaternion targetRotation =
            fromRotation *
            Quaternion.Euler(0f, 0f, rotateAmount);

        float elapsed = 0f;

        while (elapsed < flyDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / flyDuration
            );

            float eased = 1f - Mathf.Pow(1f - t, 3f);

            transform.position = Vector3.Lerp(
                fromPosition,
                targetPosition,
                eased
            );

            transform.rotation = Quaternion.Slerp(
                fromRotation,
                targetRotation,
                eased
            );

            yield return null;
        }

        gameObject.SetActive(false);

        if (sequenceManager != null)
        {
            sequenceManager.NotifyLayerRemoved(this);
        }
        else
        {
            Debug.LogWarning(
                "PEEK: Cloth Sequence Manager is missing."
            );
        }
    }

    public void SetActiveLayer(bool active)
    {
        isActiveLayer = active;

        if (targetCollider != null)
            targetCollider.enabled = active;
    }

    public void ResetLayerPose()
    {
        if (!poseCached)
            CacheStartPose();

        transform.position = startWorldPos;
        transform.rotation = startWorldRot;

        isRemoved = false;
        isDragging = false;
        totalDragDistance = 0f;
        lastDragWorldDir = Vector3.right;

        gameObject.SetActive(true);

        if (targetCollider != null)
            targetCollider.enabled = false;
    }
}
