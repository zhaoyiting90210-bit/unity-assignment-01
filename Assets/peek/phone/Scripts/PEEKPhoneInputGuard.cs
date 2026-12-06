
using UnityEngine;

public class PEEKPhoneInputGuard : MonoBehaviour
{
    [Header("References")]
    public GameObject phoneUIRoot;

    [Tooltip("Only assign the Crack placement script.")]
    public MonoBehaviour crackPlacementScript;

    [Header("Runtime Debug")]
    [SerializeField] private bool phoneModeActive;
    [SerializeField] private string status;

    private bool lastPhoneState;
    private bool previousPlacementState;
    private bool hasSavedState;

    private void Start()
    {
        lastPhoneState = false;

        if (phoneUIRoot != null &&
            phoneUIRoot.activeInHierarchy)
        {
            EnterPhoneMode();
            lastPhoneState = true;
        }
    }

    private void LateUpdate()
    {
        if (phoneUIRoot == null ||
            crackPlacementScript == null)
        {
            status = "MISSING REFERENCES";
            return;
        }

        bool isPhoneOpen =
            phoneUIRoot.activeInHierarchy;

        if (isPhoneOpen != lastPhoneState)
        {
            if (isPhoneOpen)
                EnterPhoneMode();
            else
                ExitPhoneMode();

            lastPhoneState = isPhoneOpen;
        }

        phoneModeActive = isPhoneOpen;

        status = isPhoneOpen
            ? "PHONE MODE - CRACK INPUT PAUSED"
            : "AR MODE";
    }

    private void EnterPhoneMode()
    {
        previousPlacementState =
            crackPlacementScript.enabled;

        hasSavedState = true;

        crackPlacementScript.enabled = false;

        Debug.Log(
            "PEEK: Crack placement input paused."
        );
    }

    private void ExitPhoneMode()
    {
        if (hasSavedState)
        {
            crackPlacementScript.enabled =
                previousPlacementState;

            hasSavedState = false;
        }

        Debug.Log(
            "PEEK: Previous AR input state restored."
        );
    }
}
