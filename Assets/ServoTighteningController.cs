using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityScene = UnityEngine.SceneManagement.Scene;

public sealed class ServoTighteningController : MonoBehaviour
{
    private const string ToggleButtonName = "ServoTighteningToggleButton";
    private const string ForwardButtonName = "ServoTighteningForwardButton";
    private const string ReverseButtonName = "ServoTighteningReverseButton";
    private const string StopButtonName = "ServoTighteningStopButton";
    private const string LogToggleButtonName = "RuntimeConsoleToggleButton";
    private const string CurveImageObjectName = "ServoTorqueCurveImage";
    private const string CurveAreaLabel = "实时力矩曲线";
    private const float MotionConfirmationSeconds = 3f;
    public const int ContactApiVersion = 6;
    public const string ContactProfile = "contact-recovery-v4-20261105";
    public static string ContactSessionPath => Path.Combine(Application.persistentDataPath, "contact-session.json");
    public bool ContactSessionBlocked => File.Exists(ContactSessionPath);

    [Header("Unity -> 拧紧程序")]
    [SerializeField] private string bridgeHost = "127.0.0.1";
    [SerializeField] private int bridgePort = 9100;
    [SerializeField, Range(0.5f, 10f)] private float commandTimeoutSeconds = 2f;
    [SerializeField, Range(0.2f, 5f)] private float statusPollIntervalSeconds = 0.5f;

    [Header("拧紧程序 -> 电批")]
    [SerializeField] private string toolHost = "192.168.192.21";
    [SerializeField] private int toolPort = 1200;

    [Header("Python 程序")]
    [SerializeField] private string pythonExecutable = "/usr/bin/python3";
    [SerializeField] private string programRelativePath =
        "ExternalCode/servo_tcp_client_fault_control_v26_28Nm_abnormal_stop_only.py";

    [Header("实时力矩曲线")]
    [SerializeField] private string curveHost = "127.0.0.1";
    [SerializeField] private int curvePort = 9101;
    [SerializeField] private string curveImageUrl =
        "http://127.0.0.1:9101/curve.jpg";
    [SerializeField, Range(0.1f, 2f)] private float curveRefreshIntervalSeconds = 0.2f;
    [SerializeField, Range(1f, 10f)] private float curveRequestTimeoutSeconds = 3f;

    [Header("真实设备安全开关")]
    [Tooltip("第一阶段默认关闭。只有明确解锁后，Unity 才允许下发正转或反转命令。")]
    [SerializeField] private bool enableRealToolMotion;

    public bool ProgramReady { get; private set; }
    public bool ToolConnected { get; private set; }
    public string ToolState { get; private set; } = "STOPPED";
    public string LastResponse { get; private set; } = "拧紧程序未启动";
    public string LastSavedCsv { get; private set; } = "";
    public string LastSavedPng { get; private set; } = "";

    private Process programProcess;
    public bool FieldWorkflowOwned { get; set; }
    public ConnectCommander OfflineWorkflowOwner { get; set; }
    private bool OfflineWorkflowActive => OfflineWorkflowOwner != null && OfflineWorkflowOwner.OfflineValidationActive;
    public bool SimulationOnlyService { get; private set; }
    public bool OwnsSimulationProgram => ownsProgramProcess && SimulationOnlyService;
    private readonly System.Collections.Concurrent.ConcurrentQueue<string> pythonTraceLines =
        new System.Collections.Concurrent.ConcurrentQueue<string>();
    private bool ownsProgramProcess;
    private bool lifecycleRunning;
    private bool statusRequestRunning;
    private bool shuttingDown;
    private bool stopRequestedForHiddenUi;
    private Coroutine bindCoroutine;
    private Coroutine statusCoroutine;
    private Coroutine curveCoroutine;
    private Button toggleButton;
    private Image toggleButtonBackground;
    private TextMeshProUGUI toggleButtonText;
    private Button forwardButton;
    private TextMeshProUGUI forwardButtonText;
    private Button reverseButton;
    private TextMeshProUGUI reverseButtonText;
    private Button stopButton;
    private TextMeshProUGUI stopButtonText;
    private GameObject statusRealObject;
    private RawImage curveImage;
    private GameObject curvePopupOverlay;
    private RawImage curvePopupImage;
    private Texture2D latestCurveTexture;
    private bool curveRequestRunning;
    private bool receivedFirstCurve;
    private float nextCurveErrorLogTime;
    private bool motionCommandRunning;
    private bool stopCommandRunning;
    private string activeMotionCommand = "";
    private string pendingMotionCommand = "";
    private float motionConfirmationExpiresAt;
    private readonly SemaphoreSlim commandGate = new SemaphoreSlim(1, 1);
    private readonly Color stoppedColor = new Color(0.05f, 0.35f, 0.65f, 0.92f);
    private readonly Color runningColor = new Color(0.02f, 0.55f, 0.75f, 0.96f);
    private readonly Color warningColor = new Color(0.75f, 0.34f, 0.06f, 0.96f);
    private readonly Color curveIdleColor = new Color32(14, 25, 41, 255);

    [Serializable]
    private sealed class BridgeStatus
    {
        public bool ok;
        public string message;
        public bool tool_connected;
        public bool simulation_only;
        public string state;
        public string csv;
        public string png;
        public bool cycle_active;
        public int cycle_id;
        public string cycle_phase;
        public string cycle_result;
        public string cycle_error;
        public string cycle_first_error, cycle_failure_json, cycle_cleanup_errors, cycle_workflow;
        public int contact_api_version;
        public string contact_profile, cycle_report_json;
        public bool contact_session_supported, contact_session_blocked, contact_session_resumable, assembly_workflow_supported;
        public string cycle_confirmation_json;
        public string contact_session_path, contact_session_json;
        public bool exit_optimization_supported, tool_stop_confirmation_supported, positive_x_insertion;
        public bool result_processing, operation_busy, stop_in_progress;
        public bool original_timing_supported, original_contact_timing;
        public bool motion_diagnostics_supported, robot_only_supported;
        public string configuration_id;
        public string tool_ip;
        public int tool_port;
    }

    [Serializable] private sealed class AssemblyConfirmation
    {
        public int cycle_id;
        public string confirmation_id, @event, text;
    }
    private AssemblyConfirmation assemblyConfirmation;
    private bool assemblyConfirmRunning;
    public bool WaitingForAssemblyConfirmation => assemblyConfirmation != null && !assemblyConfirmRunning;
    public string AssemblyConfirmationText => assemblyConfirmation?.text ?? "";
    public string AssemblyConfirmationLabel
    {
        get
        {
            switch (assemblyConfirmation?.@event)
            {
                case "entry_prepared": return "确认准备";
                case "seated": return "确认套接";
                case "fixed_released": return "确认释放";
                case "axial_path_clear": return "确认退出";
                case "hex_disengaged": return "确认脱离";
                case "opening_home": return "确认开口";
                case "tool_cleared": return "确认避让";
                default: return "确认工序";
            }
        }
    }
    public async Task<CommandResult> ConfirmAssemblyAsync()
    {
        var current = assemblyConfirmation;
        if (current == null || assemblyConfirmRunning || !FieldWorkflowOwned)
            return Failure("当前没有等待确认的实物工序");
        assemblyConfirmRunning = true;
        try
        {
            var reply = await SendPublicCommandAsync("confirm_contact:" + JsonUtility.ToJson(current), false);
            if (reply.Success && assemblyConfirmation?.confirmation_id == current.confirmation_id) assemblyConfirmation = null;
            return reply;
        }
        finally { assemblyConfirmRunning = false; }
    }

    public sealed class CommandResult
    {
        public bool Success { get; }
        public string RawResponse { get; }
        public string Error { get; }

        public CommandResult(bool success, string rawResponse, string error)
        {
            Success = success;
            RawResponse = rawResponse ?? "";
            Error = error ?? "";
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateController()
    {
        if (FindObjectOfType<ServoTighteningController>() != null)
        {
            return;
        }

        GameObject controllerObject = new GameObject("Servo Tightening Controller");
        DontDestroyOnLoad(controllerObject);
        controllerObject.AddComponent<ServoTighteningController>();
    }

    private void Awake()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        BeginBinding(SceneManager.GetActiveScene());
    }

    private void Update()
    {
        for (int i = 0; i < 20 && pythonTraceLines.TryDequeue(out string traceLine); i++)
            UnityEngine.Debug.Log(traceLine);
        UpdateButtonVisibility();
        UpdateButtonState();
        if (
            !string.IsNullOrEmpty(pendingMotionCommand)
            && Time.unscaledTime >= motionConfirmationExpiresAt
        )
        {
            ClearMotionConfirmation();
            UpdateButtonState();
        }
        if (
            curvePopupOverlay != null
            && curvePopupOverlay.activeSelf
            && Input.GetKeyDown(KeyCode.Escape)
        )
        {
            CloseCurvePopup();
        }
    }

