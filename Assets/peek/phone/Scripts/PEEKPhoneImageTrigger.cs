
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class PEEKPhoneImageTrigger : MonoBehaviour
{
    [Header("AR References")]
    public ARTrackedImageManager imageManager;
    public Camera arCamera;

    [Header("Phone UI")]
    public GameObject phoneUIRoot;
    public PhoneUIManager phoneUIManager;

    [Header("Reference Image Name")]
    public string targetImageName = "PEEK_Phone_Lock";

    [Header("Detection Settings")]
    [Min(0.1f)]
    public float detectionSeconds = 0.4f;

    [Header("Re-entry Settings")]
    public float turnAwayDegrees = 30f;
    public float turnAwaySeconds = 0.5f;

    [Header("Runtime Debug")]
    [SerializeField] private string status = "Waiting";
    [SerializeField] private float detectionTimer;
    [SerializeField] private bool phoneOpened;
    [SerializeField] private bool waitingForLookAway;

    [Header("Debug Settings")]
    [SerializeField] private bool enableDebugLogs = true;

    private ARTrackedImage currentTarget;

    private Vector3 exitCameraForward;
    private float lookAwayTimer;

    private TrackableId lastLoggedTrackableId;
    private TrackingState lastLoggedTrackingState;
    private bool hasLoggedTrackingState;

    private bool missingReferencesLogged;

    private void Awake()
    {
        if (arCamera == null)
            arCamera = Camera.main;

        // Start without displaying the phone UI.
        if (phoneUIRoot != null)
        {
            phoneUIRoot.SetActive(false);
        }
        else
        {
            Debug.LogError(
                "[PEEK Phone] Phone UI Root is missing!",
                this
            );
        }
    }

    private void OnEnable()
    {
        if (imageManager == null)
        {
            Debug.LogError(
                "[PEEK Phone] AR Tracked Image Manager is missing!",
                this
            );

            return;
        }

        // Register AR Foundation 6.x image tracking event.
        imageManager.trackablesChanged.AddListener(
            OnImagesChanged
        );

        if (enableDebugLogs)
        {
            Debug.Log(
                "[PEEK Phone] Image tracking listener registered."
            );

            Debug.Log(
                "[PEEK Phone] Target Image: " + targetImageName
            );
        }

        // Check images that may already be tracked.
        foreach (var image in imageManager.trackables)
        {
            CacheImage(image);
        }
    }

    private void OnDisable()
    {
        if (imageManager != null)
        {
            imageManager.trackablesChanged.RemoveListener(
                OnImagesChanged
            );
        }

        currentTarget = null;
        hasLoggedTrackingState = false;
    }

    private void OnImagesChanged(
        ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        // Newly detected images.
        foreach (var image in args.added)
        {
            if (enableDebugLogs)
            {
                Debug.Log(
                    "[PEEK Phone] Image Added: " +
                    image.referenceImage.name
                );
            }

            CacheImage(image);
        }

        // Updated tracking images.
        foreach (var image in args.updated)
        {
            CacheImage(image);
        }

        // Removed images.
        foreach (var removed in args.removed)
        {
            if (
                (currentTarget != null &&
                 removed.Key == currentTarget.trackableId) ||
                (removed.Value != null &&
                 removed.Value.referenceImage.name == targetImageName)
            )
            {
                if (enableDebugLogs)
                {
                    Debug.Log(
                        "[PEEK Phone] Target Image Removed."
                    );
                }

                currentTarget = null;
                hasLoggedTrackingState = false;
            }
        }
    }

    private void CacheImage(ARTrackedImage image)
    {
        if (image == null)
            return;

        // Match the exact reference image name.
        if (image.referenceImage.name != targetImageName)
            return;

        currentTarget = image;

        // Only log when the tracking state changes.
        if (
            enableDebugLogs &&
            (
                !hasLoggedTrackingState ||
                lastLoggedTrackableId != image.trackableId ||
                lastLoggedTrackingState != image.trackingState
            )
        )
        {
            Debug.Log(
                "[PEEK Phone] Image: " +
                image.referenceImage.name +
                " | Tracking State: " +
                image.trackingState
            );

            lastLoggedTrackableId = image.trackableId;
            lastLoggedTrackingState = image.trackingState;
            hasLoggedTrackingState = true;
        }
    }

    private void Update()
    {
        if (arCamera == null)
            arCamera = Camera.main;

        // Check all required references.
        if (
            imageManager == null ||
            arCamera == null ||
            phoneUIRoot == null ||
            phoneUIManager == null
        )
        {
            status = "MISSING REFERENCES";

            if (!missingReferencesLogged)
            {
                Debug.LogError(
                    "[PEEK Phone] One or more references are missing!",
                    this
                );

                missingReferencesLogged = true;
            }

            return;
        }

        missingReferencesLogged = false;

        // Detect when the swipe-exit script closes the phone.
        if (phoneOpened && !phoneUIRoot.activeSelf)
        {
            phoneOpened = false;
            waitingForLookAway = true;

            exitCameraForward =
                arCamera.transform.forward;

            detectionTimer = 0f;
            lookAwayTimer = 0f;

            if (enableDebugLogs)
            {
                Debug.Log(
                    "[PEEK Phone] Phone closed. Turn camera away to rearm."
                );
            }
        }

        // Do not interrupt the phone experience.
        if (phoneUIRoot.activeSelf)
        {
            phoneOpened = true;
            status = "PHONE EXPERIENCE ACTIVE";
            return;
        }

        // Require the viewer to turn away before scanning again.
        if (waitingForLookAway)
        {
            float angle = Vector3.Angle(
                exitCameraForward,
                arCamera.transform.forward
            );

            if (angle >= turnAwayDegrees)
            {
                lookAwayTimer += Time.deltaTime;
            }
            else
            {
                lookAwayTimer = 0f;
            }

            status = "TURN CAMERA AWAY TO REARM";

            if (lookAwayTimer >= turnAwaySeconds)
            {
                waitingForLookAway = false;
                detectionTimer = 0f;

                status = "READY TO SCAN AGAIN";

                if (enableDebugLogs)
                {
                    Debug.Log(
                        "[PEEK Phone] Tracking rearmed."
                    );
                }
            }

            return;
        }

        // Check target visibility and tracking state.
        bool targetVisible = IsTargetVisible();

        if (!targetVisible)
        {
            detectionTimer = 0f;
            return;
        }

        // Require stable detection before opening.
        detectionTimer += Time.deltaTime;

        status = "PHONE IMAGE DETECTED";

        if (detectionTimer >= detectionSeconds)
        {
            OpenPhone();
        }
    }

    private bool IsTargetVisible()
    {
        if (currentTarget == null)
        {
            status = "SEARCHING FOR PHONE IMAGE";
            return false;
        }

        // Check AR tracking state.
        if (
            currentTarget.trackingState !=
            TrackingState.Tracking
        )
        {
            status =
                "IMAGE FOUND: " +
                currentTarget.trackingState;

            return false;
        }

        // Convert tracked image position to camera viewport.
        Vector3 viewport =
            arCamera.WorldToViewportPoint(
                currentTarget.transform.position
            );

        if (viewport.z <= 0f)
        {
            status = "IMAGE TRACKED BUT BEHIND CAMERA";
            return false;
        }

        if (
            viewport.x < 0f ||
            viewport.x > 1f ||
            viewport.y < 0f ||
            viewport.y > 1f
        )
        {
            status = "IMAGE TRACKED BUT OUTSIDE CAMERA VIEW";
            return false;
        }

        return true;
    }

    private void OpenPhone()
    {
        detectionTimer = 0f;

        // Activate the UI first so its Awake/OnEnable
        // methods can initialize before opening the lock screen.
        phoneUIRoot.SetActive(true);

        // Always begin from the lock screen.
        phoneUIManager.OpenPage(0);

        phoneOpened = true;

        status = "PHONE OPENED";

        if (enableDebugLogs)
        {
            Debug.Log(
                "[PEEK Phone] Phone detected. Opening LockPage."
            );
        }
    }
}
