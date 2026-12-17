using System;
using System.IO;
using System.Net;
using UnityEngine;

[Serializable]
public sealed class FieldCommissioningSettings
{
    public const string FileName = "field-commissioning.json";
    public string pythonExecutable = "/usr/bin/python3";
    public string robotIp = "192.168.192.19";
    public int dashboardPort = 29999, feedbackPort = 30004;
    public string toolIp = "192.168.192.21";
    public int toolPort = 1200;
    public string chassisIp = "192.168.192.5", liftIp = "192.168.192.88";
    public int liftPort = 502, toolNumber = 1;
    public int userNumber = 0;
    // 仅用于人工解除接触复核，两次 Stop 均使用同一次配置快照。
    public double contactRecoveryStopSpeedDegS = 0.01;
    public MechEyeFieldOptions mecheye = new MechEyeFieldOptions();
    public float visionJ1Deg = 0, visionJ2Deg = 0;
    public float robotSpeedPercent = 1, jointToleranceDeg = 0.2f, jointTimeoutSeconds = 90;
    // 默认不授予任何关节运动范围。现场依据实际型号/软限位填写六个轴范围后才能运动。
    public float[] jointMinDeg = new float[6], jointMaxDeg = new float[6];
    // 对已规划路径自适应细分的角度步长，不限制整段粗定位的总转角。
    public float maxJointStepDeg = 5;
    public float insertionMm = 20, withdrawalMm = 20, contactSpeedMmS = 1.2f, contactStepMm = 2;
    // 0 = 按本次动作计算；旧JSON显式填写的时限继续保留，不能悄悄覆盖。
    public float contactStageTimeoutSeconds = 0, tightenTimeoutSeconds = 60;
    public float exitStageTimeoutSeconds = 0;
    // Existing lateralLimitN remains the hard ceiling; never silently raise 20 to vendor 26.
    public float contactLateralTrigger = 18, contactLateralClear = 12, contactLateralSlow = 12;
    public bool positiveXInsertionConfirmed = false;
    public float beforeTightenSeconds = 5, beforeExitSeconds = 5;
    public float forceLimitN = 30, momentLimitNm = 10, lateralLimitN = 20;
    public float chassisTimeoutSeconds = 120, chassisStartTimeoutSeconds = 10;
    // 缺少新字段的旧JSON仍默认为false，即保留任务状态确认，不静默降级。
    public bool useLegacyChassisTiming = false;
    public ChassisLegacyTiming legacyChassisTiming = new ChassisLegacyTiming();
    public float chassisSpeedMS = 0.3f, chassisTurnRadS = 0.5f, liftSpeedMmS = 50;
    public float liftMinMm = 0, liftMaxMm = 0; // 无默认行程授权，包含升降任务时必须填写。
    public int firstTarget = 1;
    // 显式测试模式：原脚本的有限时长ServoP节奏；不改变粗定位路径。
    public bool originalContactTiming = false;