    private void HandleSceneLoaded(UnityScene scene, LoadSceneMode _mode)
    {
        BeginBinding(scene);
    }

    private void BeginBinding(UnityScene scene)
    {
        toggleButton = null;
        toggleButtonBackground = null;
        toggleButtonText = null;
        forwardButton = null;
        forwardButtonText = null;
        reverseButton = null;
        reverseButtonText = null;
        stopButton = null;
        stopButtonText = null;
        statusRealObject = null;
        ClearMotionConfirmation();
        CloseCurvePopup();
        StopCurvePolling();
        ReleaseCurveTexture();
        curveImage = null;
        stopRequestedForHiddenUi = false;

        if (bindCoroutine != null)
        {
            StopCoroutine(bindCoroutine);
        }

        bindCoroutine = StartCoroutine(BindWhenReady(scene));
    }

    private IEnumerator BindWhenReady(UnityScene scene)
    {
        float deadline = Time.realtimeSinceStartup + 15f;
        while (Time.realtimeSinceStartup < deadline)
        {
            statusRealObject = FindSceneObject(scene, "StatusReal");
            GameObject logButtonObject =
                FindSceneObject(scene, LogToggleButtonName);
            bool curveBound = TryBindCurveArea(scene);
            if (
                statusRealObject != null
                && logButtonObject != null
                && curveBound
            )
            {
                CreateToggleButton(logButtonObject);
                CreateControlButtons(logButtonObject);
                UpdateButtonState();
                UpdateButtonVisibility();
                if (ProgramReady)
                {
                    StartCurvePolling();
                }
                bindCoroutine = null;
                yield break;
            }

            yield return new WaitForSecondsRealtime(0.25f);
        }

        bindCoroutine = null;
        UnityEngine.Debug.Log(
            $"[ServoTightening] Scene '{scene.name}' is missing the formal "
            + $"real-run toolbar or '{CurveAreaLabel}' area."
        );
    }

    private bool TryBindCurveArea(UnityScene scene)
    {
        if (curveImage != null)
        {
            return true;
        }

        Text[] labels = FindObjectsOfType<Text>(true);
        foreach (Text label in labels)
        {
            if (
                label.gameObject.scene != scene
                || label.text.Trim() != CurveAreaLabel
            )
            {
                continue;
            }

            Image overlay = FindCurveOverlay(label.transform);
            if (overlay == null)
            {
                continue;
            }

            Transform existing =
                label.transform.Find(CurveImageObjectName);
            curveImage = existing != null
                ? existing.GetComponent<RawImage>()
                : CreateCurveImage(label.transform, overlay);
            if (curveImage == null)
            {
                continue;
            }

            curveImage.texture = null;
            curveImage.color = curveIdleColor;
            curveImage.raycastTarget = true;
            TorqueCurvePointerHandler pointerHandler =
                curveImage.GetComponent<TorqueCurvePointerHandler>();
            if (pointerHandler == null)
            {
                pointerHandler =
                    curveImage.gameObject.AddComponent<TorqueCurvePointerHandler>();
            }
            pointerHandler.Initialize(this, true);
            curveImage.gameObject.SetActive(true);
            UnityEngine.Debug.Log(
                "[ServoTightening] Bound live torque curve to "
                + $"'{GetHierarchyPath(label.transform)}/"
                + $"{CurveImageObjectName}'."
            );
            return true;
        }

        return false;
    }

    private static Image FindCurveOverlay(Transform container)
    {
        Image[] images = container.GetComponentsInChildren<Image>(true);
        foreach (Image image in images)
        {
            if (image.transform.parent != container)
            {
                continue;
            }

            if (image.sprite != null && image.sprite.name == "Camera")
            {
                return image;
            }
        }

        return null;
    }

    private static RawImage CreateCurveImage(
        Transform container,
        Image overlay
    )
    {
        GameObject curveObject = new GameObject(
            CurveImageObjectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(RawImage)
        );
        RectTransform curveRect =
            curveObject.GetComponent<RectTransform>();
        RectTransform overlayRect = overlay.rectTransform;

        curveRect.SetParent(container, false);
        curveRect.anchorMin = overlayRect.anchorMin;
        curveRect.anchorMax = overlayRect.anchorMax;
        curveRect.anchoredPosition = overlayRect.anchoredPosition;
        curveRect.sizeDelta = new Vector2(
            Mathf.Max(1f, overlayRect.sizeDelta.x - 2f),
            Mathf.Max(1f, overlayRect.sizeDelta.y - 2f)
        );
        curveRect.pivot = overlayRect.pivot;
        curveRect.localRotation = overlayRect.localRotation;
        curveRect.localScale = overlayRect.localScale;
        curveRect.SetSiblingIndex(overlay.transform.GetSiblingIndex() + 1);

        RawImage image = curveObject.GetComponent<RawImage>();
        image.color = Color.black;
        image.raycastTarget = true;
        return image;
    }

    public void ToggleCurvePopup()
    {
        if (
            latestCurveTexture == null
            || curveImage == null
            || !ProgramReady
        )
        {
            return;
        }

        if (
            curvePopupOverlay != null
            && curvePopupOverlay.activeSelf
        )
        {
            CloseCurvePopup();
            return;
        }

        EnsureCurvePopupCreated();
        if (curvePopupOverlay == null || curvePopupImage == null)
        {
            return;
        }

        curvePopupImage.texture = latestCurveTexture;
        curvePopupImage.color = Color.white;
        curvePopupOverlay.SetActive(true);
        curvePopupOverlay.transform.SetAsLastSibling();
    }

    public void CloseCurvePopup()
    {
        if (curvePopupImage != null)
        {
            curvePopupImage.texture = null;
            curvePopupImage.color = Color.black;
        }

        if (curvePopupOverlay != null)
        {
            curvePopupOverlay.SetActive(false);
        }
    }

    private void EnsureCurvePopupCreated()
    {
        if (curvePopupOverlay != null || curveImage == null)
        {
            return;
        }

        Canvas canvas = curveImage.GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            return;
        }
        canvas = canvas.rootCanvas;

        curvePopupOverlay = new GameObject(
            "TorqueCurvePopupOverlay",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        curvePopupOverlay.layer = curveImage.gameObject.layer;
        RectTransform overlayRect =
            curvePopupOverlay.GetComponent<RectTransform>();
        overlayRect.SetParent(canvas.transform, false);
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        Image backdrop = curvePopupOverlay.GetComponent<Image>();
        backdrop.color = new Color(0f, 0.025f, 0.07f, 0.82f);
        backdrop.raycastTarget = true;
        TorqueCurvePointerHandler backdropHandler =
            curvePopupOverlay.AddComponent<TorqueCurvePointerHandler>();
        backdropHandler.Initialize(this, false, true);

        GameObject panelObject = new GameObject(
            "TorqueCurvePopupPanel",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        panelObject.layer = curvePopupOverlay.layer;
        RectTransform panelRect =
            panelObject.GetComponent<RectTransform>();
        panelRect.SetParent(curvePopupOverlay.transform, false);
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;

        RectTransform canvasRect = canvas.transform as RectTransform;
        float availableWidth =
            canvasRect != null ? canvasRect.rect.width : 1920f;
        float availableHeight =
            canvasRect != null ? canvasRect.rect.height : 1080f;
        float panelWidth = Mathf.Min(1120f, availableWidth * 0.82f);
        float plotWidth = Mathf.Max(320f, panelWidth - 32f);
        float panelHeight = plotWidth * 9f / 16f + 72f;
        if (panelHeight > availableHeight * 0.86f)
        {
            panelHeight = availableHeight * 0.86f;
            plotWidth = Mathf.Max(320f, (panelHeight - 72f) * 16f / 9f);
            panelWidth = plotWidth + 32f;
        }
        panelRect.sizeDelta = new Vector2(panelWidth, panelHeight);

        Image panelBackground = panelObject.GetComponent<Image>();
        panelBackground.color = new Color(0.035f, 0.11f, 0.21f, 1f);
        panelBackground.raycastTarget = true;

        TMP_FontAsset yaHeiFont = FindMicrosoftYaHeiFont();
        CreatePopupTitle(panelObject.transform, yaHeiFont);
        CreatePopupCloseButton(panelObject.transform, yaHeiFont);

        GameObject imageObject = new GameObject(
            "LargeTorqueCurveImage",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(RawImage)
        );
        imageObject.layer = panelObject.layer;
        RectTransform imageRect =
            imageObject.GetComponent<RectTransform>();
        imageRect.SetParent(panelObject.transform, false);
        imageRect.anchorMin = Vector2.zero;
        imageRect.anchorMax = Vector2.one;
        imageRect.offsetMin = new Vector2(16f, 16f);
        imageRect.offsetMax = new Vector2(-16f, -56f);

        curvePopupImage = imageObject.GetComponent<RawImage>();
        curvePopupImage.color = Color.black;
        curvePopupImage.raycastTarget = true;
        TorqueCurvePointerHandler imageHandler =
            imageObject.AddComponent<TorqueCurvePointerHandler>();
        imageHandler.Initialize(this, true);

        curvePopupOverlay.SetActive(false);
    }

    private TMP_FontAsset FindMicrosoftYaHeiFont()
    {
        TMP_FontAsset[] fonts =
            Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        foreach (TMP_FontAsset font in fonts)
        {
            if (font != null && font.name == "微软雅黑 SDF")
            {
                return font;
            }
        }

        return toggleButtonText != null ? toggleButtonText.font : null;
    }

    private static void CreatePopupTitle(
        Transform parent,
        TMP_FontAsset font
    )
    {
        GameObject titleObject = new GameObject(
            "Title",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI)
        );
        titleObject.layer = parent.gameObject.layer;
        RectTransform titleRect =
            titleObject.GetComponent<RectTransform>();
        titleRect.SetParent(parent, false);
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.offsetMin = new Vector2(18f, -52f);
        titleRect.offsetMax = new Vector2(-60f, -8f);

        TextMeshProUGUI title =
            titleObject.GetComponent<TextMeshProUGUI>();
        title.text = "实时力矩曲线（双击缩小）";
        title.fontSize = 24f;
        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.color = new Color(0.49f, 0.83f, 0.99f, 1f);
        title.raycastTarget = false;
        if (font != null)
        {
            title.font = font;
        }
    }

