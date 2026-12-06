
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class PeekNearWallGuard : MonoBehaviour
{
    [Header("References")]
    public Transform hiddenContent;
    public Transform portalVisual;
    public Camera arCamera;

    [Header("Near Wall Limits")]
    [Min(0f)]
    public float hideDistance = 0.10f;

    [Min(0f)]
    public float restoreDistance = 0.18f;

    [Header("Runtime Debug")]
    [SerializeField] private float signedWallDistance;
    [SerializeField] private bool tooClose;
    [SerializeField] private string status;

    private ARAnchor wallAnchor;

    private Renderer[] controlledRenderers;
    private bool[] originalForceRenderingOff;

    void Awake()
    {
        List<Renderer> renderers = new List<Renderer>();

        if (hiddenContent != null)
        {
            renderers.AddRange(
                hiddenContent.GetComponentsInChildren<Renderer>(true)
            );
        }

        if (portalVisual != null)
        {
            renderers.AddRange(
                portalVisual.GetComponentsInChildren<Renderer>(true)
            );
        }

        controlledRenderers = renderers.ToArray();
        originalForceRenderingOff =
            new bool[controlledRenderers.Length];

        for (int i = 0; i < controlledRenderers.Length; i++)
        {
            originalForceRenderingOff[i] =
                controlledRenderers[i].forceRenderingOff;
        }
    }

    void LateUpdate()
    {
        if (arCamera == null)
            arCamera = Camera.main;

        if (wallAnchor == null)
            wallAnchor = GetComponentInParent<ARAnchor>();

        if (arCamera == null || wallAnchor == null)
        {
            status = "WAITING FOR CAMERA / ANCHOR";
            return;
        }

        // Anchor forward points toward the viewer
        // according to PeekWallPlacement.
        Vector3 wallNormal = wallAnchor.transform.forward;

        Vector3 wallToCamera =
            arCamera.transform.position -
            wallAnchor.transform.position;

        // Positive = in front of wall.
        // Negative = camera passed behind wall.
        signedWallDistance = Vector3.Dot(
            wallToCamera,
            wallNormal
        );

        float hide = Mathf.Max(0f, hideDistance);
        float restore = Mathf.Max(
            hide + 0.01f,
            restoreDistance
        );

        // Hysteresis prevents rapid toggling.
        bool shouldHide = tooClose
            ? signedWallDistance < restore
            : signedWallDistance <= hide;

        if (shouldHide != tooClose)
        {
            tooClose = shouldHide;
            SetPortalRendering(!tooClose);

            Debug.Log(
                tooClose
                    ? "PEEK: Too close to the wall."
                    : "PEEK: Normal viewing restored."
            );
        }

        status = tooClose
            ? "NEAR WALL GUARD ACTIVE"
            : "NORMAL VIEWING";
    }

    void SetPortalRendering(bool visible)
    {
        for (int i = 0; i < controlledRenderers.Length; i++)
        {
            Renderer r = controlledRenderers[i];

            if (r == null)
                continue;

            r.forceRenderingOff =
                originalForceRenderingOff[i] || !visible;
        }
    }

    void OnDisable()
    {
        if (controlledRenderers == null)
            return;

        for (int i = 0; i < controlledRenderers.Length; i++)
        {
            Renderer r = controlledRenderers[i];

            if (r != null)
                r.forceRenderingOff =
                    originalForceRenderingOff[i];
        }

        tooClose = false;
    }
}
