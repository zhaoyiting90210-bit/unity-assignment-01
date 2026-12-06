
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class PhoneSwipeExitAR : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    [Header("References")]
    public PhoneUIManager phoneUIManager;
    public GameObject phoneUIRoot;

    [Header("Swipe Settings")]
    public float minSwipeDistance = 65f;

    private Canvas parentCanvas;

    private void Awake()
    {
        parentCanvas = GetComponentInParent<Canvas>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
    }

    public void OnDrag(PointerEventData eventData)
    {
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        float scale = parentCanvas != null
            ? Mathf.Max(0.01f, parentCanvas.scaleFactor)
            : 1f;

        Vector2 delta =
            (eventData.position - eventData.pressPosition)
            / scale;

        bool swipedUp = delta.y >= minSwipeDistance;

        bool mostlyVertical =
            Mathf.Abs(delta.x) <=
            delta.y * 0.7f;

        if (!swipedUp || !mostlyVertical)
            return;

        ExitPhone();
    }

    public void ExitPhone()
    {
        // Reset to LockPage for the next visit.
        if (phoneUIManager != null)
        {
            phoneUIManager.OpenPage(0);
        }

        // Return to the AR camera view.
        if (phoneUIRoot != null)
        {
            phoneUIRoot.SetActive(false);
        }

        Debug.Log("PEEK: Returned to AR experience.");
    }
}
