using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// GLB模型鼠标交互控制器（旋转+缩放）
/// 挂载到包含RawImage的UI物体上
/// </summary>
[RequireComponent(typeof(RawImage))]
public class ModelMouseInteraction : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("模型对象")]
    public Transform modelTransform;  // 需要交互的模型根节点
    public Camera modelCamera;        // 模型查看摄像头

    [Header("交互设置")]
    [Tooltip("旋转速度")]
    public float rotateSpeed = 2.0f;
    [Tooltip("缩放速度")]
    public float scaleSpeed = 0.1f;
    [Tooltip("最小缩放比例")]
    public float minScale = 0.2f;
    [Tooltip("最大缩放比例")]
    public float maxScale = 5.0f;
    [Tooltip("是否限制垂直旋转角度")]
    public bool limitVerticalRotation = true;
    [Tooltip("垂直旋转最大角度（上下）")]
    public float maxVerticalAngle = 80f;

    [Header("平滑设置")]
    [Tooltip("旋转阻尼（0-1，值越大越平滑）")]
    [Range(0.01f, 0.99f)]
    public float rotateDamping = 0.8f;
    [Tooltip("缩放阻尼（0-1，值越大越平滑）")]
    [Range(0.01f, 0.99f)]
    public float scaleDamping = 0.7f;
    
    [Tooltip("每格滚轮的缩放比例（0.25 = 每格拉近/推远 25%）")]
    public float zoomStepRatio = 0.25f;
    [HideInInspector] public float cameraMoveSpeed = 0.5f;
    [Tooltip("摄像头最小距离（运行时按模型尺寸自动调整）")]
    public float minCameraDistance = 1.0f;
    [Tooltip("摄像头最大距离（运行时按模型尺寸自动调整）")]
    public float maxCameraDistance = 20.0f;

    [SerializeField] private bool frameModelBounds;
    private Vector3 localBoundsCenter;
    private Vector3 CameraPivot => frameModelBounds && modelTransform != null
        ? modelTransform.TransformPoint(localBoundsCenter) : modelTransform.position;
    private RawImage modelDisplayImage;  // 显示模型的RawImage
    private bool isDragging = false;     // 是否正在拖拽
    private Vector2 lastMousePos;        // 上一帧鼠标位置
    private Vector3 targetRotation;      // 目标旋转角度
    private float targetCameraDistance;  // 目标摄像头距离

    private void Awake()
    {
        Debug.Log($"ModelMouseInteraction 初始化");
        // 获取RawImage组件
        modelDisplayImage = GetComponent<RawImage>();

        // 初始化目标旋转
        if (modelTransform != null)
        {
            targetRotation = modelTransform.localEulerAngles;
        }
        
        // 初始化目标摄像头距离
        if (modelCamera != null)
        {
            if (modelTransform != null)
            {
                // 计算当前摄像头到模型的距离
                targetCameraDistance = Vector3.Distance(modelCamera.transform.position, modelTransform.position);
            }
            else
            {
                targetCameraDistance = 5.0f; // 默认距离
            }
        }
    }

    private void Update()
    {
        if (modelTransform == null) return;

        // 预览图本身就是 UI 元素，不能用“指针是否在 UI 上”来拦截交互：
        // 旋转只在按下拖拽时生效，滚轮只在指针位于本预览图上时生效。
        HandleMouseRotation();
        HandleMouseScroll();
        ApplySmoothTransform();
    }

    /// <summary>
    /// 处理鼠标旋转逻辑
    /// </summary>
    private void HandleMouseRotation()
    {
        if (isDragging && Input.GetMouseButton(0))
        {
            // 获取鼠标移动增量
            Vector2 currentMousePos = Input.mousePosition;
            Vector2 delta = currentMousePos - lastMousePos;
            lastMousePos = currentMousePos;

            // 计算旋转增量（水平绕Y轴，垂直绕X轴）
            targetRotation.y += delta.x * rotateSpeed;
            targetRotation.x -= delta.y * rotateSpeed;

            // 限制垂直旋转角度
            if (limitVerticalRotation)
            {
                targetRotation.x = Mathf.Clamp(targetRotation.x, -maxVerticalAngle, maxVerticalAngle);
            }
        }
    }

    /// <summary>
    /// 处理鼠标滚轮缩放（调整摄像头远近）
    /// </summary>
    private void HandleMouseScroll()
    {
        // 检测鼠标滚轮输入
        float scrollDelta = Input.GetAxis("Mouse ScrollWheel");
        if (scrollDelta != 0 && IsPointerOverModelImage() && modelCamera != null)
        {
            ApplyZoom(scrollDelta);
        }
    }

    /// <summary>
    /// 按当前距离的比例缩放：Unity 每格滚轮约 0.1，即每格缩放 zoomStepRatio 的比例。
    /// 用比例而不是固定距离，大模型和小模型的滚轮手感一致。
    /// </summary>
    private void ApplyZoom(float scrollDelta)
    {
        float notches = scrollDelta / 0.1f;
        float factor = Mathf.Clamp(1f - notches * zoomStepRatio, 0.05f, 20f);

        targetCameraDistance = Mathf.Clamp(
            targetCameraDistance * factor,
            minCameraDistance,
            maxCameraDistance);
    }

    /// <summary>
    /// 应用平滑的旋转和摄像头移动
    /// </summary>
    private void ApplySmoothTransform()
    {
        // 平滑旋转（使用阻尼）
        Vector3 currentRotation = modelTransform.localEulerAngles;
        // 处理欧拉角360度循环问题
        currentRotation = new Vector3(
            Mathf.DeltaAngle(currentRotation.x, targetRotation.x),
            Mathf.DeltaAngle(currentRotation.y, targetRotation.y),
            0
        );
        Vector3 previousCenter = CameraPivot;
        modelTransform.localEulerAngles += currentRotation * (1 - rotateDamping);
        if (frameModelBounds) modelTransform.position += previousCenter - CameraPivot;

        // 平滑调整摄像头距离
        if (modelCamera != null && modelTransform != null)
        {
            // Debug.Log($"目标摄像头距离: {targetCameraDistance}");
            // 计算当前摄像头到模型的距离
            float currentDistance = Vector3.Distance(modelCamera.transform.position, CameraPivot);
            // 计算距离差并应用阻尼
            float distanceDelta = targetCameraDistance - currentDistance;
            float newDistance = currentDistance + distanceDelta * (1 - scaleDamping);
            
            // 计算摄像头方向
            Vector3 direction = (modelCamera.transform.position - CameraPivot).normalized;
            // 设置新的摄像头位置
            modelCamera.transform.position = CameraPivot + direction * newDistance;
        }
    }

    /// <summary>
    /// 检测鼠标是否在模型显示区域上
    /// </summary>
    private bool IsPointerOverModelImage()
    {
        if (EventSystem.current == null || modelDisplayImage == null) return false;

        PointerEventData pointerEventData = new PointerEventData(EventSystem.current);
        pointerEventData.position = Input.mousePosition;

        // 检测鼠标是否在RawImage上
        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerEventData, results);

        foreach (var result in results)
        {
            if (result.gameObject == gameObject)
            {
                return true;
            }
        }
        return false;
    }

    #region 接口实现 - 鼠标按下/抬起
    public void OnPointerDown(PointerEventData eventData)
    {
        // 只响应左键
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            isDragging = true;
            lastMousePos = Input.mousePosition;
            // 捕获鼠标，防止移出UI区域后停止响应
            Cursor.lockState = CursorLockMode.None;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            isDragging = false;
        }
    }
    #endregion

    #region 辅助方法
    /// <summary>
    /// 重置模型位置和旋转，以及摄像头距离
    /// </summary>
    public void ResetModelTransform()
    {
        if (modelTransform != null)
        {
            targetRotation = Vector3.zero;
            modelTransform.localEulerAngles = Vector3.zero;
        }
        
        // 同步当前相机距离，并按模型尺寸放宽缩放范围，避免首次滚轮被强行拉近
        SyncCameraDistance();
    }

    /// <summary>
    /// 设置摄像头距离（直接设置，无平滑）
    /// </summary>
    /// <param name="distance">摄像头距离</param>
    public void SetCameraDistance(float distance)
    {
        distance = Mathf.Clamp(distance, minCameraDistance, maxCameraDistance);
        targetCameraDistance = distance;
        
        if (modelCamera != null && modelTransform != null)
        {
            Vector3 direction = (modelCamera.transform.position - CameraPivot).normalized;
            modelCamera.transform.position = CameraPivot + direction * distance;
        }
    }
    /// <summary>
    /// 外部（刷新视角/聚焦）移动相机后同步目标距离，
    /// 避免下一帧平滑逻辑把相机拉回旧距离。
    /// </summary>
    public void SyncCameraDistance()
    {
        if (modelCamera == null || modelTransform == null)
        {
            return;
        }

        bool hasRadius = TryGetModelRadius(out float radius);
        float distance = Vector3.Distance(modelCamera.transform.position, CameraPivot);
        if (distance <= 0.0001f)
        {
            return;
        }

        targetCameraDistance = distance;

        // 按模型尺寸设置缩放范围，避免大模型推不出去、小模型拉不进来
        if (hasRadius)
        {
            minCameraDistance = Mathf.Max(radius * 0.1f, 0.001f);
            maxCameraDistance = Mathf.Max(radius * 20f, distance * 1.5f);
        }
        else if (maxCameraDistance < distance)
        {
            maxCameraDistance = distance * 2f;
        }
    }

    /// <summary>
    /// 取模型包围球半径，用于推导缩放范围。
    /// </summary>
    private bool TryGetModelRadius(out float radius)
    {
        radius = 0f;
        if (modelTransform == null)
        {
            return false;
        }

        Renderer[] renderers = modelTransform.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return false;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        localBoundsCenter = modelTransform.InverseTransformPoint(bounds.center);
        radius = Mathf.Max(bounds.extents.magnitude, 0.001f);
        return true;
    }
    #endregion
}