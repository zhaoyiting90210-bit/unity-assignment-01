
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class PEEKBoxImageTrigger : MonoBehaviour
{
    [Header("AR Tracking")]
    [SerializeField]
    private ARTrackedImageManager imageManager;

    [Header("Box Sequence")]
    [SerializeField]
    private GameObject boxSequenceRoot;

    [SerializeField]
    private string targetImageName = "BoxTop_Tracking";

    [Header("Model Alignment")]
    [SerializeField]
    private Vector3 localPositionOffset = Vector3.zero;

    [SerializeField]
    private Vector3 localRotationOffset = Vector3.zero;

    [Header("Debug")]
    [SerializeField]
    private bool enableDebugLogs = true;

    private ARTrackedImage currentBoxImage;

    private TrackableId lastLoggedTrackableId;
    private TrackingState lastLoggedState;
    private bool hasLoggedState = false;

    private void Awake()
    {
        SetBoxVisible(false);
    }

    private void OnEnable()
    {
        if (imageManager == null)
        {
            Debug.LogError(
                "[PEEK Box] AR Tracked Image Manager is missing!",
                this
            );
            return;
        }

        imageManager.trackablesChanged.AddListener(OnChanged);

        if (enableDebugLogs)
        {
            Debug.Log("[PEEK Box] Image tracking listener registered.");
        }
    }

    private void OnDisable()
    {
        if (imageManager != null)
        {
            imageManager.trackablesChanged.RemoveListener(OnChanged);
        }

        currentBoxImage = null;
        SetBoxVisible(false);
        hasLoggedState = false;
    }

    private void OnChanged(
        ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        // Newly detected images
        foreach (var image in args.added)
        {
            UpdateBox(image);
        }

        // Updated tracking images
        foreach (var image in args.updated)
        {
            UpdateBox(image);
        }

        // Removed tracking images
        foreach (var removed in args.removed)
        {
            if (currentBoxImage != null &&
                removed.Key == currentBoxImage.trackableId)
            {
                if (enableDebugLogs)
                {
                    Debug.Log("[PEEK Box] Target image removed.");
                }

                currentBoxImage = null;
                SetBoxVisible(false);
                hasLoggedState = false;
            }
        }
    }

    private void UpdateBox(ARTrackedImage image)
    {
        if (image == null)
            return;

        // Only detect the assigned reference image
        if (image.referenceImage.name != targetImageName)
            return;

        currentBoxImage = image;

        bool isTracking =
            image.trackingState == TrackingState.Tracking;

        // Log only when the tracking state changes
        if (enableDebugLogs &&
            (!hasLoggedState ||
             lastLoggedTrackableId != image.trackableId ||
             lastLoggedState != image.trackingState))
        {
            Debug.Log(
                "[PEEK Box] Image: " +
                image.referenceImage.name +
                " | Tracking State: " +
                image.trackingState
            );

            lastLoggedTrackableId = image.trackableId;
            lastLoggedState = image.trackingState;
            hasLoggedState = true;
        }

        if (boxSequenceRoot == null)
        {
            Debug.LogError(
                "[PEEK Box] Box Sequence Root is missing!",
                this
            );
            return;
        }

        // Hide the model when tracking is lost
        if (!isTracking)
        {
            SetBoxVisible(false);
            return;
        }

        // Calculate model position
        Vector3 targetPosition =
            image.transform.TransformPoint(localPositionOffset);

        // Calculate model rotation
        Quaternion targetRotation =
            image.transform.rotation *
            Quaternion.Euler(localRotationOffset);

        // Update model transform
        boxSequenceRoot.transform.SetPositionAndRotation(
            targetPosition,
            targetRotation
        );

        // Show the box sequence
        SetBoxVisible(true);
    }

    private void SetBoxVisible(bool visible)
    {
        if (boxSequenceRoot != null &&
            boxSequenceRoot.activeSelf != visible)
        {
            boxSequenceRoot.SetActive(visible);
        }
    }
}
