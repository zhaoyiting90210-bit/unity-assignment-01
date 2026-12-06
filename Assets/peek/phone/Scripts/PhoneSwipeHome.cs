
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class PhoneSwipeHome : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    [Header("References")]
    public PhoneUIManager phoneUIManager;

    [Header("Swipe Settings")]
    public int homePageIndex = 1;
    public float minSwipeDistance = 65f;

    private Canvas canvas;
    private Vector2 startPosition;

    private void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        startPosition = eventData.pressPosition;
    }

    public void OnDrag(PointerEventData eventData)
    {
        // 不移动页面，只检测滑动手势。
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (phoneUIManager == null)
        {
            Debug.LogWarning(
                "PEEK: PhoneUIManager is missing.");
            return;
        }

        float scale = canvas != null
            ? Mathf.Max(0.01f, canvas.scaleFactor)
            : 1f;

        Vector2 delta =
            (eventData.position - startPosition) / scale;

        // 必须向上滑动足够距离
        bool swipedUp = delta.y >= minSwipeDistance;

        // 避免横向滑动被误认为返回
        bool mostlyVertical =
            Mathf.Abs(delta.x) < delta.y * 0.7f;

        if (swipedUp && mostlyVertical)
        {
            Debug.Log("PEEK: Swipe up to HomePage");

            phoneUIManager.OpenPage(homePageIndex);
        }
    }
}