    private void CreatePopupCloseButton(
        Transform parent,
        TMP_FontAsset font
    )
    {
        GameObject closeObject = new GameObject(
            "CloseButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button)
        );
        closeObject.layer = parent.gameObject.layer;
        RectTransform closeRect =
            closeObject.GetComponent<RectTransform>();
        closeRect.SetParent(parent, false);
        closeRect.anchorMin = new Vector2(1f, 1f);
        closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-10f, -9f);
        closeRect.sizeDelta = new Vector2(42f, 38f);

        Image closeBackground = closeObject.GetComponent<Image>();
        closeBackground.color = new Color(0.7f, 0.12f, 0.16f, 0.95f);

        Button closeButton = closeObject.GetComponent<Button>();
        closeButton.targetGraphic = closeBackground;
        closeButton.onClick.AddListener(CloseCurvePopup);

        GameObject textObject = new GameObject(
            "Text",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI)
        );
        textObject.layer = closeObject.layer;
        RectTransform textRect =
            textObject.GetComponent<RectTransform>();
        textRect.SetParent(closeObject.transform, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI text =
            textObject.GetComponent<TextMeshProUGUI>();
        text.text = "×";
        text.fontSize = 26f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        if (font != null)
        {
            text.font = font;
        }
    }

    private void CreateToggleButton(GameObject logButtonObject)
    {
        RectTransform logButtonRect =
            logButtonObject.GetComponent<RectTransform>();
        if (logButtonRect == null || logButtonRect.parent == null)
        {
            return;
        }

        Transform existing = logButtonRect.parent.Find(ToggleButtonName);
        GameObject buttonObject;
        if (existing != null)
        {
            buttonObject = existing.gameObject;
        }
        else
        {
            buttonObject = new GameObject(
                ToggleButtonName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button)
            );
            buttonObject.layer = logButtonObject.layer;

            RectTransform buttonRect =
                buttonObject.GetComponent<RectTransform>();
            buttonRect.SetParent(logButtonRect.parent, false);
            buttonRect.anchorMin = logButtonRect.anchorMin;
            buttonRect.anchorMax = logButtonRect.anchorMax;
            buttonRect.pivot = logButtonRect.pivot;
            buttonRect.anchoredPosition =
                logButtonRect.anchoredPosition + new Vector2(240f, 0f);
            buttonRect.sizeDelta = logButtonRect.sizeDelta;
            buttonRect.localRotation = logButtonRect.localRotation;
            buttonRect.localScale = logButtonRect.localScale;

            CreateButtonText(
                buttonObject.transform,
                logButtonObject.GetComponentInChildren<TextMeshProUGUI>(true)
            );
        }

        toggleButton = buttonObject.GetComponent<Button>();
        toggleButtonBackground = buttonObject.GetComponent<Image>();
        toggleButtonText =
            buttonObject.GetComponentInChildren<TextMeshProUGUI>(true);
        if (toggleButtonText != null)
        {
            toggleButtonText.fontSizeMax = Mathf.Max(12f, toggleButtonText.fontSize);
            toggleButtonText.fontSizeMin = 12f;
            toggleButtonText.enableAutoSizing = true;
        }

        Button logButton = logButtonObject.GetComponent<Button>();
        if (toggleButton != null)
        {
            if (logButton != null)
            {
                toggleButton.colors = logButton.colors;
                toggleButton.transition = logButton.transition;
            }

            toggleButton.targetGraphic = toggleButtonBackground;
            toggleButton.onClick.RemoveListener(ToggleProgram);
            toggleButton.onClick.AddListener(ToggleProgram);
            toggleButton.transform.SetAsLastSibling();
        }

