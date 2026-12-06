using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class PeekWallPlacement : MonoBehaviour
{
    [SerializeField] private ARRaycastManager raycastManager;
    [SerializeField] private ARPlaneManager planeManager;
    [SerializeField] private Camera arCamera;
    [SerializeField] private GameObject crackPrefab;

    private readonly List<ARRaycastHit> hits = new();
    private GameObject placedCrack;
    [SerializeField] private ARAnchorManager anchorManager;

    private ARAnchor currentAnchor;
    private bool isCreatingAnchor;

    private void OnEnable()
    {
        EnhancedTouchSupport.Enable();
        EnhancedTouch.onFingerDown += HandleFingerDown;
    }

    private void OnDisable()
    {
        EnhancedTouch.onFingerDown -= HandleFingerDown;
        EnhancedTouchSupport.Disable();
    }

    private void Update()
    {
        // 电脑：松开右键后，用左键放置。
        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame &&
            !Mouse.current.rightButton.isPressed)
        {
            PlaceCrack(Mouse.current.position.ReadValue());
        }
    }

    private void HandleFingerDown(Finger finger)
    {
        // 手机：只处理第一根手指。
        if (finger.index == 0)
            PlaceCrack(finger.currentTouch.screenPosition);
    }

    private void PlaceCrack(Vector2 screenPosition)
    {
        if (isCreatingAnchor)
            return;

        if (anchorManager == null || !anchorManager.isActiveAndEnabled)
        {
            Debug.LogWarning("请指定并启用 AR Anchor Manager。");
            return;
        }
        if (raycastManager == null || planeManager == null ||
            arCamera == null || crackPrefab == null)
        {
            Debug.LogWarning("请在 PeekWallPlacement 中填好四个引用。");
            return;
        }

        bool hasHit;

#if UNITY_EDITOR
        // 编辑器模拟：通过指定的 AR 相机生成世界空间射线。
        Ray ray = arCamera.ScreenPointToRay(screenPosition);
        hasHit = raycastManager.Raycast(
            ray, hits, TrackableType.PlaneWithinPolygon);
#else
// 手机：使用屏幕触摸坐标查询。
hasHit = raycastManager.Raycast(
    screenPosition, hits, TrackableType.PlaneWithinPolygon);
#endif

        if (!hasHit)
        {
            // 仅用于诊断，不会用扩大后的范围放置墙缝。
            Ray testRay = arCamera.ScreenPointToRay(screenPosition);
            var testHits = new List<ARRaycastHit>();

            bool boundsHit = raycastManager.Raycast(
                testRay, testHits, TrackableType.PlaneWithinBounds);

            bool infiniteHit = raycastManager.Raycast(
                testRay, testHits, TrackableType.PlaneWithinInfinity);

            string detail = "无";
            if (infiniteHit && testHits.Count > 0)
            {
                ARPlane testPlane = planeManager.GetPlane(testHits[0].trackableId);
                if (testPlane != null)
                {
                    detail = $"{testPlane.alignment}，" +
                             $"距离={testHits[0].distance:F2}米，" +
                             $"状态={testPlane.trackingState}";
                }
            }

            Debug.Log(
                $"范围检查：矩形范围命中={boundsHit}，" +
                $"无限延伸命中={infiniteHit}，最近平面={detail}");
            int total = 0;
            int vertical = 0;

            foreach (ARPlane p in planeManager.trackables)
            {
                total++;

                if (p.alignment == PlaneAlignment.Vertical)
                    vertical++;
            }

            Debug.Log(
                $"未命中：平面总数={total}，垂直平面={vertical}，" +
                $"点击坐标={screenPosition}，" +
                $"画面尺寸={Screen.width}×{Screen.height}，" +
                $"Raycast启用={raycastManager.isActiveAndEnabled}");
            return;
        }

        // 只检查最近命中的平面，避免穿过地面去选后面的墙。
        ARRaycastHit hit = hits[0];
        ARPlane plane = planeManager.GetPlane(hit.trackableId);

        if (plane == null || plane.alignment != PlaneAlignment.Vertical)
        {
            Debug.Log("这里不是垂直平面，请点击墙面。");
            return;
        }

        if (plane.trackingState != TrackingState.Tracking)
        {
            Debug.Log("这个平面暂未稳定跟踪，请稍后再试。");
            return;
        }

        // AR 平面的本地 Y 轴是表面法线。
        Vector3 normal = plane.transform.up;
        Vector3 towardCamera = arCamera.transform.position - hit.pose.position;

        if (Vector3.Dot(normal, towardCamera) < 0f)
            normal = -normal;

        // 朝向观看者，并离开墙面 1 厘米，避免重叠闪烁。
        // 锚点直接放在墙面检测命中的位置
        Vector3 position = hit.pose.position;

        // 让墙缝正面朝向摄像头
        Quaternion rotation = Quaternion.LookRotation(normal, Vector3.up);

        // 将检测到的墙面一起传给锚点创建方法
        CreateAnchoredCrack(plane, position, rotation);
    }
    private async void CreateAnchoredCrack(
    ARPlane plane,
    Vector3 position,
    Quaternion rotation)
    {
        isCreatingAnchor = true;
        ARAnchor newAnchor = null;


        try
        {
            Pose anchorPose = new Pose(position, rotation);

            // 优先将锚点附着到检测到的墙面
            if (plane != null &&
                anchorManager.descriptor != null &&
                anchorManager.descriptor.supportsTrackableAttachments)
            {
                newAnchor = anchorManager.AttachAnchor(
                    plane, anchorPose);
            }

            // 如果不支持平面附着，使用普通 AR Anchor
            if (newAnchor == null)
            {
                var result = await anchorManager.TryAddAnchorAsync(
                    anchorPose);

                if (!result.status.IsSuccess() ||
                    result.value == null)
                {
                    Debug.LogWarning(
                        $"锚点创建失败：{result.status}");
                    return;
                }

                newAnchor = result.value;
            }


            // 等待期间如果管理对象被关闭，就清理新锚点。
            if (this == null || !isActiveAndEnabled)
            {
                Destroy(newAnchor.gameObject);
                return;
            }

            ARAnchor oldAnchor = currentAnchor;

            if (placedCrack == null)
            {
                placedCrack = Instantiate(
                    crackPrefab, newAnchor.transform);
                placedCrack.name = "PlacedCrack";
            }
            else
            {
                placedCrack.transform.SetParent(
                    newAnchor.transform, false);
            }

            // 墙缝向墙面外侧偏移3毫米
            placedCrack.transform.localPosition =
                new Vector3(0f, 0f, 0.003f);

            placedCrack.transform.localRotation =
                Quaternion.identity;

            // Reset the impact event whenever the crack is placed.
            CrackImpactTrigger impactTrigger =
                placedCrack.GetComponentInChildren<CrackImpactTrigger>(true);

            if (impactTrigger != null)
            {
                impactTrigger.ResetForNewPlacement();
            }
            else
            {
                Debug.LogWarning("PEEK: CrackImpactTrigger not found.");
            }

            currentAnchor = newAnchor;
            newAnchor.gameObject.name = "PEEK_Anchor";

            var reveal = placedCrack.GetComponent<PeekDistanceReveal>();

            if (reveal != null)
                reveal.Initialize(arCamera, currentAnchor);

            // 内容已经移到新锚点，旧锚点可以移除。
            if (oldAnchor != null)
                Destroy(oldAnchor.gameObject);

            Debug.Log("墙缝已放置到 AR 锚点。");
        }
        catch (System.Exception exception)
        {
            if (newAnchor != null && newAnchor != currentAnchor)
                Destroy(newAnchor.gameObject);

            Debug.LogException(exception);
        }
        finally
        {
            isCreatingAnchor = false;
        }
    }
}