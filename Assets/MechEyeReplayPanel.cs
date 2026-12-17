using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

// A read-only RunScene view. Target numbers refer to the current mission order.
public sealed class MechEyeReplayPanel : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Serializable]
    private class Result
    {
        public string state, message, captured_utc, base_issue, alignment_state, alignment_message;
        public float[] alignment_pose;
        public int alignment_tool;
        public MechEyeMotionTarget motion;
        public float[] base_mm;
        public float spread_mm;
        public int sample, target, width, height;
        public float[] camera_mm;
        public int[] pixel;
        public float confidence;
    }

    private TMP_FontAsset font;
    private RectTransform body, selection, marker;
    private RawImage image;
    private TMP_Text heading, status;
    private MissionController mission;
    private Action close;
    private Process process;
    private UnityWebRequest activeRequest;
    private Texture2D texture;
    private string readyFile, session, endpoint;
    private readonly Dictionary<(int, int), RectInt> regions = new Dictionary<(int, int), RectInt>();
    private int sample = 1, target = 1, revision, width, height, imageSample;
    private int targetKey;
    private bool dragging, liveMode, capturePending;
    private int gatewayPort, captureNumber;
    private string measurementJson, savedPath;
    private RectTransform sourceRow;
    private TMP_Text saveNotice;
    private TMP_InputField referenceInput;
    private string logPath, lastEvent, fieldOptionsJson, recordPath;
    private MechEyeMotionTarget motionTarget;
    private readonly object logLock = new object();
    private float startupTime, captureTime;
    private volatile string logFailure;
    private bool reportedLogFailure;
    private void Trace(string phase, string detail)
    {
        string entry = $"{phase} target={target} sample={sample} {detail}";
        if (logFailure != null && !reportedLogFailure)
        {
            reportedLogFailure = true;
            UnityEngine.Debug.LogWarning("[MechEye] 会话文件写入失败 " + logFailure + "，后续事件记录在 Unity 日志");
        }
        if (entry == lastEvent) return;
        lastEvent = entry;
        if (reportedLogFailure || logPath == null) UnityEngine.Debug.LogWarning("[MechEye] " + entry);
        WriteLine(logPath, entry);
    }
    private void WriteLine(string path, string line)
    {
        if (path == null || string.IsNullOrEmpty(line)) return;
        try { lock (logLock) File.AppendAllText(path, DateTime.UtcNow.ToString("O") + " " + line + Environment.NewLine); }
        catch (IOException e) { logFailure = e.Message; }
        catch (UnauthorizedAccessException e) { logFailure = e.Message; }
    }
    private void SubmitMotion()
    {
        if (motionTarget == null || savedPath == null || recordPath == null || measurementJson == null || dragging ||
            imageSample != sample || process == null || process.HasExited ||
            (CurrentTarget != null ? CurrentTarget.GetInstanceID() : -target) != targetKey)
        { saveNotice.text = "请先确认、保存当前接头的有效扳手位姿"; Trace("motion_refused", saveNotice.text); return; }
        var field = FieldCommissioningPanel.Active;
        try
        {
            if (field == null) throw new InvalidOperationException("现场联调组件未就绪");
            motionTarget.session = session;
            motionTarget.record = recordPath;
            field.StartMechEyeAlignment(motionTarget, fieldOptionsJson, target);
            Trace("motion_handoff", recordPath);
            close();
        }
        catch (Exception e) { saveNotice.text = e.Message; Trace("motion_refused", e.ToString()); }
    }
    private float[] measuredBase;
    private int RegionFrame => liveMode ? 0 : sample;

    private DobotController visionRobot;
    public void SetRobotGateway(DobotController robot)
    {
        visionRobot = robot;
        gatewayPort = robot != null ? robot.VisionGatewayPort : 0;
    }
    internal static string VisionResources(string root)
    {
        string local = Path.Combine(root, "ExternalCode");
        if (Path.DirectorySeparatorChar != '/') return local;
        string configured = Environment.GetEnvironmentVariable("MECHEYE_EXTERNAL_CODE");
        string old = Path.Combine("TEST1211-v1.16-ubuntu", "ExternalCode");
        string previous = Path.Combine("MechEye-Measure-1211", "ExternalCode");
        string software = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "software");
        string[] candidates = string.IsNullOrWhiteSpace(configured)
            ? new[] { local, Path.Combine(root, "..", old), Path.Combine(root, "..", previous),
                Path.Combine(software, old), Path.Combine(software, previous) }
            : new[] { configured };
        foreach (string dir in candidates)
        {
            if (File.Exists(Path.Combine(dir, "TCP-IP-Python-V4-feature-v4-optimization", "梅卡曼德", "best.pt")))
                return Path.GetFullPath(dir);
        }
        throw new FileNotFoundException("找不到已有视觉模型 best.pt。请保留旧版，设置 MECHEYE_EXTERNAL_CODE 为旧版 ExternalCode 目录。已检查：" + string.Join("，", candidates));
    }

    private Vector2 start;
    private const int SampleCount = 5;
    private int MissionCount => mission?.mission?.targets?.Count ?? 0;

    public bool OpenedInRealMode { get; private set; }

    public void Open(TMP_FontAsset uiFont, MissionController controller, bool realMode, Action live, Action dismiss)
    {
        OpenedInRealMode = realMode;
        font = uiFont;
        mission = controller;
        close = dismiss;
        var root = (RectTransform)transform;
        Place(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        GetComponent<Image>().color = new Color(0.01f, 0.03f, 0.06f, 0.94f);
        body = Child(root, "VisionPanel");
        Place(body, new Vector2(.06f, .05f), new Vector2(.94f, .95f), Vector2.zero, Vector2.zero);
        var bar = Row(body, "Sources", 0);
        sourceRow = bar;
        Button(bar, "梅卡曼德离线回放", () => StartView(false));
        if (realMode) Button(bar, "梅卡曼德现场测量", () => StartView(true));
        if (realMode) Button(bar, "RealSense 现场视频", () => { close(); live(); });
        Button(bar, "关闭", () => close());
        heading = Label(bar, "请选择视觉来源");
        if (!realMode) StartView(false);
    }

    private void StartView(bool useCamera)
    {
        if (image != null)
        {
            if (liveMode == useCamera) return;
            StopView();
            foreach (Transform child in body)
                if (child != sourceRow) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            regions.Clear();
        }
        liveMode = useCamera;
        capturePending = false;
        captureNumber = 0;
        sample = liveMode ? 0 : 1;
        target = 1;
        endpoint = readyFile = null;
        var controls = Row(body, "Targets", 46);
        if (liveMode)
        {
            Button(controls, "拍摄三帧", BeginCapture);
            Button(controls, "确认目标并保存", SaveMeasurement);
            Button(controls, "执行视觉对位（直达）", SubmitMotion);
        }
        else
        {
            Button(controls, "上一样本", () => SwitchSample(-1));
            Button(controls, "下一样本", () => SwitchSample(1));
        }
        Button(controls, "上一目标", () => SwitchTarget(-1));
        Button(controls, "下一目标", () => SwitchTarget(1));
        Button(controls, "清除框选", () => { regions.Remove((RegionFrame, targetKey)); Invalidate(); });
        status = Label(body, "");
        Place(status.rectTransform, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, liveMode ? 82 : 48));
        if (liveMode)
        {
            var reference = Row(body, "BaseReference", 90);
            Label(reference, "已知参考点（可选）· 基座 XYZ / mm");
            var field = Child(reference, "ReferenceXYZ");
            field.gameObject.AddComponent<Image>().color = new Color(.10f, .18f, .24f);
            referenceInput = field.gameObject.AddComponent<TMP_InputField>();
            var value = (TextMeshProUGUI)Label(field, "");
            Place(value.rectTransform, Vector2.zero, Vector2.one, new Vector2(6, 0), new Vector2(-6, 0));
            referenceInput.textViewport = field;
            referenceInput.textComponent = value;
            referenceInput.lineType = TMP_InputField.LineType.SingleLine;
            referenceInput.characterLimit = 96;
            referenceInput.onValueChanged.AddListener(_ => { savedPath = recordPath = null; });
            var fieldLayout = field.gameObject.AddComponent<LayoutElement>();
            fieldLayout.flexibleWidth = 1;
            saveNotice = Label(body, "请核对黄色点；参考值可输入用空格分隔的三个数。");
            Place(saveNotice.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 82), new Vector2(0, 116));
        }
        var viewport = Child(body, "Frame");
        Place(viewport, Vector2.zero, Vector2.one, new Vector2(0, liveMode ? 118 : 52), new Vector2(0, liveMode ? -138 : -96));
        var rect = Child(viewport, "SampleImage");
        image = rect.gameObject.AddComponent<RawImage>();
        image.color = Color.black;
        var fitter = rect.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 4f / 3f;
        selection = Child(rect, "TargetROI");
        var box = selection.gameObject.AddComponent<Image>();
        box.color = new Color(1f, .75f, .05f, .20f);
        box.raycastTarget = false;
        var outline = selection.gameObject.AddComponent<Outline>();
        outline.effectColor = Color.yellow;
        outline.effectDistance = new Vector2(2, 2);
        marker = Child(rect, "MeasuredCenter");
        var dot = marker.gameObject.AddComponent<Image>();
        dot.color = Color.yellow;
        dot.raycastTarget = false;
        if (MissionCount > 0) target = Mathf.Clamp(mission.currentMissionIndex + 1, 1, MissionCount);
        if (mission != null) mission.OnMissionIndexChanged += FollowMissionTarget;
        Invalidate();
        logPath = lastEvent = logFailure = null;
        reportedLogFailure = false;
        session = Guid.NewGuid().ToString("N");
        try
        {
            string logDir = Path.Combine(Application.persistentDataPath, "MechEyeDiagnostics");
            Directory.CreateDirectory(logDir);
            logPath = Path.Combine(logDir, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + session + ".log");
            File.WriteAllText(logPath, "");
            UnityEngine.Debug.Log("[MechEye] 本次诊断日志 " + logPath);
            Button(controls, "日志路径", () => { GUIUtility.systemCopyBuffer = logPath; status.text = "已复制日志路径 " + logPath; });
            string root = Directory.GetParent(Application.dataPath).FullName;
            string script = Path.Combine(root, "ExternalCode", "mecheye_replay_server.py");
            if (!File.Exists(script)) throw new FileNotFoundException("缺少回放服务", script);
            bool windows = Path.DirectorySeparatorChar == '\\';
            string resources = VisionResources(root);
            string bundledPython = Path.Combine(resources, "MechEye-runtime-linux-x86_64", "bin", "python");
            string python = liveMode ? Environment.GetEnvironmentVariable("MECHEYE_LIVE_PYTHON") : null;
            if (!liveMode) python = Environment.GetEnvironmentVariable("MECHEYE_PYTHON");
            if (string.IsNullOrWhiteSpace(python))
            {
                string relative = windows ? "Scripts/python.exe" : "bin/python";
                string local = Path.Combine(resources, liveMode ? ".mecheye-live-env" : ".mecheye-env", relative);
                if (!windows && File.Exists(bundledPython)) python = bundledPython;
                else python = File.Exists(local) ? local : Environment.GetEnvironmentVariable("MECHEYE_PYTHON");
                if (!windows && string.IsNullOrWhiteSpace(python) && !liveMode)
                {
                    string livePython = Path.Combine(resources, ".mecheye-live-env", relative);
                    if (File.Exists(livePython)) python = livePython;
                }
                if (string.IsNullOrWhiteSpace(python)) python = windows ? "python" : "/usr/bin/python3";
            }
            startupTime = Time.realtimeSinceStartup;
            readyFile = Path.Combine(Application.temporaryCachePath, "mecheye-" + session + ".port");
            string serverArgs = liveMode ? $" --live --gateway-port {gatewayPort}" : "";
            var info = new ProcessStartInfo(python,
                $"-B \"{script}\" --session {session} --port 0 --ready-file \"{readyFile}\"{serverArgs}")
            { WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true };
            if (python == bundledPython)
            {
                info.EnvironmentVariables.Remove("PYTHONHOME");
                info.EnvironmentVariables.Remove("PYTHONPATH");
                info.EnvironmentVariables["PYTHONNOUSERSITE"] = "1";
            }
            info.EnvironmentVariables["MECHEYE_EXTERNAL_CODE"] = resources;
            info.EnvironmentVariables["PYTHONUTF8"] = "1";
            info.EnvironmentVariables["YOLO_CONFIG_DIR"] = Path.Combine(Application.temporaryCachePath, "MechEyeYOLO");
            fieldOptionsJson = null;
            if (liveMode)
            {
                var options = FieldCommissioningPanel.Active?.ReadVisionOptions() ?? new MechEyeFieldOptions();
                options.ValidateCamera();
                try
                {
                    options.Validate(false);
                    visionRobot?.ConfigureAlignmentHoldSpeed(options.alignmentHoldSpeedDegS);
                    info.EnvironmentVariables.Remove("MECHEYE_ALIGNMENT_ISSUE");
                }
                catch (ArgumentException e)
                {
                    info.EnvironmentVariables["MECHEYE_ALIGNMENT_ISSUE"] = e.Message;
                    Trace("alignment_config", e.Message);
                }
                fieldOptionsJson = JsonUtility.ToJson(options);
                info.EnvironmentVariables["MECHEYE_FIELD_OPTIONS"] = fieldOptionsJson;
            }
            Trace("launch", $"live={liveMode} python={python} resources={resources} gateway={gatewayPort} options={fieldOptionsJson}");
            info.RedirectStandardOutput = info.RedirectStandardError = true;
            info.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            info.StandardOutputEncoding = info.StandardErrorEncoding = System.Text.Encoding.UTF8;
            info.EnvironmentVariables["PYTHONUNBUFFERED"] = "1";
            string sessionLog = logPath;
            process = new Process { StartInfo = info };
            process.OutputDataReceived += (_, e) => WriteLine(sessionLog, e.Data);
            process.ErrorDataReceived += (_, e) => WriteLine(sessionLog, e.Data);
            process.Start();
            process.BeginOutputReadLine(); process.BeginErrorReadLine();
            StartCoroutine(Poll());
        }
        catch (Exception ex) { Fail("无法启动回放服务：" + ex.Message); }
    }

    private void SwitchSample(int step)
    {
        sample = (sample - 1 + step + SampleCount) % SampleCount + 1;
        ClearImage();
        Invalidate();
    }

    private void SwitchTarget(int step)
    {
        int count = MissionCount > 0 ? MissionCount : SampleCount;
        target = (target - 1 + step + count) % count + 1;
        TargetChanged();
    }

    private void FollowMissionTarget(int previous, int current)
    {
        if (current < 0 || current >= MissionCount) return;
        target = current + 1;
        TargetChanged();
    }

    private void BeginCapture()
    {
        if (endpoint == null || process == null || process.HasExited)
        { status.text = "测量服务尚未就绪，请稍后重试"; return; }
        capturePending = true;
        captureTime = Time.realtimeSinceStartup;
        sample = ++captureNumber;
        Trace("capture_request", "");
        ClearImage();
        Invalidate();
    }

    private void TargetChanged()
    {
        if (liveMode)
        {
            referenceInput.text = "";
            sample = 0;
            capturePending = false;
            ClearImage();
        }
        Invalidate();
    }

    [Serializable]
    private class ObservationLabel
    {
        public string target_name, session, saved_utc;
        public int target_number;
        public bool has_reference;
        public float[] reference_base_mm, residual_base_mm;
        public float error_norm_mm;
    }

    private void SaveMeasurement()
    {
        if (measurementJson == null || dragging || savedPath != null ||
            imageSample != sample || process == null || process.HasExited ||
            (CurrentTarget != null ? CurrentTarget.GetInstanceID() : -target) != targetKey)
        { saveNotice.text = savedPath ?? "请先拍摄并框选唯一、稳定的目标"; return; }
        try
        {
            var label = new ObservationLabel { target_name = CurrentTarget != null ? CurrentTarget.name : $"观察点 {target}",
                target_number = target, session = session, saved_utc = DateTime.UtcNow.ToString("O") };
            string reference = referenceInput.text.Trim();
            if (reference.Length > 0)
            {
                if (measuredBase == null) throw new IOException("缺少基座测量；清空参考值可保存仅相机记录");
                var parts = reference.Split(new[] { ' ', ',', '，', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 3) throw new FormatException("请输入基座 X Y Z 三个毫米数值");
                var expected = new float[3];
                var residual = new float[3];
                for (int i = 0; i < 3; i++)
                {
                    if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out expected[i]) ||
                        float.IsInfinity(expected[i]) || float.IsNaN(expected[i]))
                        throw new FormatException("参考坐标必须为有限数值");
                    residual[i] = measuredBase[i] - expected[i];
                }
                label.has_reference = true;
                label.reference_base_mm = expected;
                label.residual_base_mm = residual;
                label.error_norm_mm = new Vector3(residual[0], residual[1], residual[2]).magnitude;
                if (float.IsInfinity(label.error_norm_mm)) throw new FormatException("参考坐标超出可计算范围");
            }
            string directory = Path.Combine(Application.persistentDataPath, "MechEyeMeasurements");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff") + "-" + Guid.NewGuid().ToString("N") + ".json");
            string temp = path + ".tmp";
            try
            {
                File.WriteAllText(temp, "{\"target\":" + JsonUtility.ToJson(label) + ",\"measurement\":" + measurementJson + "}");
                File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
            savedPath = (label.has_reference ? $"位置误差 {label.error_norm_mm:F2} mm　" : "") + "已保存：" + path;
            recordPath = path;
            Trace("saved", path);
            saveNotice.text = savedPath;
            UnityEngine.Debug.Log("[MechEye] " + savedPath);
        }
        catch (Exception e) { saveNotice.text = "保存失败：" + e.Message; Trace("save_error", e.ToString()); }
    }

    private Transform CurrentTarget => target <= MissionCount ? mission.mission.targets[target - 1] : null;
    private void Invalidate()
    {
        revision++;
        dragging = false;
        var point = CurrentTarget;
        targetKey = point != null ? point.GetInstanceID() : -target;
        measuredBase = null;
        motionTarget = null;
        measurementJson = savedPath = recordPath = null;
        if (liveMode) saveNotice.text = "保存前请核对黄色点落在接头上。";
        string prefix = liveMode ? (sample == 0 ? "现场只读　" : $"现场拍照 {sample}　") : $"样本 {sample}/{SampleCount}　";
        heading.text = prefix + (point != null
            ? $"工艺目标 {target} · {point.name}" : liveMode ? $"观察点 {target}" : $"练习目标 {target}");
        marker.gameObject.SetActive(false);
        selection.gameObject.SetActive(false);
        status.text = liveMode ? (sample == 0 ? "停稳后点击“拍摄三帧”" : "正在读取本次拍摄…") : "正在读取离线测量…";
        if (activeRequest != null) activeRequest.Abort();
    }

    private IEnumerator Poll()
    {
        while (process != null && !process.HasExited)
        {
            if (endpoint == null)
            {
                if (!File.Exists(readyFile)) { if (Time.realtimeSinceStartup - startupTime > 30) { Fail("视觉服务启动超时，请关闭后重开"); yield break; } yield return new WaitForSecondsRealtime(.2f); continue; }
                if (!int.TryParse(File.ReadAllText(readyFile), out int port) || port < 1 || port > 65535)
                { Fail("回放服务端口无效"); yield break; }
                endpoint = $"http://127.0.0.1:{port}";
            }
            var point = CurrentTarget;
            if ((point != null ? point.GetInstanceID() : -target) != targetKey) TargetChanged();
            if (liveMode && sample == 0) { yield return new WaitForSecondsRealtime(.2f); continue; }
            int version = revision;
            string query = $"?session={session}&sample={sample}&target={target}";
            if (regions.TryGetValue((RegionFrame, targetKey), out RectInt roi))
                query += $"&roi={roi.x},{roi.y},{roi.width},{roi.height}";
            if (liveMode && capturePending)
            {
                capturePending = false;
                using (var req = new UnityWebRequest(endpoint + "/capture" + query, "POST"))
                {
                    req.downloadHandler = new DownloadHandlerBuffer();
                    yield return Send(req);
                    if (version != revision) { if (sample > 0) capturePending = true; continue; }
                    if (!Good(req))
                    {
                        sample = 0;
                        Invalidate();
                        Fail("拍摄请求失败，请稍后重新拍摄：" + req.downloadHandler.text);
                        continue;
                    }
                }
            }
            string payload = null;
            Result result = null;
            using (var req = UnityWebRequest.Get(endpoint + "/result" + query))
            {
                yield return Send(req);
                if (revision != version) continue;
                if (Good(req))
                {
                    payload = req.downloadHandler.text;
                    try { result = JsonUtility.FromJson<Result>(payload); }
                    catch (ArgumentException e) { Trace("result_decode", e.Message); }
                }
                if (result == null || result.sample != sample || result.target != target)
                    Fail($"视觉结果无效 HTTP {req.responseCode} {req.error} {req.downloadHandler.text}");
            }
            if (result != null && result.sample == sample && result.target == target)
            {
                if (result.state == "error") Fail("视觉测量失败：" + result.message);
                else if (liveMode && result.state == "loading" && Time.realtimeSinceStartup - captureTime > 120)
                { Fail("采集或识别超过 120 秒，请关闭并重开视觉窗口"); yield break; }
                else if (result.state == "loading") Fail(liveMode ? "正在采集三帧并运行识别模型…" : "正在读取样本并运行识别模型…");
                else
                {
                    if (imageSample != sample)
                    {
                        using (var req = UnityWebRequestTexture.GetTexture(endpoint + "/latest.jpg" + query))
                        {
                            yield return Send(req);
                            if (version != revision) continue;
                            if (Good(req))
                            {
                                texture = DownloadHandlerTexture.GetContent(req);
                                image.texture = texture;
                                image.color = Color.white;
                                imageSample = sample;
                                width = result.width;
                                height = result.height;
                                image.GetComponent<AspectRatioFitter>().aspectRatio = (float)width / height;
                            }
                            else Fail("无法读取本次样本画面");
                        }
                    }
                    if (imageSample == sample && !dragging)
                    {
                        ShowResult(result);
                        Trace("result", $"state={result.state} roi={roi} spread_mm={result.spread_mm:F2} base={result.base_issue} alignment={result.alignment_state} {result.alignment_message} {result.message}");
                        if (liveMode && result.state == "measured" && marker.gameObject.activeSelf) measurementJson = payload;
                    }
                }
            }
            float until = Time.realtimeSinceStartup + .7f;
            while (revision == version && Time.realtimeSinceStartup < until) yield return null;
        }
        Fail("视觉服务已断开，退出码 " + (process != null ? process.ExitCode.ToString() : "未知") + "，关闭后重新打开可重试。");
    }

    private IEnumerator Send(UnityWebRequest request)
    {
        activeRequest = request;
        request.timeout = 4;
        yield return request.SendWebRequest();
        activeRequest = null;
    }
    private bool Good(UnityWebRequest request) => request.result == UnityWebRequest.Result.Success &&
        request.GetResponseHeader("X-Replay-Session") == session;

    private void ShowResult(Result result)
    {
        if (regions.TryGetValue((RegionFrame, targetKey), out RectInt rect))
            DrawBox(new Vector2((float)rect.x / width, (float)rect.y / height),
                new Vector2((float)rect.xMax / width, (float)rect.yMax / height));
        marker.gameObject.SetActive(false);
        switch (result.state)
        {
            case "measured":
                var xyz = result.camera_mm;
                if (xyz == null || xyz.Length != 3 || result.pixel == null || result.pixel.Length != 2)
                { Fail("回放测量数据不完整"); break; }
                var center = new Vector2((float)result.pixel[0] / width, 1f - (float)result.pixel[1] / height);
                Place(marker, center, center, new Vector2(-4, -4), new Vector2(4, 4));
                marker.gameObject.SetActive(true);
                status.text = $"已测量　相机坐标（mm）　X {xyz[0]:F2}　Y {xyz[1]:F2}　Z {xyz[2]:F2}　置信度 {result.confidence:P0}";
                if (liveMode)
                {
                    var b = measuredBase = result.base_mm;
                    string robot = b != null && b.Length == 3 ? $"基座实测 XYZ（mm，补偿前） {b[0]:F3}, {b[1]:F3}, {b[2]:F3}" : "仅相机坐标 · " + result.base_issue;
                    status.text += $"\n{robot}　　三帧最大点距 {result.spread_mm:F2} mm";
                    motionTarget = result.alignment_state == "ok" ? result.motion : null;
                    if (!string.IsNullOrEmpty(result.alignment_state))
                    {
                        string goal = result.alignment_pose?.Length == 6 ? string.Join(", ", Array.ConvertAll(result.alignment_pose, v => v.ToString("F3"))) : "";
                        status.text += "\n" + result.alignment_message;
                        if (goal.Length > 0) status.text += $" · Tool {result.alignment_tool} 基座目标 mm/° [{goal}]";
                    }
                    if (DateTimeOffset.TryParse(result.captured_utc, out var taken))
                        status.text += $"　拍摄于 {taken.LocalDateTime:HH:mm:ss}";
                }
                break;
            case "unstable": status.text = $"三帧波动 {result.spread_mm:F2} mm，重新拍摄或缩小选框"; break;
            case "select_roi": status.text = "在图上按住左键拖框，选择当前目标。绿色轮廓有深度，白色轮廓缺少有效深度。"; break;
            case "no_depth": status.text = string.IsNullOrEmpty(result.message) ? "仅识别到轮廓，框内没有有效三维坐标" : result.message; break;
            case "no_target": status.text = "框内未识别到目标"; break;
            case "ambiguous": status.text = "框内有多个候选，请缩小范围"; break;
            default: Fail("未知回放结果"); break;
        }
    }

    private void Fail(string message)
    {
        Trace("status", message);
        measurementJson = recordPath = null;
        motionTarget = null;
        ClearImage();
        marker.gameObject.SetActive(false);
        selection.gameObject.SetActive(false);
        dragging = false;
        status.text = message;
    }

    private Vector2 Position(PointerEventData e)
    {
        var rect = image.rectTransform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var p);
        return new Vector2(Mathf.InverseLerp(rect.rect.xMin, rect.rect.xMax, p.x),
            1f - Mathf.InverseLerp(rect.rect.yMin, rect.rect.yMax, p.y));
    }
    public void OnBeginDrag(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || imageSample == 0 ||
            !RectTransformUtility.RectangleContainsScreenPoint(image.rectTransform, e.pressPosition, e.pressEventCamera)) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(image.rectTransform, e.pressPosition, e.pressEventCamera, out var p);
        var rect = image.rectTransform.rect;
        start = new Vector2(Mathf.InverseLerp(rect.xMin, rect.xMax, p.x), 1 - Mathf.InverseLerp(rect.yMin, rect.yMax, p.y));
        dragging = true;
        marker.gameObject.SetActive(false);
        status.text = "松开鼠标，测量框内目标";
        DrawBox(start, Position(e));
    }
    public void OnDrag(PointerEventData e) { if (dragging) DrawBox(start, Position(e)); }
    public void OnEndDrag(PointerEventData e)
    {
        if (!dragging) return;
        var end = Position(e);
        var min = Vector2.Min(start, end);
        var max = Vector2.Max(start, end);
        var a = new Vector2Int(Mathf.FloorToInt(min.x * width), Mathf.FloorToInt(min.y * height));
        var b = new Vector2Int(Mathf.CeilToInt(max.x * width), Mathf.CeilToInt(max.y * height));
        if (b.x - a.x >= 10 && b.y - a.y >= 10) regions[(RegionFrame, targetKey)] = new RectInt(a, b - a);
        else regions.Remove((RegionFrame, targetKey));
        Invalidate();
    }
    private void DrawBox(Vector2 a, Vector2 b)
    {
        Place(selection, new Vector2(Mathf.Min(a.x,b.x), 1 - Mathf.Max(a.y,b.y)),
            new Vector2(Mathf.Max(a.x,b.x), 1 - Mathf.Min(a.y,b.y)), Vector2.zero, Vector2.zero);
        selection.gameObject.SetActive(true);
    }

    private void ClearImage()
    {
        if (image != null) { image.texture = null; image.color = Color.black; }
        if (texture != null) Destroy(texture);
        texture = null;
        imageSample = 0;
    }
    private void OnDisable() { StopView(); }

    private void StopView()
    {
        if (mission != null) mission.OnMissionIndexChanged -= FollowMissionTarget;
        var request = activeRequest;
        activeRequest = null;
        request?.Abort();
        StopAllCoroutines();
        request?.Dispose();
        ClearImage();
        try
        {
            if (process != null && !process.HasExited) { process.Kill(); process.WaitForExit(1500); }
            if (readyFile != null && File.Exists(readyFile)) File.Delete(readyFile);
        }
        catch (Exception ex) { UnityEngine.Debug.LogWarning("[MechEye] " + ex.Message); }
        finally { process?.Dispose(); process = null; }
    }

    private static RectTransform Child(Transform parent, string name)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.gameObject.layer = parent.gameObject.layer;
        return rect;
    }
    private static void Place(RectTransform rect, Vector2 min, Vector2 max, Vector2 lo, Vector2 hi)
    {
        rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = lo; rect.offsetMax = hi;
    }
    private static RectTransform Row(RectTransform parent, string name, float offset)
    {
        var row = Child(parent, name);
        Place(row, new Vector2(0, 1), Vector2.one, new Vector2(0, -offset-40), new Vector2(0, -offset));
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 8; layout.childControlWidth = true; layout.childControlHeight = true;
        return row;
    }
    private TMP_Text Label(RectTransform parent, string value)
    {
        var text = Child(parent, "Label").gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = 20; text.enableAutoSizing = true; text.fontSizeMin = 12; text.fontSizeMax = 20;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }
    private void Button(RectTransform parent, string label, Action action)
    {
        var button = Child(parent, label);
        var background = button.gameObject.AddComponent<Image>();
        background.color = new Color(.07f, .31f, .49f);
        var control = button.gameObject.AddComponent<Button>();
        control.targetGraphic = background;
        control.onClick.AddListener(() => action());
        var layout = button.gameObject.AddComponent<LayoutElement>();
        layout.preferredWidth = label.Length * 21 + 24;
        Place(Label(button, label).rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
    }
}