    public FieldCommissioningSettings Copy() => JsonUtility.FromJson<FieldCommissioningSettings>(JsonUtility.ToJson(this));
    public static FieldCommissioningSettings Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith("{", StringComparison.Ordinal))
            throw new ArgumentException("现场配置必须为JSON对象，不能是null/数组/空文本");
        var settings = new FieldCommissioningSettings();
        JsonUtility.FromJsonOverwrite(json, settings); // missing new fields keep explicit defaults, NOT zero
        return settings;
    }
    public static FieldCommissioningSettings ReadRobotConnectionFile(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("未找到现场JSON，请先在“现场联调 / 参数”保存参数，再连接机械臂。", path);
        var settings = Parse(File.ReadAllText(path));
        settings.ValidateRobotConnection(); // 连接不依赖Python安装、运动限位或其他设备参数。
        return settings;
    }
    public void ValidateRobotConnection()
    {
        if (!IPAddress.TryParse(robotIp, out var ip) ||
            (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && robotIp.Split('.').Length != 4))
            throw new ArgumentException("JSON的robotIp必须为有效的数字IP地址");
        if (dashboardPort < 1 || dashboardPort > 65535 || feedbackPort < 1 || feedbackPort > 65535)
            throw new ArgumentException("JSON的控制/反馈端口（dashboardPort、feedbackPort）必须为1~65535");
    }
    public void RequireContactDirection()
    {
        if (!positiveXInsertionConfirmed) throw new ArgumentException("新版方向与旧版相反：请核对+X卡入/-X退出，勾选新版方向并保存参数");
    }
    public double ContactCycleBudget => ContactBudget(true) + ContactBudget(false) + tightenTimeoutSeconds + beforeTightenSeconds + beforeExitSeconds + 60 + 35;
    public double EffectiveInsertionSpeed => Math.Min(.4, contactSpeedMmS);
    public double EffectiveExitSpeed => Math.Min(.6, contactSpeedMmS);
    public string ContactEffectiveSummary =>
        $"V4：卡入速度上限{EffectiveInsertionSpeed:F2}mm/s，段长≤{Math.Min(.10, contactStepMm):F2}mm；" +
        $"退出速度上限{EffectiveExitSpeed:F2}mm/s，段长≤{Math.Min(.15, contactStepMm):F2}mm。\n" +
        "联合轴向/横向/合力/力矩减载；平移试探0.025mm，最多12轮/20s，总搜索路径≤1.20mm、横向偏移≤0.30mm。\n" +
        "微倾/齿位找正未启用，不影响普通装配。预算0为自动估算；速度/步长为上限，人工确认等待另计。";
    public static void Range(float x, float min, float max, string name)
    {
        if (float.IsNaN(x) || float.IsInfinity(x) || x < min || x > max)
            throw new ArgumentException(name + $"必须在[{min}, {max}]内且为有限数值");
    }
    public void Validate(bool motion, bool contactBudget = true)
    {
        foreach (var ip in new[] { robotIp, toolIp, chassisIp, liftIp })
            if (!IPAddress.TryParse(ip, out _)) throw new ArgumentException("设备IP不是有效地址: " + ip);
        foreach (int port in new[] { dashboardPort, feedbackPort, toolPort, liftPort })
            if (port < 1 || port > 65535) throw new ArgumentException("端口必须为1~65535");
        if (string.IsNullOrWhiteSpace(pythonExecutable) || !Path.IsPathRooted(pythonExecutable) || !File.Exists(pythonExecutable))
            throw new ArgumentException("请填写已安装Python的可执行文件绝对路径");
        if (toolNumber < 0 || toolNumber > 50 || firstTarget < 1) throw new ArgumentException("工具编号/目标编号无效");
        Range(robotSpeedPercent, 1, 10, "调试速度百分比");
        if (robotSpeedPercent != Math.Truncate(robotSpeedPercent)) throw new ArgumentException("调试速度百分比必须为整数");
        if (userNumber < 0 || userNumber > 50) throw new ArgumentException("User编号必须为0~50");
        Range(visionJ1Deg, -5, 5, "J1偏移"); Range(visionJ2Deg, -5, 5, "J2偏移");
        Range(jointToleranceDeg, 0.01f, 1, "关节到位误差"); Range(jointTimeoutSeconds, 1, 600, "关节超时");
        Range(maxJointStepDeg, 0.01f, 10, "相邻关节目标最大差值");
        Range(insertionMm, 0, 100, "卡入距离"); Range(withdrawalMm, 0, 100, "退出距离");
        Range(contactSpeedMmS, 0.1f, 5, "接触速度"); Range(contactStepMm, 0.1f, 5, "接触步长");
        // V2实际段长还受有效速度*0.25s约束，不用未封顶的请求值计算段时长。
        Range(contactStageTimeoutSeconds, 0, 600, "接触阶段超时"); Range(tightenTimeoutSeconds, 1, 300, "拧紧超时");
        Range(exitStageTimeoutSeconds, 0, 600, "优化退出超时");
        Range(beforeTightenSeconds, 0, 60, "拧紧前等待"); Range(beforeExitSeconds, 0, 60, "退出前等待");
        Range(forceLimitN, 0.1f, 30, "力上限"); Range(momentLimitNm, 0.1f, 10, "力矩上限");
        Range(lateralLimitN, 0.1f, forceLimitN, "横向阈值");
        Range(contactLateralTrigger, 0.01f, 30, "横向搜索触发评价值");
        Range(contactLateralClear, 0, 30, "横向搜索解除评价值");
        Range(contactLateralSlow, 0, contactLateralTrigger, "横向减速评价值");
        if (contactLateralClear >= contactLateralTrigger || contactLateralTrigger >= Math.Min(26, lateralLimitN))
            throw new ArgumentException("横向评价须满足：解除值 < 搜索触发值 < 硬停止值（lateralLimitN）");
        Range(chassisTimeoutSeconds, 1, 600, "底盘超时"); Range(chassisStartTimeoutSeconds, 1, 60, "底盘启动超时");
        if (legacyChassisTiming == null) legacyChassisTiming = new ChassisLegacyTiming();
        if (useLegacyChassisTiming) legacyChassisTiming.Validate();
        Range(chassisSpeedMS, 0.01f, 0.3f, "底盘速度"); Range(chassisTurnRadS, 0.01f, 0.5f, "底盘角速度");
        Range(liftSpeedMmS, 1, 50, "升降速度");
        Range(liftMinMm, -10000, 10000, "升降下限"); Range(liftMaxMm, -10000, 10000, "升降上限");
        if (jointMinDeg == null || jointMaxDeg == null || jointMinDeg.Length != 6 || jointMaxDeg.Length != 6)
            throw new ArgumentException("关节上下限分别必须填写6个角度");
        for (int i = 0; i < 6; i++)
        {
            Range(jointMinDeg[i], -360, 360, "关节下限"); Range(jointMaxDeg[i], -360, 360, "关节上限");
            if (motion && jointMinDeg[i] >= jointMaxDeg[i]) throw new ArgumentException("实物运行前必须依据设备填写六轴关节上下限");
        }
        if (contactBudget) ValidateContactBudget(true, true);
    }
    // 以下入口按实际动作使用，避免公共Validate把无关设备/阶段绑在一起。
    public void ValidatePython()
    {
        if (string.IsNullOrWhiteSpace(pythonExecutable) || !Path.IsPathRooted(pythonExecutable) || !File.Exists(pythonExecutable))
            throw new ArgumentException("请填写已安装Python的可执行文件绝对路径");
    }
    public void ValidateRobotMotion(bool jointMoves = true)
    {
        ValidateRobotConnection();
        if (toolNumber < 0 || toolNumber > 50 || userNumber < 0 || userNumber > 50)
            throw new ArgumentException("User/Tool编号必须为0~50");
        if (jointMoves)
        {
            Range(robotSpeedPercent, 1, 10, "调试速度百分比");
            if (robotSpeedPercent != Math.Truncate(robotSpeedPercent)) throw new ArgumentException("调试速度百分比必须为整数");
            Range(jointToleranceDeg, .01f, 1, "关节到位误差"); Range(jointTimeoutSeconds, 1, 600, "关节超时");
            Range(maxJointStepDeg, .01f, 10, "规划采样步长");
        }
        Range(forceLimitN, .1f, 30, "力上限"); Range(momentLimitNm, .1f, 10, "力矩上限");
        Range(lateralLimitN, .1f, forceLimitN, "横向硬限");
        if (jointMinDeg == null || jointMaxDeg == null || jointMinDeg.Length != 6 || jointMaxDeg.Length != 6)
            throw new ArgumentException("关节上下限分别必须填写6个角度");
        for (int i = 0; i < 6; i++)
        {
            Range(jointMinDeg[i], -360, 360, "关节下限"); Range(jointMaxDeg[i], -360, 360, "关节上限");
            if (jointMinDeg[i] >= jointMaxDeg[i]) throw new ArgumentException("实物运行前必须依据设备填写六轴关节上下限");
        }
    }
    public void ValidateVision()
    { Range(visionJ1Deg, -5, 5, "J1偏移"); Range(visionJ2Deg, -5, 5, "J2偏移"); }
    public void ValidateToolConnection()
    {
        if (!IPAddress.TryParse(toolIp, out _) || toolPort < 1 || toolPort > 65535)
            throw new ArgumentException("电批IP/端口无效");
    }
    public void ValidateChassis()
    {
        if (!IPAddress.TryParse(chassisIp, out _)) throw new ArgumentException("底盘IP无效");
        Range(chassisTimeoutSeconds, 1, 600, "底盘超时"); Range(chassisStartTimeoutSeconds, 1, 60, "底盘启动超时");
        Range(chassisSpeedMS, .01f, .3f, "底盘速度"); Range(chassisTurnRadS, .01f, .5f, "底盘角速度");
        if (useLegacyChassisTiming) (legacyChassisTiming ?? (legacyChassisTiming = new ChassisLegacyTiming())).Validate();
    }
    public void ValidateLift()
    {
        if (!IPAddress.TryParse(liftIp, out _) || liftPort < 1 || liftPort > 65535) throw new ArgumentException("升降IP/端口无效");
        Range(liftSpeedMmS, 1, 50, "升降速度"); Range(liftMinMm, -10000, 10000, "升降下限"); Range(liftMaxMm, -10000, 10000, "升降上限");
        if (liftMaxMm <= liftMinMm) throw new ArgumentException("包含升降任务，须填写实际行程上下限");
    }
    public void ValidateContactParameters()
    {
        Range(contactSpeedMmS, .1f, 5, "接触速度"); Range(contactStepMm, .001f, 5, "接触步长");
        Range(forceLimitN, .1f, 30, "力上限"); Range(momentLimitNm, .1f, 10, "力矩上限");
        Range(lateralLimitN, .1f, forceLimitN, "横向硬限");
        Range(contactLateralTrigger, .01f, 30, "横向搜索触发评价值");
        Range(contactLateralClear, .001f, contactLateralTrigger, "横向搜索解除评价值");
        if (contactLateralClear >= contactLateralTrigger) throw new ArgumentException("横向解除值必须小于触发值");
    }
    public void ValidateTightening()
    {
        ValidateToolConnection();
        Range(tightenTimeoutSeconds, 1, 300, "拧紧超时");
        Range(beforeTightenSeconds, 0, 60, "拧紧前等待"); Range(beforeExitSeconds, 0, 60, "退出前等待");
    }
    public double ContactBudget(bool insert)
    {
        float distance = insert ? insertionMm : withdrawalMm;
        float configured = insert ? contactStageTimeoutSeconds : exitStageTimeoutSeconds;
        string stage = insert ? "卡入" : "退出";
        double speed = insert ? EffectiveInsertionSpeed : EffectiveExitSpeed;
        Range(distance, 0, 100, stage + "距离"); Range(configured, 0, 600, stage + "超时（0=自动）");
        Range(contactSpeedMmS, .1f, 5, "接触速度"); Range(contactStepMm, .001f, 5, "接触步长");
        double theoretical = distance / speed;
        if (configured > 0)
        {
            if (configured <= theoretical) throw new ArgumentException($"V4{stage}：行程{distance:F2}mm、有效速度≤{speed:F2}mm/s，理论至少{theoretical:F1}s，显式时限仅{configured:F1}s；尚未下发运动。请核对时限，或设0使用自动预算。");
            return configured;
        }
        double step = Math.Min(Math.Min(insert ? .10 : .15, contactStepMm), speed * .25);
        // 历史现场逐段查询/停止约0.28~0.29s；0.35s仅为估时，不承诺带载平均速度。
        double suggested = Math.Ceiling(theoretical + Math.Ceiling(distance / step) * .35 + 20 + 10);
        if (suggested > 600) throw new ArgumentException($"{stage}自动预算{suggested:F0}s超过600s，请核对行程/参数");
        return suggested;
    }
    public FieldCommissioningSettings ResolveContactBudgets(bool insert, bool withdraw)
    {
        ValidateContactParameters();
        var copy = Copy();
        if (insert) copy.contactStageTimeoutSeconds = (float)ContactBudget(true);
        if (withdraw) copy.exitStageTimeoutSeconds = (float)ContactBudget(false);
        return copy;
    }
    // 保存/连接/纯关节运行不执行接触，不能被另一阶段的预算挡住。
    // 实际接触入口及Python启动入口另按将执行的方向检查，不削弱实际运动保护。
    public void ValidateContactBudget(bool insert, bool withdraw)
    {
        if (insert) ContactBudget(true);
        if (withdraw) ContactBudget(false);
    }
    // 只在操作者显式点击时补足；不自动改行程、速度、方向许可或任何力限。
    // +30s仅为初始余量，不是对逐段查询/搜索耗时的完成保证。
    public void SupplementContactBudgets()
    {
        ValidateContactParameters();
        var automatic = Copy(); automatic.contactStageTimeoutSeconds = automatic.exitStageTimeoutSeconds = 0;
        float insert = (float)automatic.ContactBudget(true);
        float exit = (float)automatic.ContactBudget(false);
        contactStageTimeoutSeconds = Math.Max(contactStageTimeoutSeconds, insert);
        exitStageTimeoutSeconds = Math.Max(exitStageTimeoutSeconds, exit);
        ValidateContactBudget(true, true);
    }
    public void CheckJoints(double[] joints)
    {
        if (joints == null || joints.Length != 6) throw new ArgumentException("机械臂关节目标要求6维");
        for (int i = 0; i < 6; i++)
            if (double.IsNaN(joints[i]) || double.IsInfinity(joints[i]) || joints[i] < jointMinDeg[i] || joints[i] > jointMaxDeg[i])
                throw new ArgumentException($"J{i+1}目标{joints[i]}超出现场配置关节范围");
    }
}

