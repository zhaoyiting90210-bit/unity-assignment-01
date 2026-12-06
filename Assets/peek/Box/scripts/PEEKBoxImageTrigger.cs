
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

    private ARTrackedImage currentBoxImage;

    private void Awake()
    {
        if (boxSequenceRoot != null)
        {
            boxSequenceRoot.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (imageManager != null)
        {
            imageManager.trackablesChanged.AddListener(OnChanged);
        }
    }

    private void OnDisable()
    {
        if (imageManager != null)
        {
            imageManager.trackablesChanged.RemoveListener(OnChanged);
        }
    }

    private void OnChanged(
        ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        foreach (var image in args.added)
        {
            UpdateBox(image);
        }

        foreach (var image in args.updated)
        {
            UpdateBox(image);
        }

        foreach (var removed in args.removed)
        {
            if (currentBoxImage != null &&
                removed.Value.trackableId ==
                currentBoxImage.trackableId)
            {
                currentBoxImage = null;
                boxSequenceRoot.SetActive(false);
            }
        }
    }

    private void UpdateBox(ARTrackedImage image)
    {
        if (image.referenceImage.name != targetImageName)
            return;

        currentBoxImage = image;

        bool tracking =
            image.trackingState == TrackingState.Tracking;

        if (boxSequenceRoot == null)
            return;

        boxSequenceRoot.SetActive(tracking);

        if (!tracking)
            return;

        boxSequenceRoot.transform.position =
            image.transform.TransformPoint(localPositionOffset);

        boxSequenceRoot.transform.rotation =
            image.transform.rotation *
            Quaternion.Euler(localRotationOffset);
    }
}
