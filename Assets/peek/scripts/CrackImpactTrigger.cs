
using UnityEngine;

public class CrackImpactTrigger : MonoBehaviour
{
    [Header("References")]
    public Transform crackAnchor;
    public AudioSource impactSource;
    public AudioSource childCrySource;

    [Header("Impact Trigger")]
    public float triggerDistance = 0.45f;
    public float requiredLookTime = 2f;

    [Header("Child Cry Reaction")]
    [Range(0f, 1f)]
    public float quietCryVolume = 0.18f;

    [Range(0f, 1f)]
    public float loudCryVolume = 0.40f;

    public float cryDelayAfterImpact = 0.5f;
    public float cryFadeDuration = 2.5f;

    [Header("Runtime Debug")]
    [SerializeField] private float currentDistance;
    [SerializeField] private float observationTime;
    [SerializeField] private bool hasPlayed;
    [SerializeField] private float reactionElapsed;
    [SerializeField] private float currentCryVolume;

    void Awake()
    {
        ResetChildCryVolume();
    }

    void Update()
    {
        // Before Impact: detect observation time.
        if (!hasPlayed)
        {
            CheckImpactTrigger();
        }
        else
        {
            // After Impact: gradually increase crying.
            UpdateChildCry();
        }
    }

    void CheckImpactTrigger()
    {
        if (crackAnchor == null || impactSource == null)
            return;

        Camera cam = Camera.main;

        if (cam == null)
            return;

        currentDistance = Vector3.Distance(
            cam.transform.position,
            crackAnchor.position
        );

        if (currentDistance <= triggerDistance)
        {
            observationTime += Time.deltaTime;
        }
        else
        {
            observationTime = 0f;
        }

        if (observationTime >= requiredLookTime)
        {
            hasPlayed = true;
            reactionElapsed = 0f;

            impactSource.Play();

            Debug.Log("PEEK: Impact triggered!");
        }
    }

    void UpdateChildCry()
    {
        if (childCrySource == null)
            return;

        reactionElapsed += Time.deltaTime;

        // Wait briefly after Impact.
        if (reactionElapsed < cryDelayAfterImpact)
            return;

        float elapsed = reactionElapsed -
            cryDelayAfterImpact;

        float duration = Mathf.Max(
            0.01f,
            cryFadeDuration
        );

        float t = Mathf.Clamp01(
            elapsed / duration
        );

        // Smoothly increase crying volume.
        childCrySource.volume = Mathf.Lerp(
            quietCryVolume,
            loudCryVolume,
            t
        );

        currentCryVolume = childCrySource.volume;
    }

    void ResetChildCryVolume()
    {
        if (childCrySource != null)
        {
            childCrySource.volume = quietCryVolume;
            currentCryVolume = quietCryVolume;
        }
    }

    // Called by PeekWallPlacement after placement.
    public void ResetForNewPlacement()
    {
        observationTime = 0f;
        currentDistance = 0f;
        reactionElapsed = 0f;
        hasPlayed = false;

        if (impactSource != null)
            impactSource.Stop();

        ResetChildCryVolume();

        Debug.Log(
            "PEEK: Impact and child crying reset"
        );
    }

    void OnDisable()
    {
        // Do not reset hasPlayed here.
        // Only a new placement resets the event.
        observationTime = 0f;
    }
}
