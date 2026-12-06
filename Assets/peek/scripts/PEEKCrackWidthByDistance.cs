
using UnityEngine;

public class PEEKCrackWidthByDistance : MonoBehaviour
{
    [Header("Crack References")]
    public Transform crackAperture;
    public Transform crackFrame;
    public Transform crackCenter;

    [Header("Manual Test")]
    public bool useManualDistance = true;

    [Range(0f, 3f)]
    public float manualDistance = 1f;

    [Header("Distance Settings")]
    public float nearDistance = 0.35f;
    public float farDistance = 1.0f;

    [Header("Crack Width")]
    [Range(0.1f, 1f)]
    public float minimumWidth = 0.4f;

    [Range(0.1f, 2f)]
    public float maximumWidth = 1f;

    [Header("Animation")]
    public float smoothSpeed = 6f;

    [Header("Runtime Debug")]
    [SerializeField] private float currentDistance;
    [SerializeField] private float currentWidth;
    [SerializeField] private float apertureScaleX;
    [SerializeField] private float frameScaleX;

    private Vector3 originalApertureScale;
    private Vector3 originalFrameScale;
    private Camera viewerCamera;

    void Awake()
    {
        if (crackAperture == null || crackFrame == null)
        {
            Debug.LogError(
                "PEEK: Crack Aperture or Frame is missing."
            );

            enabled = false;
            return;
        }

        originalApertureScale =
            crackAperture.localScale;

        originalFrameScale =
            crackFrame.localScale;

        currentWidth = minimumWidth;

        ApplyWidth(currentWidth);
    }

    void Update()
    {
        if (useManualDistance)
        {
            currentDistance = manualDistance;
        }
        else
        {
            if (viewerCamera == null)
                viewerCamera = Camera.main;

            if (viewerCamera == null || crackCenter == null)
                return;

            currentDistance = Vector3.Distance(
                viewerCamera.transform.position,
                crackCenter.position
            );
        }

        float range = Mathf.Max(
            0.01f,
            farDistance - nearDistance
        );

        float t = Mathf.Clamp01(
            (farDistance - currentDistance) / range
        );

        // Make opening movement smoother.
        t = Mathf.SmoothStep(0f, 1f, t);

        float targetWidth = Mathf.Lerp(
            minimumWidth,
            maximumWidth,
            t
        );

        float smooth = 1f - Mathf.Exp(
            -smoothSpeed * Time.deltaTime
        );

        currentWidth = Mathf.Lerp(
            currentWidth,
            targetWidth,
            smooth
        );

        ApplyWidth(currentWidth);
    }

    void ApplyWidth(float width)
    {
        Vector3 apertureScale = originalApertureScale;
        apertureScale.x *= width;

        crackAperture.localScale = apertureScale;

        Vector3 frameScale = originalFrameScale;
        frameScale.x *= width;

        crackFrame.localScale = frameScale;

        apertureScaleX = apertureScale.x;
        frameScaleX = frameScale.x;
    }
}
