
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(AudioLowPassFilter))]
public class CrackAudioProximity : MonoBehaviour
{
    [Header("References")]
    public Transform crackAnchor;
    public Transform testViewer;

    [Header("Manual Test")]
    public bool useManualDistance = true;

    [Range(0f, 5f)]
    public float manualDistance = 2f;

    [Header("Distance Settings")]
    public float nearDistance = 0.35f;
    public float farDistance = 0.75f;

    [Header("Volume Settings")]
    [Range(0f, 1f)]
    public float nearVolume = 0.95f;

    [Range(0f, 1f)]
    public float farVolume = 0f;

    [Header("Volume Fade Curve")]
    public AnimationCurve volumeFadeCurve =
        AnimationCurve.EaseInOut(
            0f, 1f,
            1f, 0f
        );

    [Header("Audio Clarity")]
    public float nearCutoff = 11000f;
    public float farCutoff = 450f;

    [Header("Transition")]
    [Range(0.1f, 20f)]
    public float smoothSpeed = 8f;

    [Header("Runtime Debug - Read Only")]
    [SerializeField] private int updateCount;
    [SerializeField] private float currentDistance;
    [SerializeField] private float currentVolume;
    [SerializeField] private float currentCutoff;
    [SerializeField] private float targetVolume;
    [SerializeField] private float targetCutoff;
    [SerializeField] private bool isAudioPlaying;
    [SerializeField] private string status;

    private AudioSource audioSource;
    private AudioLowPassFilter lowPass;
    private float nextPlayRetryTime;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        lowPass = GetComponent<AudioLowPassFilter>();

        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.mute = false;

        lowPass.enabled = true;
        lowPass.lowpassResonanceQ = 1f;

        // Start from silence.
        audioSource.volume = 0f;
        lowPass.cutoffFrequency = farCutoff;

        UpdateDebug();
    }

    void OnEnable()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (lowPass == null)
            lowPass = GetComponent<AudioLowPassFilter>();

        audioSource.loop = true;

        // Fade in smoothly when content appears again.
        audioSource.volume = 0f;
        lowPass.cutoffFrequency = farCutoff;

        nextPlayRetryTime = 0f;

        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }

        Debug.Log("PEEK Audio Fade Enabled");
    }

    void Update()
    {
        updateCount++;

        // Recover unexpected playback stops.
        if (!audioSource.isPlaying &&
            Time.time >= nextPlayRetryTime)
        {
            audioSource.Play();
            nextPlayRetryTime = Time.time + 1f;
        }

        float distance;

        if (useManualDistance)
        {
            distance = manualDistance;
            status = "MANUAL TEST ACTIVE";
        }
        else
        {
            Transform viewer = testViewer;

            if (viewer == null)
            {
                Camera cam = Camera.main;

                if (cam != null)
                    viewer = cam.transform;
            }

            if (viewer == null)
            {
                status = "ERROR: VIEWER NOT FOUND";
                UpdateDebug();
                return;
            }

            if (crackAnchor == null)
            {
                status = "ERROR: CRACK ANCHOR MISSING";
                UpdateDebug();
                return;
            }

            distance = Vector3.Distance(
                viewer.position,
                crackAnchor.position
            );

            status = testViewer != null
                ? "DEBUG VIEWER ACTIVE"
                : "MAIN CAMERA ACTIVE";
        }

        currentDistance = distance;

        // 0 = near, 1 = far
        float range = Mathf.Max(
            0.01f,
            farDistance - nearDistance
        );

        float normalizedDistance = Mathf.Clamp01(
            (distance - nearDistance) / range
        );

        // Curve: 1 at near, 0 at far.
        float curveValue = Mathf.Clamp01(
            volumeFadeCurve.Evaluate(
                normalizedDistance
            )
        );

        // Calculate volume using curve.
        targetVolume = Mathf.Lerp(
            farVolume,
            nearVolume,
            curveValue
        );

        // Audio clarity also changes with distance.
        targetCutoff = Mathf.Lerp(
            farCutoff,
            nearCutoff,
            curveValue
        );

        // Frame-rate independent smoothing.
        float smoothing = 1f - Mathf.Exp(
            -Mathf.Max(0.1f, smoothSpeed)
            * Time.deltaTime
        );

        // Smooth volume transition.
        audioSource.volume = Mathf.Lerp(
            audioSource.volume,
            targetVolume,
            smoothing
        );

        // Smooth clarity transition.
        lowPass.cutoffFrequency = Mathf.Lerp(
            lowPass.cutoffFrequency,
            targetCutoff,
            smoothing
        );

        UpdateDebug();
    }

    void UpdateDebug()
    {
        if (audioSource == null || lowPass == null)
            return;

        currentVolume = audioSource.volume;
        currentCutoff = lowPass.cutoffFrequency;
        isAudioPlaying = audioSource.isPlaying;
    }
}
