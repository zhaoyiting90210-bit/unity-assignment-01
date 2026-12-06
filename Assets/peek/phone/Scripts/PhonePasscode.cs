
using UnityEngine;
using UnityEngine.UI;

public class PhonePasscode : MonoBehaviour
{
    [Header("Passcode Settings")]
    [SerializeField] private string correctPasscode = "123456";

    [Header("Password Indicators")]
    [SerializeField] private Image[] indicators;
    [SerializeField] private Sprite emptySprite;
    [SerializeField] private Sprite filledSprite;

    [Header("Page Navigation")]
    [SerializeField] private GameObject passcodePage;
    [SerializeField] private GameObject recentlyDeletedPage;

    private string enteredCode = "";

    private void Start()
    {
        RefreshIndicators();
    }

    // Called by number buttons
    public void PressDigit(string digit)
    {
        if (string.IsNullOrEmpty(digit))
            return;

        if (enteredCode.Length >= indicators.Length)
            return;

        enteredCode += digit;

        RefreshIndicators();

        if (enteredCode.Length == indicators.Length)
        {
            VerifyPasscode();
        }
    }

    // Called by delete button
    public void DeleteLastDigit()
    {
        if (enteredCode.Length == 0)
            return;

        enteredCode = enteredCode.Substring(
            0, enteredCode.Length - 1
        );

        RefreshIndicators();
    }

    private void VerifyPasscode()
    {
        if (enteredCode == correctPasscode)
        {
            Debug.Log("PEEK: Correct Passcode!");

            enteredCode = "";
            RefreshIndicators();

            if (recentlyDeletedPage != null)
                recentlyDeletedPage.SetActive(true);

            if (passcodePage != null)
                passcodePage.SetActive(false);
        }
        else
        {
            Debug.Log("PEEK: Incorrect Passcode!");

            enteredCode = "";
            RefreshIndicators();
        }
    }

    private void RefreshIndicators()
    {
        for (int i = 0; i < indicators.Length; i++)
        {
            if (indicators[i] == null)
                continue;

            indicators[i].sprite =
                i < enteredCode.Length
                ? filledSprite
                : emptySprite;
        }
    }
}
