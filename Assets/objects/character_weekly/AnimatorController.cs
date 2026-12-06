using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Animator))]
public class AnimatorController : MonoBehaviour
{
    private Animator animator;
    private bool isDancing;

    void Start()
    {
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        // 空格：触发跳跃动画，并停止跳舞
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            isDancing = false;
            animator.SetTrigger("JumpTrigger");
        }

        // 左 Shift：控制 isTriggered 参数
        animator.SetBool(
            "isTriggered",
            Keyboard.current.leftShiftKey.isPressed
        );

        // B：切换跳舞
        if (Keyboard.current.bKey.wasPressedThisFrame)
        {
            isDancing = !isDancing;
        }

        // 按移动键时停止跳舞
        bool isMoving =
            Keyboard.current.wKey.isPressed ||
            Keyboard.current.aKey.isPressed ||
            Keyboard.current.sKey.isPressed ||
            Keyboard.current.dKey.isPressed ||
            Keyboard.current.upArrowKey.isPressed ||
            Keyboard.current.downArrowKey.isPressed ||
            Keyboard.current.leftArrowKey.isPressed ||
            Keyboard.current.rightArrowKey.isPressed;

        if (isMoving)
        {
            isDancing = false;
        }

        animator.SetBool("Dancing", isDancing);
    }
}