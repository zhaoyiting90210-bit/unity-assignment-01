
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PhoneChatAutoScroll : MonoBehaviour
{
    [Header("Chat Scroll View")]
    public ScrollRect chatScrollRect;

    private void OnEnable()
    {
        StartCoroutine(ScrollToBottom());
    }

    private IEnumerator ScrollToBottom()
    {
        // 等待页面被激活，UI布局更新
        yield return null;

        if (chatScrollRect == null)
        {
            Debug.LogWarning(
                "PEEK: Chat ScrollRect is missing!"
            );
            yield break;
        }

        // 刷新UI布局
        Canvas.ForceUpdateCanvases();

        // 停止之前的滑动惯性
        chatScrollRect.StopMovement();

        // 0 = 最底部，1 = 最顶部
        chatScrollRect.verticalNormalizedPosition = 0f;
    }
}
