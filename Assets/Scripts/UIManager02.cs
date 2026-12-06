using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager02 : MonoBehaviour
{
    [Header("UI Elements")]
    public TMP_InputField inputField;
    public TMP_Text displayText; // The "New Text" element
    public Button updateTextButton;
    public Toggle visibilityToggle;
    public TMP_Dropdown objectDropdown;
    public Slider rotationSlider;

    [Header("3D Objects")]
    public GameObject cube;
    public GameObject sphere;
    public GameObject cylinder;

    private GameObject currentActiveObject;

    void Start()
    {
        // Bind UI events via script for cleaner architecture
        updateTextButton.onClick.AddListener(OnUpdateButtonPressed);
        objectDropdown.onValueChanged.AddListener(OnDropdownValueChanged);
        visibilityToggle.onValueChanged.AddListener(OnToggleValueChanged);
        rotationSlider.onValueChanged.AddListener(OnSliderValueChanged);

        // Normalize slider to 0-1 for degree mapping
        rotationSlider.minValue = 0f;
        rotationSlider.maxValue = 1f;

        UpdateObjectDisplay();
    }

    private void OnUpdateButtonPressed()
    {
        displayText.text = inputField.text;
    }

    private void OnDropdownValueChanged(int index)
    {
        UpdateObjectDisplay();
    }

    private void OnToggleValueChanged(bool isOn)
    {
        UpdateObjectDisplay();
    }

    private void UpdateObjectDisplay()
    {
        // Disable all objects first
        cube.SetActive(false);
        sphere.SetActive(false);
        cylinder.SetActive(false);

        // Assign the target object based on dropdown index
        switch (objectDropdown.value)
        {
            case 0: currentActiveObject = cube; break;     // Option A
            case 1: currentActiveObject = sphere; break;   // Option B
            case 2: currentActiveObject = cylinder; break; // Option C
        }

        // Apply visibility based on toggle state
        if (currentActiveObject != null)
        {
            currentActiveObject.SetActive(visibilityToggle.isOn);
            
            // Re-apply current slider rotation to the newly active object
            if (visibilityToggle.isOn)
            {
                ApplyRotation(rotationSlider.value);
            }
        }
    }

    private void OnSliderValueChanged(float value)
    {
        ApplyRotation(value);
    }

    private void ApplyRotation(float sliderValue)
    {
        if (currentActiveObject != null && currentActiveObject.activeInHierarchy)
        {
            // Map the 0.0-1.0 slider value to 0-360 degrees on the Y axis
            float rotationAngle = sliderValue * 360f;
            currentActiveObject.transform.localRotation = Quaternion.Euler(0, rotationAngle, 0);
        }
    }
    
    private void OnDestroy()
    {
        // Prevent memory leaks when changing scenes
        updateTextButton.onClick.RemoveAllListeners();
        objectDropdown.onValueChanged.RemoveAllListeners();
        visibilityToggle.onValueChanged.RemoveAllListeners();
        rotationSlider.onValueChanged.RemoveAllListeners();
    }
}