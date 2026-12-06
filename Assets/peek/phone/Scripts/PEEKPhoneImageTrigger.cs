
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

    private ARTrackedImage currentTarget;
    private Vector3 exitCameraForward;
    private float lookAwayTimer;

    private void Awake()
    {
        if (arCamera == null)
            arCamera = Camera.main;

        // The AR experience starts without phone UI.
        if (phoneUIRoot != null)
            phoneUIRoot.SetActive(false);
    }

    private void OnEnable()
    {
        if (imageManager == null)
            return;

        imageManager.trackablesChanged.AddListener(
            OnImagesChanged
        );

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
    }

    private void OnImagesChanged(
        ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        foreach (var image in args.added)
        {
            CacheImage(image);
        }

        foreach (var image in args.updated)
        {
            CacheImage(image);
        }

        foreach (var removed in args.removed)
        {
            if (currentTarget != null &&
                removed.Key == currentTarget.trackableId)
            {
                currentTarget = null;
            }
        }
    }

    private void CacheImage(ARTrackedImage image)
    {
        if (image == null)
            return;

        if (image.referenceImage.name != targetImageName)
            return;

        currentTarget = image;
    }

    private void Update()
    {
        if (arCamera == null)
            arCamera = Camera.main;

        if (imageManager == null ||
            arCamera == null ||
            phoneUIRoot == null ||
            phoneUIManager == null)
        {
            status = "MISSING REFERENCES";
            return;
        }

        // Detect when the existing swipe-exit script
        // closes the phone UI.
        if (phoneOpened && !phoneUIRoot.activeSelf)
        {
            phoneOpened = false;
            waitingForLookAway = true;

            exitCameraForward = arCamera.transform.forward;

            detectionTimer = 0f;
            lookAwayTimer = 0f;

            Debug.Log(
                "PEEK: Phone closed. Turn camera away to rearm."
            );
        }

        // Do not interrupt the phone experience.
        if (phoneUIRoot.activeSelf)
        {
            phoneOpened = true;
            status = "PHONE EXPERIENCE ACTIVE";
            return;
        }

        // After exiting, require the viewer
        // to turn away before scanning again.
        if (waitingForLookAway)
        {
            float angle = Vector3.Angle(
                exitCameraForward,
                arCamera.transform.forward
            );

            if (angle >= turnAwayDegrees)
                lookAwayTimer += Time.deltaTime;
            else
                lookAwayTimer = 0f;

            status = "TURN CAMERA AWAY TO REARM";

            if (lookAwayTimer >= turnAwaySeconds)
            {
                waitingForLookAway = false;
                detectionTimer = 0f;

                status = "READY TO SCAN AGAIN";

                Debug.Log(
                    "PEEK: Phone tracking rearmed."
                );
            }

            return;
        }

        bool targetVisible = IsTargetVisible();

        if (!targetVisible)
        {
            detectionTimer = 0f;
            status = "SEARCHING FOR PHONE";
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
            return false;

        if (currentTarget.trackingState !=
            TrackingState.Tracking)
        {
            return false;
        }

        // Check whether the tracked image's center
        // is inside the camera's current view.
        Vector3 viewport = arCamera.WorldToViewportPoint(
            currentTarget.transform.position
        );

        return viewport.z > 0f &&
               viewport.x >= 0f &&
               viewport.x <= 1f &&
               viewport.y >= 0f &&
               viewport.y <= 1f;
    }

    private void OpenPhone()
    {
        detectionTimer = 0f;

        // Always begin from the lock screen.
        phoneUIManager.OpenPage(0);

        phoneUIRoot.SetActive(true);
        phoneOpened = true;

        status = "PHONE OPENED";

        Debug.Log(
            "PEEK: Phone detected. Opening LockPage."
        );
    }
}