[Serializable]
public sealed class MechEyeFieldOptions
{
    public string cameraIp = "", userSet = "", handEyePath = "";
    public int wrenchTool = 4, accelerationPercent = 1;
    public bool useInPlannedRun = false, returnAlongAlignment = false;
    // 对应交付脚本的 --no-compensation。非 Tool 4 不套用该单点补偿。
    public bool disableCompensation = false, calibratedTcpConfirmed = false;
    public float maxTravelMm = 0, maxRotationDeg = 0, maxAgeSeconds = 60;

    public double alignmentHoldSpeedDegS = 0.01;

    public void ValidateCamera()
    {
        if (!string.IsNullOrWhiteSpace(cameraIp) && !IPAddress.TryParse(cameraIp, out _))
            throw new ArgumentException("mecheye.cameraIp 地址无效");
    }

    public void Validate(bool motion)
    {
        ValidateCamera();
        if (!(alignmentHoldSpeedDegS > 0 && alignmentHoldSpeedDegS <= 1))
            throw new ArgumentException("视觉对位静止速度 alignmentHoldSpeedDegS 须大于 0 且不超过 1°/s");
        if (wrenchTool < 1 || wrenchTool > 50) throw new ArgumentException("视觉 TCP 编号须在 1 至 50 之间");
        if (!motion) return;
        FieldCommissioningSettings.Range(accelerationPercent, 1, 10, "视觉运动加速度百分比");
        if (!calibratedTcpConfirmed) throw new ArgumentException("请先核对扳手 TCP 工作点及轴向，保存 calibratedTcpConfirmed");
        FieldCommissioningSettings.Range(maxTravelMm, .01f, 1000, "本次允许的 TCP 位移 mm");
        FieldCommissioningSettings.Range(maxRotationDeg, .01f, 180, "本次允许的 TCP 转角 deg");
        FieldCommissioningSettings.Range(maxAgeSeconds, 1, 300, "视觉记录有效秒数");
    }
}

[Serializable]
public sealed class MechEyeMotionTarget
{
    public double[] pose, flange, tcp;
    public int tcp_index, epoch, user, tool;
    public long connection_generation, hold_generation;
    public string command, utc, session, record;
}
