using UnityEngine.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class PeekDistanceReveal : MonoBehaviour
{
    [SerializeField] private GameObject hiddenContent;
    [SerializeField] private float openDistance = 0.8f;
    [SerializeField] private float closeDistance = 1.0f;

    // 运行时可在 Inspector 查看。
    [SerializeField] private float currentDistance;
    [SerializeField] private bool isOpen;

    private Transform viewer;
    private ARAnchor trackedAnchor;

    private void Awake()
    {
        SetOpen(false);
    }

    public void Initialize(Camera arCamera, ARAnchor anchor = null)
    {
        viewer = arCamera != null ? arCamera.transform : null;
        trackedAnchor = anchor;
        SetOpen(false);
    }

    private void Update()
    {
        if (viewer == null || hiddenContent == null)
            return;

        // 跟踪不可靠时，先关闭内容。
        if (ARSession.state != ARSessionState.SessionTracking ||
    trackedAnchor == null ||
    trackedAnchor.trackingState != TrackingState.Tracking)
        {
            SetOpen(false);
            return;
        }

        currentDistance = Vector3.Distance(
            viewer.position, transform.position);

        if (!isOpen && currentDistance <= openDistance)
        {
            SetOpen(true);
            Debug.Log("靠近墙缝：内容开启");
        }
        else if (isOpen && currentDistance >= closeDistance)
        {
            SetOpen(false);
            Debug.Log("离开墙缝：内容关闭");
        }
    }

    private void SetOpen(bool open)
    {
        isOpen = open;

        if (hiddenContent != null)
            hiddenContent.SetActive(open);
    }

    private void OnValidate()
    {
        openDistance = Mathf.Max(0.05f, openDistance);
        closeDistance = Mathf.Max(
            openDistance + 0.05f, closeDistance);
    }
}