        UnityEngine.Debug.Log(
            "[ServoTightening] Program button created next to video button."
        );
    }

    private void CreateControlButtons(GameObject logButtonObject)
    {
        forwardButton = CreateControlButton(
            logButtonObject,
            ForwardButtonName,
            355f,
            HandleForwardButton
        );
        reverseButton = CreateControlButton(
            logButtonObject,
            ReverseButtonName,
            445f,
            HandleReverseButton
        );
        stopButton = CreateControlButton(
            logButtonObject,
            StopButtonName,
            535f,
            HandleStopButton
        );

        forwardButtonText = GetButtonText(forwardButton);
        reverseButtonText = GetButtonText(reverseButton);
        stopButtonText = GetButtonText(stopButton);

        SetButtonBackground(forwardButton, runningColor);
        SetButtonBackground(reverseButton, stoppedColor);
        SetButtonBackground(stopButton, warningColor);
    }

    private static Button CreateControlButton(
        GameObject templateObject,
        string objectName,
        float horizontalOffset,
        UnityEngine.Events.UnityAction onClick
    )
    {
        RectTransform templateRect =
            templateObject.GetComponent<RectTransform>();
        if (templateRect == null || templateRect.parent == null)
        {
            return null;
        }

        Transform existing = templateRect.parent.Find(objectName);
        GameObject buttonObject;
        if (existing != null)
        {
            buttonObject = existing.gameObject;
        }
        else
        {
            buttonObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button)
            );
            buttonObject.layer = templateObject.layer;

            RectTransform buttonRect =
                buttonObject.GetComponent<RectTransform>();
            buttonRect.SetParent(templateRect.parent, false);
            buttonRect.anchorMin = templateRect.anchorMin;
            buttonRect.anchorMax = templateRect.anchorMax;
            buttonRect.pivot = templateRect.pivot;
            buttonRect.anchoredPosition =
                templateRect.anchoredPosition
                + new Vector2(horizontalOffset, 0f);
            buttonRect.sizeDelta =
                new Vector2(82f, templateRect.sizeDelta.y);
            buttonRect.localRotation = templateRect.localRotation;
            buttonRect.localScale = templateRect.localScale;

            CreateButtonText(
                buttonObject.transform,
                templateObject.GetComponentInChildren<TextMeshProUGUI>(true)
            );
        }

        Button button = buttonObject.GetComponent<Button>();
        Button templateButton = templateObject.GetComponent<Button>();
        if (button != null)
        {
            if (templateButton != null)
            {
                button.colors = templateButton.colors;
                button.transition = templateButton.transition;
            }

            button.targetGraphic = buttonObject.GetComponent<Image>();
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(onClick);
            button.transform.SetAsLastSibling();
        }

        TextMeshProUGUI text = GetButtonText(button);
        if (text != null)
        {
            text.fontSize = Mathf.Min(text.fontSize, 15f);
        }

        return button;
    }

    private static TextMeshProUGUI GetButtonText(Button button)
    {
        return button != null
            ? button.GetComponentInChildren<TextMeshProUGUI>(true)
            : null;
    }

    private static void SetButtonBackground(Button button, Color color)
    {
        if (button == null)
        {
            return;
        }

        Image background = button.GetComponent<Image>();
        if (background != null)
        {
            background.color = color;
        }
    }

    private static void CreateButtonText(
        Transform buttonTransform,
        TextMeshProUGUI template
    )
    {
        GameObject textObject = new GameObject(
            "Text",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI)
        );
        textObject.layer = buttonTransform.gameObject.layer;
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.SetParent(buttonTransform, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.fontSize = template != null ? template.fontSize : 18f;
        text.raycastTarget = false;
        if (template != null && template.font != null)
        {
            text.font = template.font;
        }
    }

    private static GameObject FindSceneObject(UnityScene scene, string objectName)
    {
        Transform[] transforms = FindObjectsOfType<Transform>(true);
        foreach (Transform candidate in transforms)
        {
            if (
                candidate.gameObject.scene == scene
                && candidate.name == objectName
            )
            {
                return candidate.gameObject;
            }
        }

        return null;
    }

    private void UpdateButtonVisibility()
    {
        if (toggleButton == null || statusRealObject == null)
        {
            return;
        }

        bool realUiVisible = statusRealObject.activeInHierarchy || OfflineWorkflowActive || FieldWorkflowOwned;
        if (toggleButton.gameObject.activeSelf != realUiVisible)
        {
            toggleButton.gameObject.SetActive(realUiVisible);
        }
        SetControlButtonsVisible(realUiVisible);

        if (
            !realUiVisible
            && IsProgramActive()
            && !stopRequestedForHiddenUi
            && !lifecycleRunning
        )
        {
            stopRequestedForHiddenUi = true;
            _ = StopProgramAsync();
        }
        else if (realUiVisible)
        {
            stopRequestedForHiddenUi = false;
        }
    }

    private void SetControlButtonsVisible(bool visible)
    {
        SetButtonVisible(forwardButton, visible);
        SetButtonVisible(reverseButton, visible);
        SetButtonVisible(stopButton, visible);
    }

    private static void SetButtonVisible(Button button, bool visible)
    {
        if (
            button != null
            && button.gameObject.activeSelf != visible
        )
        {
            button.gameObject.SetActive(visible);
        }
    }

    public async void ToggleProgram()
    {
        if (OfflineWorkflowActive) { OfflineWorkflowOwner.ContinueOfflineValidation(); return; }
        if (FieldCommissioningPanel.Active != null && FieldCommissioningPanel.Active.WaitingForAssemblyConfirmation)
        { FieldCommissioningPanel.Active.ConfirmAssembly(); return; }
        if (FieldCommissioningPanel.Active != null && FieldCommissioningPanel.Active.WaitingForChassisConfirmation)
        { FieldCommissioningPanel.Active.ConfirmLegacyChassis(); return; }
        if (FieldCommissioningPanel.Active != null && FieldCommissioningPanel.Active.SemiAutomaticActive)
        { FieldCommissioningPanel.Active.ContinueSemiAutomatic(); return; }
        if (FieldWorkflowOwned) { UnityEngine.Debug.LogWarning("实物流程占用服务，请先停止流程"); return; }
        if (lifecycleRunning)
        {
            return;
        }

        if (IsProgramActive() || ProgramReady)
        {
            OperationLogTool.RecordLog(OperationType.真实运行, "请求关闭拧紧程序");
            await StopProgramAsync();
        }
        else
        {
            OperationLogTool.RecordLog(OperationType.真实运行, "请求启动拧紧程序");
            await StartProgramAsync();
        }
    }

    public Task<CommandResult> StartProgramAsync() => StartProgramCoreAsync(false);
    public Task<CommandResult> StartSimulationProgramAsync() => StartProgramCoreAsync(true);

    private async Task<CommandResult> StartProgramCoreAsync(bool simulationOnly)
    {
        if (lifecycleRunning)
        {
            return Failure("程序正在执行启动或停止操作");
        }

        lifecycleRunning = true;
        LastResponse = "正在启动拧紧程序";
        UpdateButtonState();

        try
        {
            CommandResult existing = await SendCommandInternalAsync("status");
            if (existing.Success)
            {
                var info = JsonUtility.FromJson<BridgeStatus>(existing.RawResponse);
                if (info == null || info.simulation_only != simulationOnly)
                    return ReportFailure("现有拧紧服务的实物/隔离模拟模式不匹配，请先关闭旧服务后再启动所需模式");
                if (info.contact_api_version != ContactApiVersion || info.contact_profile != ContactProfile || !info.contact_session_supported)
                    return ReportFailure("现有拧紧服务不是V4接口6，请先通过旧软件安全停止并关闭旧服务，再部署完整新版");
                if (!simulationOnly && info.contact_session_path != ContactSessionPath)
                    return ReportFailure("现有拧紧服务接触状态目录不同，不能接管；请安全关闭旧服务后由本软件启动");
                if (info.cycle_active || info.state == "RUN_FORWARD" || info.state == "RUN_REVERSE")
                    return ReportFailure("现有拧紧程序正在运行，不能接管");
                if (programProcess == null || HasOwnedProcessExited()) ownsProgramProcess = false;
                ProgramReady = true;
                SimulationOnlyService = simulationOnly;
                ApplyBridgeStatus(existing.RawResponse);
                StartStatusPolling();
                StartCurvePolling();
                LastResponse = "已连接现有拧紧程序";
                UnityEngine.Debug.Log(
                    "[ServoTightening] Attached to an existing V26 bridge."
                );
                return existing;
            }
            if (programProcess != null && !HasOwnedProcessExited())
                return ReportFailure("已有本次Python进程但控制口未响应；请先安全停止/检查日志，不重复启动第二个实例");
            if (programProcess != null) { programProcess.Dispose(); programProcess = null; ownsProgramProcess = false; }

            string projectRoot =
                Directory.GetParent(Application.dataPath)?.FullName;
            if (string.IsNullOrEmpty(projectRoot))
            {
                return ReportFailure("无法确定 Unity 项目目录");
            }

            string scriptPath = Path.Combine(projectRoot, programRelativePath);
            if (!File.Exists(scriptPath))
            {
                return ReportFailure("找不到拧紧程序: " + scriptPath);
            }

            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = pythonExecutable,
                Arguments = Quote(scriptPath),
                WorkingDirectory = projectRoot,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = false,
            };
            startInfo.EnvironmentVariables["SERVO_TOOL_IP"] = toolHost;
            startInfo.EnvironmentVariables["SERVO_TOOL_PORT"] =
                toolPort.ToString();
            startInfo.EnvironmentVariables["SERVO_BRIDGE_HOST"] = bridgeHost;
            startInfo.EnvironmentVariables["SERVO_BRIDGE_PORT"] =
                bridgePort.ToString();
            startInfo.EnvironmentVariables["SERVO_UNITY_EMBEDDED_MODE"] = "1";
            startInfo.EnvironmentVariables["SERVO_LOG_DIR"] = Path.Combine(Application.persistentDataPath, "ServoLogs");
            startInfo.EnvironmentVariables["SERVO_CONTACT_STATE_PATH"] = ContactSessionPath;
            startInfo.EnvironmentVariables["SERVO_SIMULATION_ONLY"] = simulationOnly ? "1" : "0";
            startInfo.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            startInfo.EnvironmentVariables["UNITY_ROBOT_HOST"] = "127.0.0.1";
            var robotGateway = FindObjectOfType<DobotController>();
            startInfo.EnvironmentVariables["UNITY_ROBOT_PORT"] = (robotGateway != null ? robotGateway.RobotGatewayPort : 19120).ToString();
            startInfo.EnvironmentVariables["SERVO_CURVE_HOST"] = curveHost;
            startInfo.EnvironmentVariables["SERVO_CURVE_PORT"] =
                curvePort.ToString();
            startInfo.EnvironmentVariables["SERVO_CURVE_INTERVAL"] =
                curveRefreshIntervalSeconds.ToString(
                    System.Globalization.CultureInfo.InvariantCulture
                );
            startInfo.EnvironmentVariables["SERVO_CURVE_FONT"] =
                Path.Combine(projectRoot, "Assets", "微软雅黑.ttf");
            string matplotlibConfigDirectory = Path.Combine(
                Path.GetTempPath(),
                "servo-tightening-matplotlib"
            );
            Directory.CreateDirectory(matplotlibConfigDirectory);
            startInfo.EnvironmentVariables["MPLCONFIGDIR"] =
                matplotlibConfigDirectory;

            programProcess = Process.Start(startInfo);
            ownsProgramProcess = programProcess != null;
            SimulationOnlyService = simulationOnly;
            if (programProcess == null)
            {
                return ReportFailure("Python 进程启动失败");
            }
            programProcess.OutputDataReceived += (sender, e) =>
            {
                if (string.IsNullOrEmpty(e.Data)) return;
                // 后台只入队；主线程输出才能被RuntimeConsole接收。
                if (e.Data.StartsWith("[RobotTrace]") || e.Data.StartsWith("[ContactCycle]") || e.Data.StartsWith("[ToolTrace]"))
                {
                    pythonTraceLines.Enqueue(e.Data);
                    while (pythonTraceLines.Count > 500) pythonTraceLines.TryDequeue(out _);
                }
                else Console.WriteLine(e.Data); // 保留原有其他stdout，不在界面刷屏。
            };
            programProcess.BeginOutputReadLine();

            var startupDeadline = Stopwatch.StartNew();
            for (int attempt = 0; attempt < 50 && startupDeadline.Elapsed.TotalSeconds < 15; attempt++)
            {
                if (HasOwnedProcessExited())
                {
                    int exitCode = programProcess.ExitCode;
                    programProcess.Dispose(); programProcess = null; ownsProgramProcess = false;
                    return ReportFailure("拧紧程序启动后提前退出，退出码: " + exitCode);
                }

                await Task.Delay(200);
                CommandResult status = await SendCommandInternalAsync("status");
                if (!status.Success)
                {
                    continue;
                }

                var info = JsonUtility.FromJson<BridgeStatus>(status.RawResponse);
                if (info == null || info.simulation_only != simulationOnly)
                    return ReportFailure("启动回执模式不一致，拒绝混用实物与模拟服务");
                if (info.contact_api_version != ContactApiVersion || info.contact_profile != ContactProfile ||
                    !info.contact_session_supported || (!simulationOnly && info.contact_session_path != ContactSessionPath))
                    return ReportFailure("启动回执不是完整V4接口6/固定接触目录，请安全关闭旧服务后部署整个新构建目录");
                ProgramReady = true;
                ApplyBridgeStatus(status.RawResponse);
                StartStatusPolling();
                StartCurvePolling();
                LastResponse = "拧紧程序已启动，等待控制指令";
                UnityEngine.Debug.Log(
                    "[ServoTightening] V26 bridge is ready at "
                    + $"{bridgeHost}:{bridgePort}; no motion command was sent."
                );
                return status;
            }

            return ReportFailure("拧紧程序启动超时，控制端口未就绪；保留本次进程供安全停止，不重复启动");
        }
        catch (Exception exception)
        {
            return ReportFailure("启动拧紧程序失败: " + exception.Message);
        }
        finally
        {
            lifecycleRunning = false;
            UpdateButtonState();
        }
    }

    public Task<CommandResult> ConnectToolAsync()
    {
        return SendPublicCommandAsync("connect", false);
    }

    public Task<CommandResult> QueryStatusAsync()
    {
        return SendPublicCommandAsync("status", false);
    }

    public Task<CommandResult> StopToolAsync()
    {
        return SendPublicCommandAsync("stop", false);
    }

    public Task<CommandResult> StartTighteningAsync()
    {
        return SendPublicCommandAsync("forward", true);
    }

    public async Task PrepareFieldServiceAsync(FieldCommissioningSettings settings, bool recovery = false, bool robotOnly = false, bool continuation = false)
    {
        settings.ValidatePython(); settings.ValidateRobotConnection(); settings.ValidateContactParameters();
        if (!robotOnly) settings.ValidateToolConnection();
        settings.RequireContactDirection();
        if (!ProgramReady)
        {
            pythonExecutable = settings.pythonExecutable; toolHost = settings.toolIp ?? ""; toolPort = settings.toolPort;
            var start = await StartProgramAsync();
            if (!start.Success) throw new IOException(start.Error);
        }
        var query = await QueryStatusAsync();
        if (!query.Success) throw new IOException(query.Error);
        var service = JsonUtility.FromJson<BridgeStatus>(query.RawResponse);
        if (service == null) throw new IOException("Python未返回有效服务状态");
        if (service.simulation_only) throw new IOException("当前是隔离模拟服务，请先关闭后再启动实物服务");
        if (service.contact_api_version != ContactApiVersion || service.contact_profile != ContactProfile ||
            !service.contact_session_supported || service.contact_session_path != ContactSessionPath ||
            !service.exit_optimization_supported || !service.tool_stop_confirmation_supported ||
            (!robotOnly && (service.tool_ip != settings.toolIp || service.tool_port != settings.toolPort)))
            throw new IOException("现有Python服务版本或电批地址不匹配，请先停止旧服务后重试");
        if (!service.assembly_workflow_supported) throw new IOException("Python服务缺少V4分阶段工序，请部署完整新版");
        if (!recovery && service.contact_session_blocked && !(continuation && service.contact_session_resumable))
            throw new IOException("存在未解除接触记录，请先现场解除接触并在现场面板复核；重启/改参数不能续跑。" + service.contact_session_json);
        if (!service.motion_diagnostics_supported || !service.robot_only_supported)
            throw new IOException("Python服务缺少末端测量/机械臂单测功能，请关闭旧服务并部署完整新版");
        if (settings.originalContactTiming && !service.original_timing_supported)
            throw new IOException("旧Python服务不支持原算法节奏，请停止旧服务并更新完整构建目录");
        string id = Guid.NewGuid().ToString("N");
        string json = JsonUtility.ToJson(settings);
        json = json.Substring(0, json.Length - 1) + ",\"configuration_id\":\"" + id + "\"}";
        var configured = await SendPublicCommandAsync("configure_contact:" + json, false);
        if (!configured.Success || JsonUtility.FromJson<BridgeStatus>(configured.RawResponse).configuration_id != id)
            throw new IOException("Python未确认本次接触配置: " + configured.Error);
        if (JsonUtility.FromJson<BridgeStatus>(configured.RawResponse).original_contact_timing != settings.originalContactTiming)
            throw new IOException("Python接触节奏配置回执不一致");
        if (!JsonUtility.FromJson<BridgeStatus>(configured.RawResponse).positive_x_insertion)
            throw new IOException("Python未确认新版+X卡入/-X退出方向");
        UnityEngine.Debug.Log("[实物联调] Python接触参数已确认，configuration_id=" + id);
        UnityEngine.Debug.Log("[ContactCycle][EFFECTIVE_PLAN] " + settings.ContactEffectiveSummary);
    }

    public async Task ResetContactSessionAsync(FieldCommissioningSettings settings)
    {
        if (FieldWorkflowOwned || OfflineWorkflowActive) throw new IOException("先结束当前实物/模拟流程再复核接触记录");
        await PrepareFieldServiceAsync(settings, true);
        var result = await SendPublicCommandAsync("reset_contact_session:{\"confirm_tool_free\":true}", false);
        if (!result.Success) throw new IOException(result.Error);
        var status = JsonUtility.FromJson<BridgeStatus>(result.RawResponse);
        if (status == null || status.contact_session_blocked || File.Exists(ContactSessionPath))
            throw new IOException("接触记录尚未解除，禁止继续");
    }

    public async Task RequireFieldToolReadyAsync(bool requireTool = true)
    {
        var result = await QueryStatusAsync();
        if (!result.Success) throw new IOException(result.Error);
        var status = JsonUtility.FromJson<BridgeStatus>(result.RawResponse);
        if (status == null || (requireTool && !status.tool_connected) || HasPendingToolWork(status) || status.state == "RUN_FORWARD" || status.state == "RUN_REVERSE" || status.state == "RUN_PHYSICAL")
            throw new IOException("接触服务未就绪: tool_connected=" + status?.tool_connected + " cycle_active=" + status?.cycle_active + " tool_state=" + status?.state);
    }

    public async Task WaitFieldCycleIdleAsync()
    {
        for (int i = 0; i < 30; i++)
        {
            var result = await QueryStatusAsync();
            if (!result.Success) throw new IOException(result.Error);
            var status = JsonUtility.FromJson<BridgeStatus>(result.RawResponse);
            CaptureCycleFailure(status, lastMeasuredCycleId);
            if (status != null && !HasPendingToolWork(status)) return;
            await Task.Delay(200);
        }
        throw new TimeoutException("Python接触流程未结束");
    }

    // 返回整个卡入—拧紧—退出的终态，不把命令入队或电批OK当作整个流程完成。
    public async Task<CommandResult> RunContactCycleAsync(bool simulated, CancellationToken cancellation, double timeoutSeconds = 150, bool entryPrepared = false)
    {
        return await RunMeasuredCycleAsync(simulated ? "auto_cycle_sim" : entryPrepared ? "auto_cycle:{\"entry_prepared\":true}" : "auto_cycle", simulated ? "SIMULATED_OK" : "OK", !simulated, cancellation, timeoutSeconds);
    }
    public async Task<CommandResult> RunRobotOnlyCycleAsync(bool insert, CancellationToken cancellation, double timeoutSeconds)
    {
        if (!FieldWorkflowOwned) return Failure("机械臂单测必须从现场联调入口启动");
        return await RunMeasuredCycleAsync(insert ? "robot_insert" : "robot_withdraw", "ROBOT_ONLY_DONE", false, cancellation, timeoutSeconds);
    }
    public Task<CommandResult> RunUnloadCycleAsync(CancellationToken cancellation, double timeoutSeconds)
    {
        if (!FieldWorkflowOwned) return Task.FromResult(Failure("泄力必须从现场联调入口启动"));
        return RunMeasuredCycleAsync("robot_unload", "ROBOT_ONLY_DONE", false, cancellation, timeoutSeconds);
    }
    public string LastCycleFirstError { get; private set; }
    public string LastCycleFailureJson { get; private set; }
    public string LastCycleCleanupErrors { get; private set; }
    private int lastMeasuredCycleId;
    private void CaptureCycleFailure(BridgeStatus status, int cycleId)
    {
        if (status == null || status.cycle_id != cycleId) return;
        LastCycleCleanupErrors = status.cycle_cleanup_errors;
        if (string.IsNullOrEmpty(LastCycleFirstError) && !string.IsNullOrEmpty(status.cycle_first_error))
        {
            LastCycleFirstError = status.cycle_first_error;
            LastCycleFailureJson = status.cycle_failure_json;
            UnityEngine.Debug.LogError("[ContactCycle][FIRST_FAILURE] " + (LastCycleFailureJson ?? LastCycleFirstError));
        }
    }
    public void ClearCycleFailure()
    {
        LastCycleFirstError = LastCycleFailureJson = LastCycleCleanupErrors = null;
        lastMeasuredCycleId = 0;
        assemblyConfirmation = null;
    }
    private async Task<CommandResult> RunMeasuredCycleAsync(string command, string expected, bool unlockTool, CancellationToken cancellation, double timeoutSeconds)
    {
        var evidenceSession = RunDataCapture.Current;
        ClearCycleFailure();
        if (cancellation.IsCancellationRequested) return Failure("流程已取消");
        var capabilityReply = await QueryStatusAsync();
        if (!capabilityReply.Success) return capabilityReply;
        var capability = JsonUtility.FromJson<BridgeStatus>(capabilityReply.RawResponse);
        if (capability == null || capability.contact_api_version != ContactApiVersion || capability.contact_profile != ContactProfile ||
            !capability.exit_optimization_supported || !capability.tool_stop_confirmation_supported || !capability.contact_session_supported || !capability.assembly_workflow_supported)
            return Failure("拧紧服务不是V4接口6，请先安全关闭旧服务并部署完整新版");
        CommandResult start = await SendPublicCommandAsync(command, unlockTool);
        if (!start.Success) return start;
        BridgeStatus initial = JsonUtility.FromJson<BridgeStatus>(start.RawResponse);
        if (initial == null || initial.cycle_id <= 0) return Failure("拧紧服务不支持新版auto_cycle接口，请关闭旧进程后重启");
        lastMeasuredCycleId = initial.cycle_id;
        string phase = "";
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        double pausedSeconds = 0, previousPoll = 0;
        bool wasWaiting = false;
        try
        {
            while (elapsed.Elapsed.TotalSeconds - pausedSeconds < timeoutSeconds || wasWaiting)
            {
                cancellation.ThrowIfCancellationRequested();
                CommandResult result = await QueryStatusAsync();
                if (!result.Success) throw new IOException(result.Error);
                var status = JsonUtility.FromJson<BridgeStatus>(result.RawResponse);
                if (status == null || status.contact_api_version != ContactApiVersion || status.cycle_id != initial.cycle_id || status.contact_profile != ContactProfile || status.configuration_id != initial.configuration_id)
                    throw new IOException("自动流程编号/策略/配置改变，拒绝采用其他任务结果");
                double now = elapsed.Elapsed.TotalSeconds;
                bool waiting = !string.IsNullOrEmpty(status.cycle_confirmation_json);
                if (wasWaiting || waiting) pausedSeconds += now - previousPoll;
                previousPoll = now; wasWaiting = waiting;
                assemblyConfirmation = waiting ? JsonUtility.FromJson<AssemblyConfirmation>(status.cycle_confirmation_json) : null;
                if (assemblyConfirmation != null && assemblyConfirmation.cycle_id != initial.cycle_id)
                    throw new IOException("工序确认属于其他周期");
                CaptureCycleFailure(status, initial.cycle_id);
                if (!string.IsNullOrEmpty(LastCycleFirstError)) throw new IOException(LastCycleFirstError);
                if (phase != status.cycle_phase)
                {
                    phase = status.cycle_phase;
                    UnityEngine.Debug.Log("[ContactCycle] " + phase);
                }
                if (!status.cycle_active)
                {
                    await CaptureContactEvidenceAsync(initial.cycle_id, evidenceSession);
                    return status.cycle_phase == "DONE" && status.cycle_result == expected
                        ? result : Failure("接触装配失败: " + status.cycle_result + " " + status.cycle_error);
                }
                await Task.Delay(200, cancellation);
            }
            throw new TimeoutException("卡入—拧紧—退出等待超时");
        }
        catch (Exception e)
        {
            // Request stop promptly; retrieve the frozen Python cause even if Unity was cancelled meanwhile.
            Task<CommandResult> stopping = StopToolAsync();
            try
            {
                var status = await QueryStatusAsync();
                if (status.Success) CaptureCycleFailure(JsonUtility.FromJson<BridgeStatus>(status.RawResponse), initial.cycle_id);
            }
            catch (Exception detailError) { UnityEngine.Debug.LogWarning("[ContactCycle] 取原始错误失败: " + detailError.Message); }
            try { await stopping; } catch (Exception stopError) { UnityEngine.Debug.LogWarning("[ContactCycle] 停止回执失败: " + stopError.Message); }
            await CaptureContactEvidenceAsync(initial.cycle_id, evidenceSession);
            return Failure(LastCycleFirstError ?? e.Message);
        }
        finally { assemblyConfirmation = null; }
    }

    private async Task CaptureContactEvidenceAsync(int cycleId, RunDataSession session)
    {
        try
        {
            var reply = await SendPublicCommandAsync("cycle_report", false);
            if (!reply.Success) throw new IOException(reply.Error);
            var report = JsonUtility.FromJson<BridgeStatus>(reply.RawResponse);
            if (report == null || report.cycle_id != cycleId || string.IsNullOrEmpty(report.cycle_report_json))
                throw new IOException("接触证据周期编号不一致/报告缺失");
            session?.Evidence(ContactProfile, report.cycle_report_json);
        }
        catch (Exception e) { UnityEngine.Debug.LogWarning("[ContactCycle] 接触算法证据未保存: " + e.Message); }
    }

    public Task<CommandResult> ReverseHomeAsync()
    {
        return SendPublicCommandAsync("reverse", true);
    }

    private async void HandleForwardButton()
    {
        OperationLogTool.RecordLog(OperationType.真实运行, "请求开始拧紧（仍须原运动许可/确认）");
        await ConfirmAndSendMotionAsync("forward");
    }

    private async void HandleReverseButton()
    {
        OperationLogTool.RecordLog(OperationType.真实运行, "请求电批反转回位（仍须原运动许可/确认）");
        await ConfirmAndSendMotionAsync("reverse");
    }

    private async void HandleStopButton()
    {
        if (OfflineWorkflowActive) { OfflineWorkflowOwner.CancelFullProcessValidation(); return; }
        if (FieldWorkflowOwned) { FieldCommissioningPanel.Active?.RequestStop(); return; }
        if (!ProgramReady || stopCommandRunning)
        {
            return;
        }

        ClearMotionConfirmation();
        enableRealToolMotion = false;
        stopCommandRunning = true;
        UpdateButtonState();
        try
        {
            await StopToolAsync();
            OperationLogTool.RecordLog(OperationType.真实运行, "立即停止电批请求已处理（非硬件急停）");
        }
        finally
        {
            stopCommandRunning = false;
            UpdateButtonState();
        }
    }

    private async Task ConfirmAndSendMotionAsync(string command)
    {
        if (OfflineWorkflowActive || SimulationOnlyService) { UnityEngine.Debug.LogWarning("隔离模拟期间禁止手动实物指令"); return; }
        if (FieldWorkflowOwned) { UnityEngine.Debug.LogWarning("实物流程占用电批，禁止额外手动启动"); return; }
        if (!ProgramReady || motionCommandRunning)
        {
            return;
        }

        bool confirmationValid =
            pendingMotionCommand == command
            && Time.unscaledTime < motionConfirmationExpiresAt;
        if (!confirmationValid)
        {
            pendingMotionCommand = command;
            motionConfirmationExpiresAt =
                Time.unscaledTime + MotionConfirmationSeconds;
            LastResponse = command == "forward"
                ? "请在 3 秒内再次点击“开始拧紧”确认动作"
                : "请在 3 秒内再次点击“反转回位”确认动作";
            UnityEngine.Debug.LogWarning(
                "[ServoTightening] Motion confirmation required: "
                + command
            );
            UpdateButtonState();
            return;
        }

        ClearMotionConfirmation();
        motionCommandRunning = true;
        activeMotionCommand = command;
        enableRealToolMotion = true;
        UpdateButtonState();
        try
        {
            if (command == "forward")
            {
                await StartTighteningAsync();
            }
            else
            {
                await ReverseHomeAsync();
            }
        }
        finally
        {
            enableRealToolMotion = false;
            motionCommandRunning = false;
            activeMotionCommand = "";
            UpdateButtonState();
        }
    }

    private void ClearMotionConfirmation()
    {
        pendingMotionCommand = "";
        motionConfirmationExpiresAt = 0f;
    }

    public void SetRealToolMotionEnabled(bool enabled)
    {
        enableRealToolMotion = enabled;
        UnityEngine.Debug.LogWarning(
            "[ServoTightening] Real tool motion commands "
            + (enabled ? "ENABLED." : "DISABLED.")
        );
    }

    public async Task<CommandResult> StopProgramAsync()
    {
        if (lifecycleRunning)
        {
            return Failure("程序正在执行启动或停止操作");
        }

        lifecycleRunning = true;
        enableRealToolMotion = false;
        ClearMotionConfirmation();
        LastResponse = "正在安全停止拧紧程序";
        UpdateButtonState();

        try
        {
            bool safeToClose = !ProgramReady;
            CommandResult stopResult =
                await SendCommandInternalAsync("stop");
            // Python自动流程仍可能持有机械臂权限，必须等其清理完成再结束进程。
            if (stopResult.Success)
            {
                var cycleStatus = JsonUtility.FromJson<BridgeStatus>(stopResult.RawResponse);
                for (int i = 0; cycleStatus != null && HasPendingToolWork(cycleStatus) && i < 100; i++)
                {
                    await Task.Delay(100);
                    var poll = await SendCommandInternalAsync("status");
                    if (!poll.Success) return Failure("无法确认接触装配已停止，保留程序");
                    cycleStatus = JsonUtility.FromJson<BridgeStatus>(poll.RawResponse);
                }
                if (cycleStatus != null && HasPendingToolWork(cycleStatus)) return Failure("接触装配/电批结果或停止处理尚未结束，保留程序");
            }
            if (stopResult.Success)
            {
                ApplyBridgeStatus(stopResult.RawResponse);
                safeToClose = IsSafeStoppedState(ToolState)
                    || !ToolConnected;

                for (int attempt = 0; !safeToClose && attempt < 30; attempt++)
                {
                    await Task.Delay(100);
                    CommandResult status =
                        await SendCommandInternalAsync("status");
                    if (!status.Success)
                    {
                        continue;
                    }

                    ApplyBridgeStatus(status.RawResponse);
                    safeToClose = IsSafeStoppedState(ToolState)
                        || !ToolConnected;
                }
            }

            if (!safeToClose && IsProgramActive())
            {
                LastResponse =
                    "未确认电批已停止，已保留拧紧程序，请重试停止或检查急停";
                UnityEngine.Debug.LogError(
                    "[ServoTightening] Refused to kill V26 because a safe "
                    + "tool stop was not confirmed."
                );
                return Failure(LastResponse);
            }

            StopStatusPolling();
            StopCurvePolling();
            CloseCurvePopup();
            ReleaseCurveTexture();
            if (curveImage != null)
            {
                curveImage.texture = null;
                curveImage.color = curveIdleColor;
                curveImage.gameObject.SetActive(true);
            }
            if (ownsProgramProcess)
            {
                KillOwnedProcess();
            }

            programProcess = null;
            ownsProgramProcess = false;
            ProgramReady = false;
            SimulationOnlyService = false;
            ToolConnected = false;
            ToolState = "STOPPED";
            LastResponse = "拧紧程序已关闭";
            UnityEngine.Debug.Log(
                "[ServoTightening] V26 bridge stopped after safe-stop check."
            );
            return new CommandResult(true, "", "");
        }
        finally
        {
            lifecycleRunning = false;
            UpdateButtonState();
        }
    }

    private async Task<CommandResult> SendPublicCommandAsync(
        string command,
        bool requiresMotionUnlock
    )
    {
        if (!ProgramReady)
        {
            return Failure("拧紧程序尚未启动");
        }

        if (requiresMotionUnlock && !enableRealToolMotion)
        {
            return Failure(
                "真实电批运动安全开关未解锁，已拒绝命令: " + command
            );
        }

        CommandResult result = await SendCommandInternalAsync(command);
        if (result.Success)
        {
            ApplyBridgeStatus(result.RawResponse);
            LastResponse = $"{command}: {ToolState}";
        }
        else
        {
            LastResponse = result.Error;
        }

        UpdateButtonState();
        return result;
    }

    private async Task<CommandResult> SendCommandInternalAsync(string command)
    {
        await commandGate.WaitAsync();
        try
        {
            int timeoutMs = Math.Max(
                250,
                (int)Math.Round(commandTimeoutSeconds * 1000f)
            );
            if (command.StartsWith("reset_contact_session:", StringComparison.Ordinal)) timeoutMs = Math.Max(timeoutMs, 20000);
            return await Task.Run(
                () => SendCommandBlocking(command, timeoutMs)
            );
        }
        finally
        {
            commandGate.Release();
        }
    }

    private CommandResult SendCommandBlocking(string command, int timeoutMs)
    {
        try
        {
            using (TcpClient client = new TcpClient())
            {
                client.SendTimeout = timeoutMs;
                client.ReceiveTimeout = timeoutMs;
                IAsyncResult connectResult =
                    client.BeginConnect(bridgeHost, bridgePort, null, null);
                using (connectResult.AsyncWaitHandle)
                {
                    if (!connectResult.AsyncWaitHandle.WaitOne(timeoutMs))
                    {
                        return Failure("连接拧紧程序超时");
                    }

                    client.EndConnect(connectResult);
                }

                using (NetworkStream stream = client.GetStream())
                {
                    string payload =
                        "{\"cmd\":\"" + EscapeJson(command) + "\"}\n";
                    byte[] bytes = Encoding.UTF8.GetBytes(payload);
                    stream.Write(bytes, 0, bytes.Length);

                    using (
                        StreamReader reader =
                            new StreamReader(stream, Encoding.UTF8)
                    )
                    {
                        string response = reader.ReadLine();
                        if (string.IsNullOrEmpty(response))
                        {
                            return Failure("拧紧程序没有返回数据");
                        }

                        var status = JsonUtility.FromJson<BridgeStatus>(response);
                        if (status == null || !status.ok) return Failure("拧紧服务拒绝请求: " + response);
                        return new CommandResult(true, response, "");
                    }
                }
            }
        }
        catch (Exception exception)
        {
            return Failure("拧紧程序通信失败: " + exception.Message);
        }
    }

    private void ApplyBridgeStatus(string json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return;
        }

        try
        {
            BridgeStatus status = JsonUtility.FromJson<BridgeStatus>(json);
            if (status == null)
            {
                return;
            }

            ToolConnected = status.tool_connected;
            SimulationOnlyService = status.simulation_only;
            if (!string.IsNullOrEmpty(status.state))
            {
                ToolState = status.state;
            }
            if (!string.IsNullOrEmpty(status.csv))
            {
                LastSavedCsv = status.csv;
            }
            if (!string.IsNullOrEmpty(status.png))
            {
                LastSavedPng = status.png;
            }
        }
        catch (Exception exception)
        {
            UnityEngine.Debug.LogWarning(
                "[ServoTightening] Failed to parse bridge status: "
                + exception.Message
            );
        }
    }

    private void StartStatusPolling()
    {
        if (statusCoroutine == null)
        {
            statusCoroutine = StartCoroutine(PollStatus());
        }
    }

    private void StopStatusPolling()
    {
        if (statusCoroutine != null)
        {
            StopCoroutine(statusCoroutine);
            statusCoroutine = null;
        }
        statusRequestRunning = false;
    }

    private IEnumerator PollStatus()
    {
        while (!shuttingDown && ProgramReady)
        {
            if (!statusRequestRunning)
            {
                _ = RefreshStatusAsync();
            }

            yield return new WaitForSecondsRealtime(
                Mathf.Max(0.2f, statusPollIntervalSeconds)
            );
        }

        statusCoroutine = null;
    }

    private async Task RefreshStatusAsync()
    {
        statusRequestRunning = true;
        try
        {
            CommandResult result = await SendCommandInternalAsync("status");
            if (result.Success)
            {
                ApplyBridgeStatus(result.RawResponse);
            }
            else if (HasOwnedProcessExited())
            {
                ProgramReady = false;
                ToolConnected = false;
                ToolState = "STOPPED";
                LastResponse = "拧紧程序已经退出";
                StopStatusPolling();
                StopCurvePolling();
                CloseCurvePopup();
                ReleaseCurveTexture();
                if (curveImage != null)
                {
                    curveImage.texture = null;
                    curveImage.color = curveIdleColor;
                    curveImage.gameObject.SetActive(true);
                }
            }

            UpdateButtonState();
        }
        finally
        {
            statusRequestRunning = false;
        }
    }

    private void UpdateButtonState()
    {
        bool offline = OfflineWorkflowActive;
        bool assemblyWaiting = !offline && FieldCommissioningPanel.Active != null && FieldCommissioningPanel.Active.WaitingForAssemblyConfirmation;
        bool chassisWaiting = !offline && FieldCommissioningPanel.Active != null && FieldCommissioningPanel.Active.WaitingForChassisConfirmation;
        bool semi = offline || FieldWorkflowOwned || assemblyWaiting || chassisWaiting || (FieldCommissioningPanel.Active != null && FieldCommissioningPanel.Active.SemiAutomaticActive);
        bool waiting = offline ? OfflineWorkflowOwner.OfflineWaitingForContinue : assemblyWaiting || chassisWaiting || semi && FieldCommissioningPanel.Active.WaitingForContinue;
        if (toggleButton != null)
        {
            toggleButton.interactable = semi ? waiting && !lifecycleRunning : !FieldWorkflowOwned && !lifecycleRunning;
        }

        if (toggleButtonText != null)
        {
            toggleButtonText.text = semi ? (waiting ? (offline ? "继续（模拟）" : assemblyWaiting ? AssemblyConfirmationLabel : chassisWaiting ? "确认底盘" : "确认准备") : "流程执行中") : lifecycleRunning
                ? (IsProgramActive() ? "安全停止..." : "启动中...")
                : (ProgramReady || IsProgramActive()
                    ? "关闭拧紧服务"
                    : "启动拧紧服务");
        }

        if (toggleButtonBackground != null)
        {
            toggleButtonBackground.color = semi ? (waiting ? warningColor : runningColor) : lifecycleRunning
                ? warningColor
                : (ProgramReady || IsProgramActive()
                    ? runningColor
                    : stoppedColor);
        }

        bool controlsReady = ProgramReady && !lifecycleRunning;
        bool motionReady = controlsReady && ToolConnected && !FieldWorkflowOwned && !offline && !SimulationOnlyService;
        if (forwardButton != null)
        {
            forwardButton.interactable =
                motionReady && !motionCommandRunning;
        }
        if (reverseButton != null)
        {
            reverseButton.interactable =
                motionReady && !motionCommandRunning;
        }
        if (stopButton != null)
        {
            stopButton.interactable =
                (offline || FieldWorkflowOwned || controlsReady) && !stopCommandRunning;
        }

        if (forwardButtonText != null)
        {
            forwardButtonText.text =
                pendingMotionCommand == "forward"
                ? "再次确认"
                : (activeMotionCommand == "forward"
                    ? "执行中..."
                    : "开始拧紧");
        }
        if (reverseButtonText != null)
        {
            reverseButtonText.text =
                pendingMotionCommand == "reverse"
                ? "再次确认"
                : (activeMotionCommand == "reverse"
                    ? "执行中..."
                    : "反转回位");
        }
        if (stopButtonText != null)
        {
            stopButtonText.text =
                stopCommandRunning ? "停止中..." : "立即停止";
        }
    }

    private void StartCurvePolling()
    {
        if (curveImage == null || curveCoroutine != null)
        {
            return;
        }

        receivedFirstCurve = false;
        nextCurveErrorLogTime = 0f;
        curveImage.texture = null;
        curveImage.color = Color.black;
        curveImage.gameObject.SetActive(true);
        curveCoroutine = StartCoroutine(PollCurveImage());
    }

    private void StopCurvePolling()
    {
        if (curveCoroutine != null)
        {
            StopCoroutine(curveCoroutine);
            curveCoroutine = null;
        }
        curveRequestRunning = false;
        receivedFirstCurve = false;
    }

    private IEnumerator PollCurveImage()
    {
        while (!shuttingDown && ProgramReady)
        {
            if (curveImage != null && !curveRequestRunning)
            {
                yield return FetchCurveImage();
            }

            yield return new WaitForSecondsRealtime(
                Mathf.Max(0.1f, curveRefreshIntervalSeconds)
            );
        }

        curveCoroutine = null;
    }

    private IEnumerator FetchCurveImage()
    {
        curveRequestRunning = true;

        using (
            UnityWebRequest request =
                UnityWebRequestTexture.GetTexture(curveImageUrl, false)
        )
        {
            request.timeout = Mathf.Max(
                1,
                Mathf.RoundToInt(curveRequestTimeoutSeconds)
            );
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                if (!ProgramReady)
                {
                    curveRequestRunning = false;
                    yield break;
                }

                Texture2D previousTexture = latestCurveTexture;
                latestCurveTexture =
                    DownloadHandlerTexture.GetContent(request);
                if (curveImage != null)
                {
                    curveImage.texture = latestCurveTexture;
                    curveImage.color = Color.white;
                }
                if (
                    curvePopupImage != null
                    && curvePopupOverlay != null
                    && curvePopupOverlay.activeSelf
                )
                {
                    curvePopupImage.texture = latestCurveTexture;
                    curvePopupImage.color = Color.white;
                }

                if (previousTexture != null)
                {
                    Destroy(previousTexture);
                }

                if (!receivedFirstCurve)
                {
                    receivedFirstCurve = true;
                    UnityEngine.Debug.Log(
                        "[ServoTightening] First live torque curve received: "
                        + $"{latestCurveTexture.width}x"
                        + $"{latestCurveTexture.height}."
                    );
                }
            }
            else if (
                ProgramReady
                && Time.realtimeSinceStartup >= nextCurveErrorLogTime
            )
            {
                UnityEngine.Debug.LogWarning(
                    "[ServoTightening] Waiting for live torque curve: "
                    + request.error
                );
                nextCurveErrorLogTime =
                    Time.realtimeSinceStartup + 2f;
            }
        }

        curveRequestRunning = false;
    }

    private void ReleaseCurveTexture()
    {
        if (latestCurveTexture == null)
        {
            return;
        }

        Destroy(latestCurveTexture);
        latestCurveTexture = null;
        if (curvePopupImage != null)
        {
            curvePopupImage.texture = null;
            curvePopupImage.color = Color.black;
        }
    }

    private bool IsProgramActive()
    {
        if (ProgramReady && !ownsProgramProcess)
        {
            return true;
        }

        return programProcess != null && !HasOwnedProcessExited();
    }

    private bool HasOwnedProcessExited()
    {
        if (programProcess == null)
        {
            return true;
        }

        try
        {
            return programProcess.HasExited;
        }
        catch
        {
            return true;
        }
    }

    private static bool IsSafeStoppedState(string state)
    {
        switch ((state ?? "").Trim().ToUpperInvariant())
        {
            case "IDLE":
            case "STOP":
            case "STOPPED":
            case "MONITOR":
            case "HOME_READY":
            case "OK":
            case "NG_SLIP":
            case "JAM":
            case "JAM_WARN":
            case "NG_DEVICE":
                return true;
            default:
                return false;
        }
    }

    private static bool HasPendingToolWork(BridgeStatus status)
        => status.cycle_active || status.result_processing || status.operation_busy || status.stop_in_progress;

    private static string GetHierarchyPath(Transform current)
    {
        string path = current.name;
        while (current.parent != null)
        {
            current = current.parent;
            path = current.name + "/" + path;
        }

        return path;
    }

    private void KillOwnedProcess()
    {
        if (programProcess == null)
        {
            return;
        }

        try
        {
            if (!programProcess.HasExited)
            {
                programProcess.Kill();
                programProcess.WaitForExit(2000);
            }
        }
        catch (Exception exception)
        {
            UnityEngine.Debug.LogWarning(
                "[ServoTightening] Failed to terminate owned V26 process: "
                + exception.Message
            );
        }
        finally
        {
            programProcess.Dispose();
        }
    }

    private static CommandResult Failure(string error)
    {
        return new CommandResult(false, "", error);
    }

    private CommandResult ReportFailure(string error)
    {
        LastResponse = error;
        UnityEngine.Debug.LogError("[ServoTightening] " + error);
        return Failure(error);
    }

    private static string Quote(string value)
    {
        return "\"" + value.Replace("\"", "\\\"") + "\"";
    }

    private static string EscapeJson(string value)
    {
        return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    private void OnApplicationQuit()
    {
        shuttingDown = true;
        StopStatusPolling();
        StopCurvePolling();
        CloseCurvePopup();
        ReleaseCurveTexture();

        if (!IsProgramActive())
        {
            return;
        }

        int timeoutMs = Math.Max(
            500,
            (int)Math.Round(commandTimeoutSeconds * 1000f)
        );
        CommandResult stop = SendCommandBlocking("stop", timeoutMs);
        bool safeToClose = !ProgramReady;
        if (stop.Success)
        {
            var cycle = JsonUtility.FromJson<BridgeStatus>(stop.RawResponse);
            if (cycle != null && HasPendingToolWork(cycle))
            {
                UnityEngine.Debug.LogError("退出时接触流程尚未结束，保留Python进程；请先在软件中停止并确认，不把退出当作停稳。");
                return;
            }
            ApplyBridgeStatus(stop.RawResponse);
            safeToClose =
                IsSafeStoppedState(ToolState) || !ToolConnected;

            for (int attempt = 0; !safeToClose && attempt < 25; attempt++)
            {
                Thread.Sleep(100);
                CommandResult status =
                    SendCommandBlocking("status", timeoutMs);
                if (!status.Success)
                {
                    continue;
                }

                ApplyBridgeStatus(status.RawResponse);
                safeToClose =
                    IsSafeStoppedState(ToolState) || !ToolConnected;
            }
        }

        if (ownsProgramProcess && safeToClose)
        {
            KillOwnedProcess();
        }
        else if (ownsProgramProcess)
        {
            UnityEngine.Debug.LogError(
                "[ServoTightening] Unity is exiting, but the V26 process "
                + "was kept alive because a safe tool stop was not confirmed."
            );
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        // In-flight continuations still release this managed gate; disposing here races them.
    }
}
