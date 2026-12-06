
using System.Collections;
using UnityEngine;

public class PEEKClothSequenceManager : MonoBehaviour
{
    [Header("Cloth Layers In Order")]
    public PEEKClothSwipeController[] clothLayers;

    [Header("Final Reveal")]
    public GameObject clothWrapped;
    public GameObject daggerRoot;

    [Header("Reveal Animation")]
    public float revealDuration = 0.8f;
    public float revealStartScale = 0.05f;
    public float revealHeight = 0.04f;

    private int currentIndex = 0;

    private Vector3 daggerOriginalScale;
    private Vector3 daggerOriginalPosition;
    private Quaternion daggerOriginalRotation;

    private void Awake()
    {
        if (daggerRoot != null)
        {
            daggerOriginalScale = daggerRoot.transform.localScale;
            daggerOriginalPosition = daggerRoot.transform.localPosition;
            daggerOriginalRotation = daggerRoot.transform.localRotation;
        }
    }

    private void Start()
    {
        SetupLayers();
    }

    public void SetupLayers()
    {
        if (clothLayers == null || clothLayers.Length != 5)
        {
            Debug.LogError("PEEK: Please assign all five cloth layers.");
            return;
        }

        for (int i = 0; i < clothLayers.Length; i++)
        {
            if (clothLayers[i] == null)
                continue;

            clothLayers[i].sequenceManager = this;
            clothLayers[i].ResetLayerPose();
            clothLayers[i].SetActiveLayer(false);
        }

        currentIndex = 0;
        clothLayers[0].SetActiveLayer(true);

        if (clothWrapped != null)
            clothWrapped.SetActive(true);

        if (daggerRoot != null)
        {
            daggerRoot.SetActive(false);
            daggerRoot.transform.localScale = daggerOriginalScale;
        }
    }

    public void NotifyLayerRemoved(
        PEEKClothSwipeController removedLayer)
    {
        if (currentIndex >= clothLayers.Length)
            return;

        if (clothLayers[currentIndex] != removedLayer)
            return;

        clothLayers[currentIndex].SetActiveLayer(false);

        currentIndex++;

        if (currentIndex < clothLayers.Length)
        {
            clothLayers[currentIndex].SetActiveLayer(true);
        }
        else
        {
            StartCoroutine(RevealDagger());
        }
    }

    private IEnumerator RevealDagger()
    {
        if (clothWrapped != null)
            clothWrapped.SetActive(false);

        if (daggerRoot == null)
        {
            Debug.LogError("PEEK: DaggerRoot is missing.");
            yield break;
        }

        daggerRoot.SetActive(true);

        Transform dagger = daggerRoot.transform;

        dagger.localScale =
            daggerOriginalScale * revealStartScale;

        dagger.localPosition =
            daggerOriginalPosition +
            Vector3.down * revealHeight;

        float elapsed = 0f;

        while (elapsed < revealDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / revealDuration
            );

            float eased = 1f - Mathf.Pow(1f - t, 3f);

            dagger.localScale = Vector3.Lerp(
                daggerOriginalScale * revealStartScale,
                daggerOriginalScale,
                eased
            );

            dagger.localPosition = Vector3.Lerp(
                daggerOriginalPosition +
                Vector3.down * revealHeight,
                daggerOriginalPosition,
                eased
            );

            dagger.localRotation = Quaternion.Slerp(
                daggerOriginalRotation *
                Quaternion.Euler(0f, -12f, 0f),
                daggerOriginalRotation,
                eased
            );

            yield return null;
        }

        dagger.localScale = daggerOriginalScale;
        dagger.localPosition = daggerOriginalPosition;
        dagger.localRotation = daggerOriginalRotation;

        Debug.Log("PEEK: Final dagger revealed.");
    }
}
