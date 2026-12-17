using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public partial class DobotController
{
    public bool FieldWorkflowActive { get; private set; }
    private FieldCommissioningSettings fieldSettings;
    private bool OriginalContactTimingActive => FieldWorkflowActive && fieldSettings != null && fieldSettings.originalContactTiming;
    private bool VendorContactTimingActive => FieldWorkflowActive && fieldSettings != null && fieldSettings.positiveXInsertionConfirmed;
    public void CheckFieldHealth()
    {
        if (!FieldWorkflowActive) return;
        if (stopLatched) throw new OperationCanceledException("机械臂停止已锁存");
        RequireRobotReady(true);
        fieldSettings.CheckJoints(CopyRobotState().joints);
    }
    public bool IsDashboardConnected => tcpClient != null && tcpClient.Connected;
    public void ConfigureFieldConnection(FieldCommissioningSettings settings)
    {
        if (settings == null) throw new ArgumentNullException(nameof(settings));
        settings.ValidateRobotConnection();
        if (FieldWorkflowActive || ExternalControlActive)
            throw new InvalidOperationException("流程正在执行，不能修改机械臂连接配置");
        if (ViewConnecting) throw new InvalidOperationException("机械臂正在连接，请等待完成或先取消连接");
        if (!DeviceTcpConnection.AbsentOrMatches(tcpClient, settings.robotIp, settings.dashboardPort) ||
            !DeviceTcpConnection.AbsentOrMatches(feedbackClient, settings.robotIp, settings.feedbackPort))
            throw new InvalidOperationException("请先明确断开旧机械臂连接，再按JSON重新连接；" + DescribeFieldConnection(settings));
        robotIP = settings.robotIp;
        dashboardPort = settings.dashboardPort;
        feedbackPort = settings.feedbackPort;
    }
    public string DescribeFieldConnection(FieldCommissioningSettings settings) =>
        $"JSON期望控制 {settings.robotIp}:{settings.dashboardPort} / 反馈 {settings.robotIp}:{settings.feedbackPort}；" +
        $"实际控制 {DeviceTcpConnection.Describe(tcpClient)} / 反馈 {DeviceTcpConnection.Describe(feedbackClient)}";
    public bool FieldConnectedTo(FieldCommissioningSettings s)
    {
        return s != null && DeviceTcpConnection.Matches(tcpClient, s.robotIp, s.dashboardPort) &&
            DeviceTcpConnection.Matches(feedbackClient, s.robotIp, s.feedbackPort);
    }
    public string InspectFieldFeedback()
    {
        if (!controlModeConfirmed) throw new InvalidOperationException("RequestControl尚未成功，不能开始实物流程");
        if (ExternalControlActive) throw new InvalidOperationException("外部算法正在占用机械臂");
        RequireRobotReady(false);
        var s = CopyRobotState();
        return $"mode={s.mode} age_s={s.age_s:F3} id={s.command_id} user={s.user} tool={s.tool} six_force_online={s.six_force_online} joints_deg=[{Numbers(s.joints)}] pose_mm_deg=[{Numbers(s.pose)}] force_N_Nm=[{Numbers(s.force)}]";
    }
    public void BeginFieldWorkflow(FieldCommissioningSettings settings)
    {
        ContactAcquisitionError = null;
        ContactWorkflowError = null;
        if (FieldWorkflowActive || ExternalControlActive) throw new InvalidOperationException("机械臂已有任务占用");
        settings.ValidateRobotMotion(false); // 只申请机器人；具体动作参数由实际任务检查。
        InspectFieldFeedback();
        settings.CheckJoints(CopyRobotState().joints);
        fieldSettings = settings.Copy();
        contactTool = settings.toolNumber;
        contactUser = settings.userNumber;
        hardForceN = settings.forceLimitN; hardMomentNm = settings.momentLimitNm; lateralTriggerN = settings.lateralLimitN;
        allowExternalRealMotion = false; // 只在正式接触阶段开放
        stopLatched = false; commandEpoch++;
        trajectoryEndpoint = null;
        FieldWorkflowActive = true;
    }
    public void PermitFieldContact(bool enabled)
    {
        if (enabled && !FieldWorkflowActive) throw new InvalidOperationException("未持有实物流程权限");
        if (enabled)
        {
            fieldSettings.RequireContactDirection();
            if (fieldSettings.feedbackPort != 30004)
                throw new InvalidOperationException("真实接触要求30004高频反馈，请修改现场JSON的feedbackPort并重新连接（30005为200ms周期）");
            RequireContactSensor();
        }
        allowExternalRealMotion = enabled;
    }
    public async Task ConfirmFieldIdleAsync(CancellationToken cancel)
    {
        if (!FieldWorkflowActive) throw new InvalidOperationException("未持有实物流程权限");
        // 与已有Dashboard请求串行排队，明确停止交接前已经送出的指令；不是只看一帧空闲反馈。
        Debug.Log("[实物联调][PRE_MOTION_STOP] 开始前停止确认；本次现场流程尚未发送MovJ偏移/路径指令");
        try { await StopOwnedRobotAsync(); }
        catch
        {
            Debug.LogError("[实物联调][PRE_MOTION_STOP_FAILED] 开始前停止确认失败；本次现场流程未发送MovJ偏移/路径指令");
            throw;
        }
        cancel.ThrowIfCancellationRequested();
        RequireRobotReady(false);
        Debug.Log("[实物联调] 开始前机器人停止/空闲已确认");
    }
    public Task EndFieldWorkflowAsync() => EndFieldWorkflowAsync(0.01);
    internal async Task EndFieldWorkflowAsync(double recoveryStopSpeed)
    {
        allowExternalRealMotion = false;
        Debug.Log("[实物联调][END_STOP] 流程收尾停止确认");
        await StopFieldMotionAsync(recoveryStopSpeed);
        if (ExternalControlActive) throw new InvalidOperationException("外部接触流程未释放，保持锁定");
        FieldWorkflowActive = false;
    }
    public Task StopFieldMotionAsync() => StopFieldMotionAsync(0.01);
    internal async Task StopFieldMotionAsync(double recoveryStopSpeed)
    {
        stopLatched = true; commandEpoch++; allowExternalRealMotion = false;
        await StopOwnedRobotAsync(recoveryStopSpeed);
    }
    public Task MoveFieldJointsAsync(double[] target, FieldCommissioningSettings settings, CancellationToken cancel)
        => MoveFieldJointsAsync(target, settings, cancel, null, null);

    public async Task MoveFieldJointsAsync(double[] target, FieldCommissioningSettings settings, CancellationToken cancel, Action beforeSend, int? acceleration)
    {
        if (!FieldWorkflowActive || ExternalControlActive) throw new InvalidOperationException("当前阶段不允许关节运动");
        settings.CheckJoints(target);
        RequireRobotReady(false);
        var initial = CopyRobotState().joints;
        settings.CheckJoints(initial);
        for (int i = 0; i < 6; i++)
            if (Math.Abs(target[i] - initial[i]) > settings.maxJointStepDeg)
                throw new InvalidOperationException($"J{i+1}单步变化超过{settings.maxJointStepDeg}度，请使用已验证的细分路径");
        cancel.ThrowIfCancellationRequested();
        int epoch = commandEpoch;
        await ExchangeDashboardAsync(SpeedCommand(settings.robotSpeedPercent), true);
        cancel.ThrowIfCancellationRequested();
        if (epoch != commandEpoch || stopLatched) throw new OperationCanceledException("机械臂已停止");
        beforeSend?.Invoke();
        string accel = acceleration.HasValue ? $", a={acceleration.Value}" : "";
        string moveCommand = "MovJ(joint={" + Numbers(target) + "}" + accel + ", cp=0)";
        Debug.Log("[实物联调][MOVJ_REQUEST] 即将请求下发（不是已到位）: " + moveCommand);
        ulong motionId = ParseCommandId(await ExchangeDashboardAsync(moveCommand, true, beforeWrite: beforeSend));
        long afterAck = CopyRobotState().sequence;
        Debug.Log("[实物联调][机械臂] command_id=" + motionId + " actual_deg=[" + Numbers(initial) + "] target_deg=[" + Numbers(target) + "]");
        var timer = System.Diagnostics.Stopwatch.StartNew();
        double stableSince = -1;
        while (timer.Elapsed.TotalSeconds < settings.jointTimeoutSeconds)
        {
            cancel.ThrowIfCancellationRequested();
            if (epoch != commandEpoch || stopLatched) throw new OperationCanceledException("机械臂阶段已停止");
            RequireRobotReady(true);
            var s = CopyRobotState();
            settings.CheckJoints(s.joints);
            bool reached = s.mode == 5 && s.sequence > afterAck && s.command_id == motionId;
            for (int i = 0; i < 6; i++)
                reached &= Math.Abs(s.joints[i] - target[i]) <= settings.jointToleranceDeg;
            if (reached)
            {
                if (stableSince < 0) stableSince = timer.Elapsed.TotalSeconds;
                if (timer.Elapsed.TotalSeconds - stableSince >= 0.3)
                {
                    trajectoryEndpoint = new TrajectoryEndpoint { id = motionId, afterAck = afterAck,
                        joints = (double[])target.Clone(), user = s.user, tool = s.tool };
                    Debug.Log("[实物联调][机械臂] 到位 actual_deg=[" + Numbers(s.joints) + "]"); return;
                }
            }
            else stableSince = -1;
            await Task.Delay(50, cancel);
        }
        throw new TimeoutException("机械臂实际到位超时");
    }

    public Action MechEyeContactHold()
    {
        var origin = VisionHoldSample(false);
        return () =>
        {
            var state = VisionHoldSample(false);
            if (stopLatched || state.mode != 5 || state.command_id != origin.command_id ||
                state.hold_generation != origin.hold_generation || state.connection_generation != origin.connection_generation ||
                state.user != origin.user || state.tool != origin.tool || state.epoch != origin.epoch)
                throw new InvalidOperationException("视觉对位后停稳状态或控制权发生变化，禁止进入 V4");
            RequireFieldJointsNear(origin.joints, fieldSettings.jointToleranceDeg);
        };
    }

    public void ValidateMechEyeCapture(MechEyeMotionTarget target, FieldCommissioningSettings settings)
    {
        var options = settings.mecheye;
        options.Validate(true);
        var state = VisionHoldSample(alignmentLimit: options.alignmentHoldSpeedDegS);
        if (state.mode != 5 || target == null || target.tcp_index != options.wrenchTool ||
            state.connection_generation != target.connection_generation || state.hold_generation != target.hold_generation ||
            state.epoch != target.epoch || state.user != target.user || state.tool != target.tool ||
            state.command_id.ToString(System.Globalization.CultureInfo.InvariantCulture) != target.command)
            throw new InvalidOperationException("拍摄后设备、命令或静止状态已变化，请重新拍摄");
        RequireFreshVisionTarget(target, options);
        CheckPoseDifference(target.tcp, target.pose, options.maxTravelMm, options.maxRotationDeg, "对位目标");
    }

    private static void RequireFreshVisionTarget(MechEyeMotionTarget target, MechEyeFieldOptions options)
    {
        if (!DateTimeOffset.TryParse(target.utc, out var captured))
            throw new ArgumentException("缺少拍摄时间");
        double age = (DateTimeOffset.UtcNow - captured).TotalSeconds;
        if (age < 0 || age > options.maxAgeSeconds) throw new InvalidOperationException("视觉目标已过期，请重新拍摄");
    }

    private static double[] RotationQuaternion(double[] p)
    {
        double k = Math.PI / 360;
        double x = p[3]*k, y = p[4]*k, z = p[5]*k;
        double cx = Math.Cos(x), cy = Math.Cos(y), cz = Math.Cos(z);
        double sx = Math.Sin(x), sy = Math.Sin(y), sz = Math.Sin(z);
        return new[] {sx*cy*cz-cx*sy*sz, cx*sy*cz+sx*cy*sz, cx*cy*sz-sx*sy*cz, cx*cy*cz+sx*sy*sz};
    }

    private static void CheckPoseDifference(double[] a, double[] b, double distanceLimit, double angleLimit, string label)
    {
        if (a == null || b == null || a.Length != 6 || b.Length != 6 ||
            Array.Exists(a, v => !Finite(v)) || Array.Exists(b, v => !Finite(v)))
            throw new ArgumentException(label + "缺少有效六维位姿");
        double square = 0, dot = 0;
        var qa = RotationQuaternion(a); var qb = RotationQuaternion(b);
        for (int i=0; i<3; i++) square += (a[i]-b[i])*(a[i]-b[i]);
        for (int i=0; i<4; i++) dot += qa[i]*qb[i];
        double angle = 360 / Math.PI * Math.Acos(Math.Min(1, Math.Abs(dot)));
        if (Math.Sqrt(square) > distanceLimit || angle > angleLimit)
            throw new InvalidOperationException($"{label}差值 {Math.Sqrt(square):F2} mm / {angle:F2}°，上限 {distanceLimit} mm / {angleLimit}°");
    }

    public async Task MoveMechEyeTargetAsync(MechEyeMotionTarget target, FieldCommissioningSettings settings, CancellationToken cancel)
    {
        if (!FieldWorkflowActive || ExternalControlActive) throw new InvalidOperationException("缺少现场运动权限");
        var options = settings.mecheye;
        options.Validate(true);
        var origin = VisionHoldSample(false, alignmentLimit: options.alignmentHoldSpeedDegS);
        void CheckHold()
        {
            cancel.ThrowIfCancellationRequested();
            RequireFreshVisionTarget(target, options);
            var now = VisionHoldSample(false, alignmentLimit: options.alignmentHoldSpeedDegS);
            if (stopLatched || now.mode != 5 || now.connection_generation != target.connection_generation ||
                now.hold_generation != target.hold_generation || now.command_id != origin.command_id ||
                now.epoch != origin.epoch || now.user != target.user || now.tool != target.tool)
                throw new InvalidOperationException("下发前静止反馈或控制权已变化");
        }
        CheckHold();
        if (target.tcp_index != options.wrenchTool) throw new ArgumentException("拍摄 TCP 与现场配置不一致");
        string frame = $"user=0,tool={options.wrenchTool}";
        var flange = ParseValues(await ExchangeDashboardAsync("GetPose(user=0,tool=0)", true));
        CheckPoseDifference(flange, target.flange, .5, .2, "法兰与拍摄时");
        var tcp = ParseValues(await ExchangeDashboardAsync($"GetPose({frame})", true));
        CheckPoseDifference(tcp, target.tcp, .5, .2, "TCP 与拍摄时");
        CheckPoseDifference(tcp, target.pose, options.maxTravelMm, options.maxRotationDeg, "本次 TCP 运动");
        CheckHold();
        string ik = $"InverseKin({Numbers(target.pose)},useJointNear=1,jointNear={{{Numbers(origin.joints)}}},{frame})";
        var joints = ParseValues(await ExchangeDashboardAsync(ik, true));
        settings.CheckJoints(joints);
        if (settings.userNumber != 0)
        {
            string workingFrame = $"user={settings.userNumber},tool={options.wrenchTool}";
            var userPose = ParseValues(await ExchangeDashboardAsync($"PositiveKin({Numbers(joints)},{workingFrame})", true));
            CheckHold();
            var userIk = $"InverseKin({Numbers(userPose)},useJointNear=1,jointNear={{{Numbers(origin.joints)}}},{workingFrame})";
            joints = ParseValues(await ExchangeDashboardAsync(userIk, true));
            settings.CheckJoints(joints);
            Debug.Log($"[实物联调][VISION_USER_FRAME] {workingFrame} pose={Numbers(userPose)}");
        }
        var fk = ParseValues(await ExchangeDashboardAsync($"PositiveKin({Numbers(joints)},{frame})", true));
        CheckPoseDifference(fk, target.pose, .5, .2, "逆解正算复核");
        CheckHold();
        Debug.Log($"[实物联调][VISION_IK] session={target.session} record={target.record} {frame} pose={Numbers(target.pose)} joints={Numbers(joints)}");
        await MoveFieldJointsAsync(joints, settings, cancel, CheckHold, options.accelerationPercent);
        cancel.ThrowIfCancellationRequested();
        var reached = ParseValues(await ExchangeDashboardAsync($"GetPose({frame})", true));
        CheckPoseDifference(reached, target.pose, 1, 1, "实测到位");
        Debug.Log("[实物联调][VISION_REACHED] " + Numbers(reached));
    }
}
