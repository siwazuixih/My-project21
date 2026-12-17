# Worklog

## 2026-12-17 按视觉同学原程序计算现场对位

读取两级 AGENTS、项目记忆和现场审查，核对 multiple target.py、standalone、object_detector、mecheye_camera、回放服务、Unity 联调面板、配置、网关和对位控制。为消除中值与拟合平面、沿用当前姿态与重算姿态之间的偏差，修改 ExternalCode/mecheye_live_measurement.py 直接使用交付 build_entries，取消额外回退，原补偿可关闭。更新 Assets/FieldCommissioningSettings.cs、Assets/MechEyeReplayPanel.cs、tests/test_mecheye_live.py、梅卡曼德现场联调操作.md 和本工程记忆，注明旧审查报告的适用时间。保留其余工作区修改。未修改交付脚本、运动控制、阈值、场景和离线回放。

软件修改完成。对照压缩包两份原脚本字节相同。9 项 Python 测试与 161 项机械臂回环通过，Unity Editor 和 Player 主程序集各 0 错误、10 条既有警告。五组样本用真实权重和模拟位姿对照，5 个有效目标六维结果完全一致，样本 1～3 的接头按原算法深度混杂。另用样本 4 模拟现场相机与反馈，三帧推理、预览和序列化通过。未运行真实设备或打包。下次在 RunScene 实物页只读拍照，核对三行状态、深度原因、补偿开关、拍后姿态、保存记录与原程序。无需新增 Inspector 引用。原 30 mm 回退不再生效，实机前须核定直达路径、单点补偿适用性及 V4 起点。此前普通停止问题仍待独立处理。

## 2026-12-17：完整软件（三维仿真与实物设备下发协同）申请发明专利的立意与撰写思路梳理

- 目标：解答用户“为什么软件能申请专利（与软著的区别）”并结合项目实际控制链路梳理“仿真规划+实物下发执行”完整软件的发明专利立意与权利要求拆解思路。
- 读取文件：父目录与 `My project21.5` 两级 `AGENTS.md`、`.codex/WORKLOG.md`、`.codex/PROJECT_CONTEXT.md`、`Docs/软著/飞机导管拧紧作业仿真与协同控制软件_交底书草稿.md`、`My project21.5/.codex/VISION_AND_WORKFLOW_REVIEW_2026-12-17.md`，以及 `MissionController.cs`、`BITStarPlanner.cs`、`FieldWorkflowSequence.cs`、`DobotController.Gateway.cs`。
- 修改文件：仅更新父目录 `.codex/WORKLOG.md` 与 `My project21.5/.codex/WORKLOG.md`；未修改任何 C#/Python 源码、场景、Prefab、配置或软著既有文档，保留 `My project21.5` 当前全部未提交改动（CAD STP 导入、梅卡曼德视觉联调、接触复核阈值等）。
- 核心结论：将软件从“界面与代码表达（软著）”提炼为“面向导管接头装配的虚实协同仿真规划与多设备受控执行方法及系统（发明专利）”，围绕“双层几何场景映射 → 底盘-升降-机械臂串联预计算 → 仿真/离线/实机三级控制权隔离 → 连续静止窗口视觉对位补偿 → 主控独占网关令牌互锁下的分阶段柔顺拧紧与恢复”五步闭环组织技术交底书。
- 当前状态：思路梳理完成；待用户与老师确认是否采用代理机构交底书模板以及与课题组视觉/柔顺子课题专利的权利要求边界后，下一步可在 `Docs/专利/` 起草正式专利技术交底书初稿。Unity Editor 无需任何检查或 Inspector 操作。

## 2026-12-17 完整软件演示前审查与离线复核

为 12 月 18 日展示复核视觉至实机流程、既有功能和失败恢复。读取两级 AGENTS 与项目记忆、RunScene、Simulation、FieldCommissioningPanel、MechEyeReplayPanel、DobotController 各分部、ConnectCommander、升降和电批控制、权限、项目保存及构建脚本。对照原始 Word、视觉交付、Python 适配、V4、现场日志和旧 Linux 包。保留已有工作区修改。新增 .codex/VISION_AND_WORKFLOW_REVIEW_2026-12-17.md，更新本记录及 PROJECT_CONTEXT。只做审查与临时目录实验，未改程序、参数、规则或交付文件，未导出或控制硬件。

本轮审查完成。Unity Player 与 Editor 主程序集编译各 0 错误、10 警告，C# 检查 671 项、Python 测试 82 项通过，含另跑的 105.397 秒模拟周期。另验 STEP 转 GLB、五组视觉推理，复现灯误入候选以及接触复核通过后普通停止仍失败。通过的单项检查无法保证真实链路可用。下一步优先处理升降异常仍推进、模拟与实机入口、停止和失联恢复，再核对目标身份、两套 TCP 及 V4 起点与返程。Editor 从 LoginScene 进入 RunScene，核对模式、正式运行与面板差异、目标号、失败及恢复提示。实机单次对位、接触和返程分开验收。

## 2026-12-11 人工解除接触复核速度阈值可配置

读取项目规则、两级项目记忆、现场 StopTrace、Gateway/Feedback、Commissioning、Settings、Panel 和现有测试。工作区已有视觉、现场联调和 CAD 等修改。为处理空闲保持时关节速度反馈波动，仅将人工解除接触的两次 Stop 接入顶层 contactRecoveryStopSpeedDegS（默认 0.01，允许 0.01–0.15 °/s）。提高时同时检查反馈解析器逐帧位置窗口代次、连续 0.5 秒、新鲜空闲反馈和速度。配置对象、机械臂网关、联调控制器及面板、FieldRobotHarness、现场操作文档及本工程记忆已更新，未动外部视觉代码。用 Unity 自带 C# 编译器编译主程序集通过，回环 FieldRobotHarness 161 项通过，覆盖旧停止策略、合法噪声、位置漂移、超速、旧帧及非法配置。软件修改完成；现场值和工具脱离须现场核对，本次未跑实机或导出。下次从完整工程导出并在现场面板展开参数，按文档查看 CONTACT_RECOVERY 和复核报告，不需修改 Inspector。

## 2026-12-11 接触复核 StopTrace 第 4 次诊断

- 对照现场截断的停止摘要及 DobotController.Gateway 的停止确认实现。observed=49、bad=49、stable=0/3 表明确认阶段收到了新反馈，但所有采样均未累计稳定帧。缺少具体失败字段，不能判断物理运动状态或失败原因。仅记录诊断，无源码或参数修改。下一步查看当前 Player 日志同一 trace 的 ACK、可选 POLICY_OVERRIDE、TIMEOUT 全行和 new_sample_failures；保留接触锁，未进行运动或 Editor 操作。

- 同次 ACK 和 TIMEOUT 完整行已补齐：Stop 返回 0，约 17.6 ms 收到 ACK；普通停止判据适用，49 个新样本的失败项只有各关节速度，峰值 0.135701，最大帧龄 8 ms，末帧 J2/J3/J4 超限。未得到多帧实际位置跨度或现场脱离证据。下一步可提取同一编号 WAIT 的 joints_deg 做只读对照；没有修改停止条件或接触记录。

- 现场补齐 10 条 WAIT 快照；按控制器时间覆盖 2.432 s。六轴角度极差分别为 0.000012、0.000021、0.000015、0.000023、0.000016、0.000042°。各快照 mode=5、无报警及碰撞，速度读数多次换向，符合保持位置时速度反馈波动的表现。日志抽样不能证明硬件安全停稳或工具脱离。接触复核尚未进入受力检查，视觉参数与该停止判据独立。本阶段仅核对日志，无工程源码或现场参数修改；以现场控制器自身状态和现场人员确认作为后续核验依据。

## 2026-12-11 视觉交接后因接触记录中止

- 核对现场 Player 摘录、主工程面板 RunAsync / RecoverContactAsync 和电批 ContactSessionBlocked。接触记录存在使该次视觉对位在实际运动前中止，摘要不能判定现场是否仍有机械约束。仅更新本记录。后续由现场确认已脱离后使用已有面板复核停止和受力，查看 ContactRecovery 结果；若成功须重新核对并勾选本次确认、复拍。无 Inspector 操作。

## 2026-12-11 16:14 视觉窗口提交后关闭

- 核对视觉会话、MechEyeReplayPanel.SubmitMotion 和现场对位流程。三帧 pose=ok，点距 0.03 mm，结果保存，末行 motion_handoff；当前代码记录交接后主动关闭视觉窗口。是否发出运动命令及实际到位需要对照同次 Player 日志或 CommissioningReports。本轮仅更新记录。使用现场联调面板或独立 Player 日志核对结果，无需 Inspector 调整。

## 2026-12-11 现场 16:03 基座测量成功、实际对位被拒

- 对照 08:03 UTC 会话、视觉适配器、现场对位入口与参数校验。gateway=19120，三帧 pose=ok，最大点距 0.15 mm，记录保存成功。几何求解给出螺母逼近位姿，但点击时首先由 calibratedTcpConfirmed=false 拒绝；配置的 maxTravelMm 和 maxRotationDeg 均为 0。同时拍摄记录明确降级为仅测量，0.1°/s 的连续静止条件未通过。日志不足以区分瞬时速度超限与反馈连续性变化。
- 仅更新工作记录。现场核验 Tool 4 的工具中心点、轴向及允许位移/转角后保存，重开预览并重拍；若仍仅测量，按同次观测和反馈 CSV 排查。网关问题已解决，未下发实机运动。本次无需 Editor 操作。

## 2026-12-11 现场 15:54 复拍仍无反馈入口

- 核对新视觉日志、两级记录、网关绑定与预览端口传递代码。两次三帧采集共用同一 launch（gateway=0），点距 0.51 和 0.14 mm，第二次保存成功，六帧均无机器人入口。阈值 0.1 已加载。该日志没有当前监听进程或本次 Player 启动记录，不能断定仍为上一次的 PID。只更新本记录。下一步现场确认所有相关实例退出后的监听状态，用独立 Player 日志启动单个新版，在 RunScene 核对端口及其归属，再进行测量。无需 Inspector 操作。

- 现场随后以独立日志启动新版，Player 记录 19120 启动成功，ss 显示监听者为 Field.x86_64。本次端口冲突已解除。核对 Gateway 只读位姿入口和 Commissioning 外部运动许可，启动时 False 允许只读测量。仅更新本记录，下一步检查实机反馈和新会话三帧 pose、基座坐标；实际对位尚未验证。

## 2026-12-11 现场 07:49 UTC 对位按钮拒绝原因

- 阅读现场视觉会话、主工程规则与项目记录、RunScene 引用、视觉面板、Python 位姿请求和 Dobot 网关启动逻辑。新资源路径和阈值 0.1 已生效。launch 的 gateway=0，三帧均未发出位姿请求，框选测量三帧最大点距 0.53 mm，保存成功，随后 motion_refused。当前会话只有相机测量，速度判据尚未执行。
- 代码和场景静态核对完成，仅更新本工作记录。该日志不能区分控制器引用、组件状态和监听启动失败；应在退出前保留同一运行的 Player.log，查 [RobotGateway] 以及现场电脑 19120 端口占用。原场景中 Simulation.Dobot 与 ConnectCommander.dobotTCP 指向同一控制器。现场重开单实例后检查机械臂反馈、重开预览并重新拍照，核对非零 gateway、pose=ok 和基座 XYZ。运动另需实际核定的 TCP 和行程。

- 现场补证：Player.log 报 Address already in use，ss 确认 127.0.0.1:19120 已由 1.16.x86_64 监听。进程名不能单独确定安装目录。仅更新记录；现场无任务时正常退出相关实例，确认端口释放后单开新版，再看 gateway、三帧 pose 和基座坐标。恢复情况待现场验证。

## 2026-12-11 复用现场视觉文件和可调对位静止速度

- 核对两级规则、工作记录、项目上下文，现场 1.16 路径、构建后处理、预览入口、Python 适配器、Dobot 反馈和运动代码、现场参数及回归用例。工作区已有 CAD、设备联调、视觉改动。
- 修改 ExternalRuntimeBuildPostprocessor、MechEyeReplayPanel、mecheye_replay_server：Linux 四场景 Build 只带新版梅卡曼德适配脚本，从已有 ExternalCode 读取厂商模型、标定、样本、SDK 和解释器。识别旧 1.16 和先前 1211 安装，支持 MECHEYE_EXTERNAL_CODE。记录实际解释器和资源路径。未修改视觉同学的代码和模型。
- 修改 FieldCommissioningSettings、DobotController 的 Feedback/Gateway/Commissioning、mecheye_live_measurement、FieldRobotHarness、部署和现场操作说明。视觉拍摄到对位下发跟踪独立的静止速度阈值及反馈代次；改值使旧目标失效。现场操作入口为“显示视觉参数”，默认 0.01°/s，输入验证为 (0,1]°/s。停止诊断和 V4 交接沿用独立检查。
- Unity 2022.3.62f2c1 独立副本构建四场景成功，核验旧 JSON 缺字段回填默认值和旧安装路径选择。父目录发布文件“飞机导管拧紧系统-1211-复用视觉-linux-x86_64.tar.gz”共 383115286 字节；解压验证新适配器使用旧目录模型和 SDK，样本 1 接头为 507.23 mm。现场流程 129 项、机械臂回环 154 项和 Python 测量 6 组通过，网关与连接生命周期测试工程编译通过。
- 软件修改与无设备验证完成。现场值待确认；下一步将新包解压到独立目录，与旧版共用视觉资源，在正式实物界面保存参数、重开预览、复拍并用日志核对。未下发实机动作，无 Inspector 绑定操作。

## 2026-12-11 核对视觉静止速度阈值的调整范围

- 回答阈值调整方式。核对两级规则、上下文和工作记录，以及 Feedback、Gateway、Commissioning 和现场参数面板。当前固定数值同时参与连续反馈计数与瞬时采样，采样复用于 V4 交接；整机停止确认还有独立判据。仅记录本次核对，未改阈值或程序。若需要现场可调，应限定为视觉对位专用参数，并用静止与慢动的反馈验证，现有独立停止检查需分别处理。无需 Editor 操作。

## 2026-12-11 将自行导出的普通 Linux Build 用于完整系统现场联调

- 阅读两级规则与上下文、Build 后处理、部署文档、VisionImageReceiver、视觉面板、现场配置及测量适配器。原工程已有未提交的视觉、机械臂、CAD 改动。
- 将便携运行时压缩包放在主工程 ExternalCode（大文件忽略 Git），修改 ExternalRuntimeBuildPostprocessor、MechEyeReplayPanel 和部署、现场操作文档，常规 Build 即可在 Linux 整包内使用视觉和 SDK。未更换登录入口、运行场景或视觉同学的模型和代码。
- 修改 FieldCommissioningSettings、视觉面板、mecheye_live_measurement.py、test_mecheye_live.py。只读测量允许对位参数暂缺或填错，几何校验仅阻止生成不合规的对位目标，在日志和结果中说明原因。保持现场实际运动校验。现场流程回归 129 项、视觉适配器 6 组通过，含对位参数错误仍可获得三维测量。
- 隔离副本用 Unity 2022.3.62f2c1 常规四场景 Linux Build 通过。构建日志确认登录、Main、RunScene、MainScene 及视觉运行时导出。整包以 tar.gz 压缩、换目录解压后验证四个场景文件、程序集和脚本，包内解释器成功导入 SDK 并识别 2400×1800 样本 1，接头深度 507.23 mm。后续在主工程 File → Build Settings 自行 Build，在完整软件中登录、打开原项目、实物模式进入视觉预览再拍摄。无需 Inspector 绑定。实物相机、定位精度及机械臂运动仍需现场复核。

## 2026-12-11 核对现场复测包来源

- 核对两级工程规则与记录、主工程 Git 状态、EditorBuildSettings 和本次 Linux 构建日志。视觉修改位于 My project21.5 工作区，Player 从该工作区的临时副本构建，包含正式 RunScene。只更新本日志。来源核对完成；现场验证使用正式运行界面的视觉预览，后续开发继续打开原主工程。

## 2026-12-11 现场只读三帧测量与 Linux 复测包

- 阅读规则、两级工作记录和上下文、06:40 UTC 视觉日志、相应机器人反馈 CSV、Dobot 反馈/网关、视觉适配器、运行面板与打包脚本。原工作区已有视觉、现场联调及 CAD 改动。
- 修改 Assets/DobotController.Feedback.cs、Assets/DobotController.Gateway.cs、ExternalCode/mecheye_live_measurement.py、tests/FieldRobotHarness/Program.cs、tests/test_mecheye_live.py 和《梅卡曼德现场联调操作》。只读拍照连续核对位置，允许现场读取基座 XYZ；严格速度在拍摄中越界时移除可执行目标。保持机械臂控制及外部视觉同学交付文件原样。
- 已构建四场景 Linux Player 并在工程上级输出 MechEye-Measure-1211-linux-x86_64.tar.gz，提供现场已有 Data、Files、可选 models 的复制启动方式和内置离线解释器。独立解压对比编译程序集和适配器、验证模型推理、相机 SDK 导入及 5 组 Python 测试。样本 1 接头深度 507.23 mm。现场反馈抽样由生产解析器回放，104 点只读持续稳定，102 点速度超限；CSV 缺少报警/碰撞字段，回放设为零。FieldRobotHarness 147 项通过。
- 完成无设备验证。无图形冒烟进入登录初始化后由测试限时结束；登录背景有缺失脚本提示，未验证现场图形显示。模拟迁移使用空配置目录，无真实账号和工艺项目。在现场或 Editor 的 RunScene 连接反馈、打开现场测量、重拍三帧、框选保存并对照独立 User 0 参考值；失败优先看 pose、base_issue。本轮未测试实机运动，无需更改 Inspector。

## 2026-12-11 对齐机器人反馈 CSV 与三帧拍摄时间

- 读取现场机器人反馈 CSV、上一轮视觉会话、运行数据采样代码及视觉网关停稳条件。按 UTC 对齐每次 capture 至 inference 的区间，三段各 26 条，分别有 26、26、25 条至少一个关节绝对速度大于 0.01°/s。整个首帧开始至末帧结束（含间隔）共 104 条，102 条超过速度门槛。104 条均为有效新样本，年龄约 0～8 ms，模式 5、User 0、Tool 4、当前命令 1 保持一致。最大速度出现在 J6（0.203552°/s），任一轴的最大角度跨度约 0.0000591°。
- 软件的瞬时速度判据是本次拒绝的最有力解释。CSV 为约 10 Hz 抽样，不含报警/碰撞位，不能逐次还原网关拒绝瞬间，也不构成实物静止或运动许可。只更新本日志，未改程序或现场配置。若进一步评估只读拍照的停稳策略，应单独验证真正移动、慢漂、丢帧及运动许可边界；Editor 无需改 Inspector。

## 2026-12-11 现场三帧反馈拒绝的诊断

- 阅读现场 06:40 UTC 的视觉日志、两级工程记录、Dobot 网关、反馈按钮和运行数据的 CSV 字段。参数组 11 选用成功，三帧均有采集和推理。第二次框选测得三帧最大点距 0.04 mm，保存相机结果后对位请求被拒绝。三帧的 pose 只有相同的通用错误，实际失败条件尚待同一时段的反馈核实。
- 修改自有 Assets/DobotController.Gateway.cs 和 tests/FieldRobotHarness/Program.cs。视觉拒绝时把同一反馈快照的首个失败条件、序号、年龄、模式、报警、碰撞和六轴速度一起返回给现有视觉界面与日志。保留原有运行条件。在回环模拟器上核对过期反馈与 J1 速度 0.067851 的诊断及拒绝时无运动指令。仅更新主工程，未部署现场 Player；新增长期诊断信息同步记入项目上下文。
- 现场无需 Inspector 操作。优先提取此次拍摄时段已有的 robot-feedback CSV。使用更新后的 Player 可从同一运行入口重新拍三帧，再看 inference 行的同步状态。

## 2026-12-11 现场拍照 2 已出图，仅有相机坐标

- 按用户截图对照 MechEyeReplayPanel、DobotController.Gateway、现场反馈检查与三帧处理。14:34:02 的接头相机测量为 (-23.93, -9.36, 338.31) mm，三帧最大点距 0.05 mm。基座换算因拍照期间的反馈检查未通过。现版通用提示无法区分反馈时效、模式、报警、碰撞或关节速度条件。
- 仅更新日志。现场下一步是查看“检查机械臂反馈”结果，停稳重拍，核对是否出现基座 XYZ，以本次测量记录及视觉日志继续诊断。当前截图不构成视觉运动或 V4 验收。

## 2026-12-11 现场版首次相机连接超时

- 对照用户提供的现场会话、相机交付模块的 connect 调用顺序和本地现场测量适配。现场版本以 live=True 启动 .mecheye-live-env，通过模型初始化后连接 192.168.192.10；SDK 无法取得连接相机的以太网口地址并返回 -2，尚未开始三帧采集。
- 当前 userSet 填为 192.168.192.11，需在 Viewer 核对参数组名（交付默认 11），参数组选择位于本次失败之后。仅记录诊断。下次在现场机核对设备 IP、网卡和路由，关闭 Viewer 连接后从软件重拍，检查 capture/inference 是否覆盖三帧。现场网络可达性和硬件结果待核实。

## 2026-12-11 离线回放提示缺 ultralytics

- 阅读项目两级规则和记忆、回放面板、Python 服务、构建资源清单及操作文档。截图为样本 1 的回放错误，本开发机当天日志使用 .mecheye-env 并成功返回 select_roi；照片所在进程的解释器路径待现场日志核实。
- 用系统 Python 在实际回放 HTTP 接口复现同一条导入错误。在自有 mecheye_replay_server.py 的提示中补充实际解释器和对应配置项，更新操作文档和项目记录。视觉同学的程序与模型未修改。
- 在工作区父目录准备 MechEye-runtime-linux-x86_64.tar.gz（SHA-256 为 061a5ce919ca3a954f424cd0eae6df6fabbbe5d57e0e51fd351df183c43528af）。在另一临时目录解压，使用包内解释器导入 SDK、运行交付模型，并通过软件回放 HTTP 入口读回样本 1 的 JPEG 和接头深度 507.229 mm。现场下一步按文档运行包内脚本，重开视觉预览看样本 1 出图；Inspector 无需改动，目标机和实物相机待现场验证。

## 2026-12-09 核对正式运行页的视觉入口

- 对照 RunScene 的按钮绑定、Simulation.StartRun、VisionImageReceiver、FieldCommissioningPanel、FieldWorkflowSequence 和现场保存的配置。正式实物运行按钮进入半自动编排，启用 mecheye.useInPlannedRun 后，每个目标粗定位和 V4 之间等待现场视觉对位。当前本机旧配置没有该字段，按默认 false 运行。
- 此次仅更新本日志。明天在 Editor 选实物模式、关闭离线验证，保存开关后从正式运行页开始单目标，检查粗定位后的目标提示；真机联测仍待现场完成。

## 2026-12-09 可配置视觉对位、实际运动联调入口和错误记录

- 用户要求外部视觉交付保持原样，次日测试实际机械臂并可和视觉同学共同确认参数。已阅读父/主项目规则与记忆、视觉面板、Python 适配、交付扳手几何和 SDK 指令格式、Dobot 网关与反馈、现场编排/轨迹/配置/报告及测试夹具。保留既有 CAD 和其他未提交工作。逐项 SHA-256 比对原始 ZIP 中的 432 个交付文件，差异为 0。
- 修改自有 MechEyeReplayPanel、FieldCommissioningPanel、FieldCommissioningSettings、DobotController.Commissioning/Gateway 和两份 Python 适配。外部算法返回的扳手与复拍位姿分别处理。三帧均通过才提供可提交目标，借用现场唯一运动控制链和已确认的实际关节末点，避免把误检、多目标、过期位姿或工具坐标混用带入运动和接触。
- 新增现场参数、显式单次运动、计划目标号和 V4 确认、可选对位反向返程、独立会话日志和运动/测量关联。更新 tests/test_mecheye_live.py、tests/FieldRobotHarness/Program.cs、DEPLOYMENT.md、两份项目记录，新建《梅卡曼德现场联调操作.md》。现场已有配置文件和真实运动授权保持由现场人员决定。
- 本机现场 Python 五组测试通过。C# 回环机械臂 139 项、流程 129 项通过，覆盖位移超限、过期、TCP 未确认、正解复核失败、非零 User 与自定义 TCP、到位及状态变化后拒绝交接。隔离 Unity 2022.3.62f2c1 编译和 Play 故障注入六项通过，核实掉线原因和 traceback 落盘、同窗重拍、真实样本保存与缺少现场控制组件时拒绝执行。另用真实 Python 与生产 C# 回环协议对读三帧六组位姿，使用 Tool 3、12 mm 逼近完成实样对位计算。独立 Unity 假控制器实际执行计划入口，粗定位后等待、错目标拒绝、正确对位后等待、人工确认才放行 V4 四项通过。测试日志见 /tmp/mecheye-field-check。
- 软件测试与操作文档完成。现场 SDK 发现 0 台相机，本轮未连接真臂、未真机拧紧或验证绝对精度。Editor 无新增 Inspector 绑定。现场按操作文档先核对手眼、TCP、工具轴向、关节路径及运动上限，再测参考点、一次对位和单目标 V4。

## 2026-12-09 第二阶段现场只读测量与参考点核验

- 目标是用真机采集入口测量接头，并保留可和已知基座参考点复核的记录。读取父目录和主工程规则、开发记录、RunScene、原回放面板和服务、Dobot 网关与反馈、交付的相机/识别/手眼代码和构建后处理。
- 扩展 Assets/MechEyeReplayPanel.cs、VisionImageReceiver.cs、DobotController.Gateway.cs、DobotController.Feedback.cs、Editor/ExternalRuntimeBuildPostprocessor.cs 与 ExternalCode/mecheye_replay_server.py。新增 mecheye_live_measurement.py 和 tests/test_mecheye_live.py，调整 FieldRobotHarness、RobotGatewayHarness 及 .gitignore，更新主工程两份项目记录。保留此前 CAD 等工作区改动。
- 实物页按需采三帧并冻结，要求每帧框内唯一候选、有效深度和稳定相机坐标。现场人工确认目标以降低方块灯误选风险，操作员可另录参考点验证绝对误差。通过 Unity 现有机器人连接只读获取拍照前后静止位姿，避免双控制通道和旧位姿换算。原始观测随结果保存，方便定位误差来源。
- 隔离 Unity 2022.3.62f2c1 编译并在 Play 模式以交付样本和测试位姿跑通 9 项检查，含双候选拒绝、接头换算、参考值保存、换目标失效及数据源切换。另核对输出 JSON 有三帧且其误差与记录值重算一致。Python 四组测试通过，三套 C# 测试工程编译成功，FieldRobotHarness 回归 132 项通过。日志在 /tmp/mecheye-phase2/final.log 和 robot-final.log。
- 本机现场环境 ExternalCode/.mecheye-live-env 已就绪（Python 3.10、MechEyeAPI 2.6.0、CPU PyTorch 2.9.1、ultralytics 8.4.183）。在同一进程成功导入 SDK 并运行交付模型，样本 1 读出方块灯和接头，接头 Z 为 507.23 mm。pip check 和该环境下的四组测量测试均通过。
- 软件链路验证完成。官方 SDK 在当前网卡发现 0 台相机，现场实拍、静止真臂位姿和标定精度待验。本阶段没有驱动现场设备运动。Editor 无需新 Inspector 绑定。现场下一步在实物模式打开视觉预览，拍三帧并单独框选接头，用已知 User 0 基座参考点保存测量，再换点复测，按项目指标判断定位精度。

## 2026-12-09 第一阶段运行页人工复核与样本 1 误检记录

- 用户在 RunScene 复核离线回放，其余交互反馈正常。对照用户截图、项目记录及 mecheye_replay_server.py 的候选和框选逻辑。样本 1 原图约 (789,585) 为用户指出的方块灯，置信度 89%，Z 720.11 mm；接头候选约 (1042,742)，置信度 75%，Z 507.23 mm。此前把最大候选用于数值回归，只能验证链路，不能作为接头识别正确的依据。
- 离线集成实验完成；方块灯列为视觉误检样本。仅补充本工作日志，无业务代码或 Inspector 修改。后续由视觉侧复核该样本，真机测量阶段再核验目标身份与实际定位误差。

## 2026-12-09 第一阶段实现与验证：运行页梅卡曼德离线回放

- 读取父/主工程规则、日志与上下文、前次交付分析、RunScene、VisionImageReceiver、VisionVideoPointerHandler、RuntimeConsole、MissionController、RealSense 服务、外部运行资源构建器和原始检测/采集源码。保留已有 CAD 和交付资料的改动。
- 修改 Assets/VisionImageReceiver.cs、Assets/Editor/ExternalRuntimeBuildPostprocessor.cs，新增 Assets/MechEyeReplayPanel.cs 及 meta、ExternalCode/mecheye_replay_server.py，更新主工程两份项目记录。本机准备了独立的 CPU 推理环境 ExternalCode/.mecheye-env（Git 忽略）。模型默认路径显式选择梅卡曼德/best.pt，权重版本为 ultralytics 8.4.183；使用同学原始检测和深度筛选，减少重复实现。视觉框选及结果只依赖相机系，与机器人命令隔离。
- 实际五组样本全部解码、推理和输出 JPEG/三维结果，检测候选数依次为 2、2、3、5、5。样本 1 的最大有效候选在原图 (789,585)，相机坐标约 (-194,-97,719) mm；样本 4 在 (988,705) 有仅轮廓候选。检查未框选、空框、深度无效、并列最大候选和缓存复用。构建复制在相同目录重复执行，修正源模型只读导致二次覆盖失败的问题。20 个回放文件逐个校验匹配。
- 隔离工程 Unity 2022.3.62f2c1 编译，核对真实 RunScene 的 Simulation/StatusReal/MissionController/现场视频入口，在无硬件测试场景 Play 跑通 18 项检查，覆盖按钮、识别、坐标、样本 4 真无深度、换目标/样本、真实 MissionController 索引事件、断开/重开以及识别中关闭进程。最后一次退出码 0，证据在 /tmp/mecheye-stage1/targets.log。未生成完整 Player 或连接现场设备。
- 本阶段完成。Editor 无新 Inspector 绑定：运行页仿真模式→视觉预览→样本1拖框→换目标/清框→样本4白轮廓→关闭重开；有工艺目标时核对实际名称，无目标时显示练习编号。下一阶段从现场只测量、核对手眼/工具坐标及精度开始。

## 2026-12-09 梅卡曼德视觉交付审查与集成方案

- 阅读父目录和主工程规则、开发日志及长期上下文，提取《程序名字.docx》，核对梅卡曼德目录的采集、检测、标定、多目标、单目标、摆拍、电批和离线样本。对照 VisionImageReceiver、RealSense HTTP 服务、ConnectCommander、FieldWorkflowSequence、FieldCommissioningPanel、Dobot 网关、V4 设置与构建复制逻辑。
- 方案完成。本轮只更新主工程 WORKLOG 和 PROJECT_CONTEXT。保留既有 CAD、资料和开发记录改动。已通过 MechEyeOffline 实际读取五组 2400×1800 彩图、深度及有序点云；当前检查用的 Python 缺 ultralytics 和 mecheye，未重跑模型或连接设备。随包结果的 robot_status 是 default_pose。
- 建议复用无窗口检测 API 和现有 HTTP 预览，把测量接在真实粗定位后、V4 接触前，沿用 Unity 唯一机器人控制链。下次从离线画面、目标绑定及测量有效性开始，再现场核实模型、手眼和 Tool 4 到接触工具的转换。本轮无 Inspector 操作，实施后在 RunScene 验证切换数据源、断线/旧帧处理和关停。

## 2026-11-30：核对主工程已修改及用户自助打包步骤

- 读取父/本工程规则、两份记忆及 Git 状态，核对 CadImportBuildPostprocessor、CadModelConverter、CAD README 和本机对应 Unity 的 Windows 构建模块、bundle/解释器/OCP 文件。主工程包含本次修改，未提交；本机可直接从 Unity Build Settings 选 Windows x64 构建，新构建会自动复制 STP 转换环境。换构建机应带修改源码并一次性准备被 Git 忽略的 .runtime。仅更新父/本工程日志、核对文档差异，无代码修改、构建或 Inspector 变更。下次正常 Build 到新目录，再拷贝整个目录进行 Windows 体验。

## 2026-11-30：澄清 Windows STP 测试包内容

- 用户问测试包完整程度。重读父/本工程规则和两份记忆并检查 Git，仅查实际 ZIP 清单。确认 697 个文件，含完整 Player 和程序程序集、MuJoCo/VHACD、Python/OCP，未带本地项目 Data/Files，ExternalCode 仅 CAD。可验证原软件界面和模型导入，已做的是 STP/GLB 专项验证，整套设备联动及 Windows 实际界面未验收。仅更新父/主工程日志，范围确认完成，ZIP 与业务代码不变。实测无需 Editor 或 Inspector，复用旧项目需带对应 Data/Files。

## 2026-11-30：随包部署 Windows x64 STP 转换器

- 用户要求实际修改。读取父/本工程 AGENTS、WORKLOG、PROJECT_CONTEXT 与 Git，保留本轮前所有未提交内容。查看 ModelImport 调用、CadModelConverter、CadImportBuildPostprocessor、CAD worker/安装器/README、测试夹具、构建模块和两份现有 Unity 验证脚本。
- CadImportBuildPostprocessor 校验和复制 Windows x64 bundle，缺少 Python/标准库/OCP 或 STEP DLL 时指出准备命令。CadModelConverter 相对定位随包 Python，保留显式覆盖和外部解释器回退，启用 UTF-8 进程输出。setup_runtime.py 新增 SHA-256 固定的 Windows 跨平台准备模式，按 wheel 安装布局放置 DLL，保留许可。worker 使用嵌入环境的匹配依赖，继续支持 Linux/原手动环境。更新 README 和现有构建夹具断言。
- 已准备本工程忽略 Git 的 .runtime/windows-x86_64/bundle（322MiB），来自官方 Windows Python 3.11.9 和 PyPI OCP7.7.0 cp311。Python SHA 对照官网 Sigstore 记录摘要并对照发布页 MD5，OCP SHA 对照 PyPI。打包不下载，目标机不需安装 CAD Python。
- 隔离 Unity 2022.3.62f2c1 实际 Windows x64 构建退出0，构建日志确认复制 Windows CAD 依赖，输出含 MuJoCo/VHACD x64。独立 Wine 用产物解释器执行真实 FTC07 STP（输入输出中文空格路径），306/306 面、32215 三角、906232字节。Unity Linux 编辑器跑现有生产导入协程回归45项全通过，包含直接 GLB 不依赖 CAD。ZIP 全文件 CRC 和必需文件核验通过。证据 /tmp/wulaoshi-cad-win-20261130。
- 测试包位于父目录 Windows-STP-20261130.zip，697文件，SHA256 7d06becdeeda9ecb945af3dde4ba6443bb00b4d2c79c85b02e103114883b8379。当前修改完成及构建成功，实际 Windows GUI 和用户原 STP 待验。测试包没有复制本地 Data/Files 和真实设备 Python。未改主工程场景、设置、meta、已有用户源码改动或设备逻辑，更新父/本工程日志和上下文，Git diff 空白检查。
- 下一步在 Windows 完整解包运行 PipeTightening.exe，检查接头/场景两个入口 STP/GLB、预览、保存与重开，无 Inspector 绑定。后续从新包 Player.log 完整转换错误定位其余平台/文件问题，当前不改旧输出。

## 2026-11-30：分析 Windows 新版 STP 导入失败（不改程序）

- 用户已打包两份Windows版，旧版GLB正常，STP接入后新版导STP失败；要求先列可能原因。读取父/本工程规则、近期日志/上下文和Git，保留全部未提交STP接入、CAD资料/夹具及原未跟踪文件。核对CadModelConverter/CadImportBuildPostprocessor、ModelImport.PrepareModel、JointEdit/SceneEdit和FileDialog差异、worker/setup/README、.runtime及构建验证源码/JSON。
- 源.runtime只有linux-x86_64，无windows-x86_64；后处理21行只处理Linux64/Windows64，35—40行缺目标依赖只警告返回，软件仍可导出；不携带Python解释器。STP先由独立Python/OCP转GLB，GLB完全绕过该层，最优先怀疑Windows转换依赖和解释器未准备；尚未检查用户实际Windows输出包，不能认定唯一根因。
- ResolvePython100行依次用CAD_IMPORT_PYTHON、平台python-path.txt有效路径、Windows的python；命令不可用/迁机旧路径/版本位数不匹配均需查。setup限定3.8～3.11，固定OCP7.7.0；官方PyPI文件表确认Windows x86-64 wheel按CPython版本区分，不能复制本机Linux依赖代替。其次查脚本漏带/非64位构建或后处理未执行、OCP加载错误，再考虑STP内容/路径/缓存权限。
- 当前接入对FileDialog只改Linux KDialog分隔，Windows原分支保持；待确认新版是否还能导同一GLB，不能仅凭旧版GLB正常排除新版公共入口问题。历史45项及真实NIST只证明Linux路径；build-runtime-result明确Windows仅脚本staging、不是Windows执行验收。已异步问完整错误与新版GLB结果；当前工作区/相邻TEST未定位实际包或Player.log。
- 建议先只查看输出包ExternalCode/CadImport/step_to_glb.py和.runtime/windows-x86_64/packages、取日志“STP转换失败”后完整信息，不先安装/改代码。源码层面可能原因分析完成，最终归因待实际包和日志；无需Inspector改绑或Editor操作。
- 本轮只更新父/子四份记忆，未改C#/Python/资源/场景/Prefab/meta/设置/依赖/持久配置，未编译/构建/Play或启动设备/服务/安装器。收尾8份关键源SHA不变、git diff空白检查；下一步按缺脚本/解释器/OCP或模型解析证据确定最小修复，不引入审阅功能扩展。

## 2026-11-27：正式接入STP/STEP模型导入

- 用户授权把转换方案加入现有软件。重读父/本工程规则/两份记忆和Git，读取ModelImport/SceneEdit/JointEdit、FileDialogUtility、FileManager/PathTool/GlbModel、ModelManager/OperationLogTool、原构建后处理、CAD报告/探针/包元数据；只读检查MainScene的UploadHint路径。原记忆、CAD夹具、原未跟踪文件和Windows等其他工作保留。
- ModelImport新增按需STEP准备协程，独立转换完成后复用glTFast；只把生成GLB赋给保存路径，保留STP原名；新选择/退出/销毁取消转换，revision隔离迟到结果，失败恢复旧预览/编辑。SceneEdit/JointEdit过滤与校验支持STP/STEP大小写、原始文件名UI/保存和原GLB相容。运行时改两页既有UploadHint文字，不改YAML/Inspector；KDialog多后缀改空格分隔。
- 新Assets/SimulationPlatform/Scripts/Tool/CadModelConverter.cs/.meta：纯C#后台worker，UTF-8无shell参数、输出读取、取消自身进程和失败缓存释放；不调用设备、不查未使用功能、不设易误伤大模型的固定转换时限。新ExternalCode/CadImport的Python worker/一次性安装器/README/局部忽略规则：XCAF读STEP→网格→GLB，毫米→米、Z-up→Y-up及零旋转外根；基本读取/非空网格检查，无PMI/历史强制门槛，部分面网格化失败警告。
- 本机官方OCP7.7.0 wheel SHA再次核对，离线装到ExternalCode/CadImport/.runtime/linux-x86_64，持久化且忽略Git，未改系统或原视觉/拧紧Python，无/tmp运行依赖。新Assets/Editor/CadImportBuildPostprocessor.cs/.meta准备Linux/Windows各自转换文件，缺目标依赖只提示、不阻断软件构建。Python本体不内嵌；Windows对应依赖与目标机运行未验。
- 验证：实际worker输出NIST GLB906232字节与早期已验GLB哈希一致（306面/32215三角形），纯线框输入实际拒绝且无空GLB。隔离/tmp/wulaoshi-step-integration-20261127编译全部运行源码及新后处理，最终222个C#源和新后处理与主工程字节一致，无C#错；最终45项集成通过、进程0，驱动真正PrepareModel/Instantiate协程、两个页面真实保存/ModelManager XML重开。包含格式提示、中文空格/引号/美元名、单位轴向/非空网格、STP原名和Files相对GLB、重复保存、错误不覆盖旧模型、取消迟到拒绝、缺Python仅STP失败且GLB仍可用。无Play/完整GUI截图、生产库/现场配置或设备服务操作。
- 独立构建资源检查通过、进程0：Linux真实后处理复制后从staging执行C#转换，Windows不混Linux库；非实际Player构建/Windows运行。新.meta曾因GUID手写33位使Editor脚本被忽略，现修正为32位并最终编译/补验；既有.meta保持。新增tests/CadImportFixtures两个隔离验证C#及两份结果JSON，更新CAD报告、夹具说明和父/子记忆；未改Packages/ProjectSettings/场景/Prefab/生产JSON或GitHEAD/索引。
- 接入阶段完成；收尾diff/空白、SDK/源/产物哈希、依赖忽略与自有进程释放检查。用户停止Play等待编译后，可从场景/接头管理选STP，手验外观、旋转缩放、保存重开及碰撞编辑，无新增Inspector字段。下步老师实际STP/复杂装配及Windows目标环境验收；原生CATPart/CATProduct仍未接入，不提交推送。

## 2026-11-27：先核对CATIA转GLB条件，再实测真实STP链路

- 最新需求：CATIA只是对方模型来源，允许对方导出STP，不要求CATIA显示或必须独立原生导入。重读父/本工程规则、记忆、Git，读取CAD报告/来源、ModelImport、ModelMouseInteraction、FileManager、PathTool、GlbModel及临时探针；保留Windows等记录、原未跟踪文件和既有测试资料。
- CAD Exchanger官方示例要求先申请取得评估许可和包地址，本机未找到SDK，未申请许可/注册/采购或实际执行该SDK。只记条件受阻、不记模型转换失败或成功；前cadmpeg0.6.12两个原件失败结论保留。
- 新临时目录/tmp/wulaoshi-real-step-20261127：真实公开NIST FTC07 STP→GLB转换完成，1实体/306面全部网格化、32215三角形、2mesh/2材质、906232字节。文件声明英寸，读取毫米、导出米；明确Z-up→Y-up与CadImportRoot保护预览重置。初次比较把曲线/标注范围纳入导致误报，改对比实际面的精确几何边界，误差约0.0000046mm，未放宽阈值；不以PMI/历史未导出阻断显示。
- 同Unity2022.3.62f2c1/glTFast6.14.1隔离54项通过、进程0、无C#编译错误，4份生产辅助脚本哈希不变。实际23906顶点/32215三角形，Renderer/材质/MeshCollider、预览重置后尺寸、Files复制与XML相对路径保存重开、子路径稳定、中文空格路径通过。首次沙盒授权IPC/缓存只读退出199，获准隔离启动后通过；非Play/nographics，无完整管理GUI/截图/生产碰撞编辑恢复或Windows测试，无现场数据/设备操作。
- 新增tests/CadImportFixtures/step-glb-validation内GLB、Python/C#探针、两份结果JSON及README；更新两份CAD报告、父/子WORKLOG/PROJECT_CONTEXT，说明真实STP结果与早期自建STEP/失败原生结果不同。运行代码/资源/场景/Prefab/meta/Packages/ProjectSettings和设备配置不改，GitHEAD/索引保持；收尾查产物/源哈希及diff空白。
- 本轮试验完成、真实公开STP路径可用；老师文件/真实CATIA导出和正式入口接入仍未完成。下一步用对方实际STP复测后按需转换接入，CAD缺依赖不影响原GLB。Editor可选测试nist_ftc07.glb手验外观、旋转缩放、保存重开，无新Inspector字段。

## 2026-11-27：直接导出 Windows 包的前置核对

- 用户询问直接选win导出是否可行。重读父/本工程规则/两份记忆并查看Git，保留已有记忆、CAD报告/夹具及其他未跟踪文件；核对ProjectVersion、BuildSettings/后端、manifest、ExternalRuntimeBuildPostprocessor、DLL/meta与本机安装模块。
- 当前2022.3.62f2c1的/home/qq/Unity/Hub/Editor/2022.3.62f2c1/Editor/Data/PlaybackEngines仅LinuxStandaloneSupport，Windows模块未见。先经Hub补对应版本支持，再在Build Settings选Windows/Intel64→Switch Platform→Build新目录，现有代码可先尝试，不先新增功能。官方依据Hub Add modules及2022.3 Windows Build Settings。
- 已有Windows MuJoCo/VHACD DLL；外部后处理只Linux，会跳过Windows外部脚本/配置/曲线字体准备。构建成功不等于所有功能验收；整份输出在Windows运行，已有项目配套Data/Files，相关Python功能另核对实际解释器/外部文件。当前Linux主机用Build而非Build And Run验证Windows程序。
- 仅父/子四份记忆追加，没有安装/改代码/设置/场景/meta或Build/Play/设备操作。核对答复完成，Windows构建/实测仍未进行；文档diff/空白检查收尾。下一步补模块后实际Build并按报错最小处理；Editor检查模块/Windows64/原场景列表与Win64插件，无新增Inspector字段。

## 2026-11-27：按用户纠正撤销审阅功能扩展建议

- 用户要求只让现有软件在Windows运行，不新增功能。重读父/本工程AGENTS、WORKLOG/PROJECT_CONTEXT近期记录与Git状态，保留既有记忆、CAD报告/夹具及未跟踪文件。
- 前轮审阅标记/开关、禁用设备/Python入口、新提示流程、专用窗口/示例功能建议扩大了范围，明确撤销；这些内容未实施，不需要回滚业务代码。使用目的为老师查看，但软件维持既有功能、页面和操作。
- 后续仅核对Windows x64构建、已有MuJoCo/VHACD平台/依赖、现有脚本/字体/配置/模型资源及Windows路径/解释器/文件调用；有真实构建或运行阻碍再做最小兼容修复，并验证原有启动、导入保存、规划/仿真等功能。
- 修改仅父/子四份记忆，原因是避免后续沿用错误范围；范围纠正完成，Windows包及目标机验收仍未完成。无运行代码/场景/Prefab/meta/设置或配置变更，无编译/Play/设备/服务操作，收尾检查diff空白。下一步从Windows构建环境/完整运行包和实际报错开始，本轮无Inspector新字段；实施时核对Win64插件与原入口场景。

## 2026-11-27：确认直接选择原生 CATIA 的方案含义

- 目标：答复原生catia能否导入。已读取父/本工程规则与两份记忆并核对Git；保留原有记忆修改、CAD报告/原件和其他未跟踪文件，不触及Windows审阅等任务内容。
- 按用户最新强调，将直接选择CATPart/CATProduct作为目标；内置原生SDK解析并网格化、自动缓存GLB供现有加载链使用，不要求用户手工导出STEP。明确cadmpeg0.6.12两个样例失败仅说明该次工具未通过，不能据此否定原生输入支持；现有glTFast不是原生解析器。
- 已核对CAD Exchanger官方CATIA→GLB页面及Unity Asset Transformer SDK格式文档。后续先用已有公开原件评估原生SDK，确认版本、装配引用、目标平台和运行时分发条件再接入口，不将厂商格式声明当本工程验收通过；无SDK申请/安装/采购。
- 仅更新父/子WORKLOG、PROJECT_CONTEXT，说明阶段完成，实现仍未完成。无运行代码/场景/资源/设置、Git写入、设备操作或新增运行测试，收尾核对文档diff/空白。下次从原生SDK实际样例验证开始；本轮Editor无需操作，无新Inspector字段。

## 2026-11-27：CATIA 转换路线失败后的建议

- 用户询问后续怎么办。读取父/本工程规则/日志/上下文、Git状态，保留已有记忆、CAD报告/夹具及未跟踪文件，未改运行代码。查证官方CAD Exchanger CATIA→GLB/SDK评估及开发分发许可、Unity Asset Transformer产品页，和pycatia文档的CATIA会话/ExportData许可要求。
- 推荐先利用学校可能已有的Windows CATIA，需能打开样例且其许可支持STEP导出；先人工真实导出测通，再评估COM/pycatia自动导出，接现有STEP→GLB→Unity。pycatia需要CATIA本体，不是免费独立解析器；是否有该环境未确认，不在当前Linux伪造验证，也不承诺已有授权涵盖所有功能。
- 若目标终端不装CATIA仍直接选CATPart/CATProduct，则评估成熟SDK（CAD Exchanger/Unity Asset Transformer），先按正常试用条件用现有原件复测显示/完整性/尺寸/保存重开，再确认部署与交付授权，不先购买或将桌面授权当作SDK授权。仅预转换不能称独立原生导入；原生读取、CATIA依赖自动化和中间格式应如实区分。
- 依据：https://cadexchanger.com/catia-to-glb/ 、https://cadexchanger.com/products/sdk/pricing/ 、https://unity.com/products/unity-asset-transformer-sdk 、https://pycatia.readthedocs.io/en/latest/api/pycatia/in_interfaces/document.html#pycatia.in_interfaces.document.Document.export_data 、https://pycatia.readthedocs.io/en/latest/installation.html 。
- 本轮只更新父/子日志和上下文，建议答复完成，环境/路线待确认；无安装/许可申请/采购/导入功能实施、Unity/设备/服务或Git操作。无运行变更不复跑编译/测试，收尾文档diff空白检查。下一步确认可用CATIA与STEP导出或SDK评估条件；本轮无Inspector操作。实现时CAD转换按需调用，只检查当前动作所需数据，不阻断原GLB/普通审阅功能。

## 2026-11-27：Windows 审阅版修改范围整理（只分析）

- 用户要求整理需要做的修改，继续按仅供老师运行审阅、不开发/不接真实设备的范围。读取父/本工程 AGENTS、近期 WORKLOG/PROJECT_CONTEXT、Git，保留记忆、CAD 报告/夹具和原未跟踪文件。核对 ExternalRuntimeBuildPostprocessor、EditorBuildSettings/PlayerSettings、manifest、FileDialogUtility、PathTool/FileManager、Simulation、DeviceConnectionPanel/FieldPanel、Servo/Vision、ConnectCommander 离线流程、Dobot/Gateway/Lift；登录仅检索跳转和初始化调用，不读取输出账号原值。
- 建议代码/构建调整五类：独立 REVIEW_BUILD 标记与集中开关；共用入口限制设备连接/动作和相机/Python启动、审阅不启用机器人网关，保留界面及参数审阅；修 Windows 文件选择；后处理增加审阅资源分支；审阅构建单独设可调整且适配屏幕的窗口。避免把 Windows 平台本身永久等同审阅模式。实施后提示应在动作前，不靠缺Python/连接超时才报错。
- 已核实普通仿真默认，不自动启动视觉/电批进程；网关OnEnable自动本机监听。ConnectCommander789仍启动Python模拟服务，所以纯Unity普通仿真与“全流程验证（模拟）”必须区分；推荐无Python审阅包限制后者入口，另需完整流程体验再扩大依赖范围，不添加虚假实时数据。
- FileDialogUtility64起Windows分支分配字节数与声明字符容量不一致、首字符未初始化，取消/失败提前返回造成未释放且全部报错；计划显式Unicode、正确容量/初始化、finally释放、CommDlgExtendedError判取消，依据微软OPENFILENAMEW/GetOpenFileNameW/CommDlgExtendedError文档。仅静态核对，未Windows运行或修改代码。
- PlayerSettings默认1850×1015且resizableWindow=0，老师笔记本需审阅构建独立适配并验720p/1080p、125%/150%缩放。后处理目前只Linux，需准备可登录的示例项目/模型、Data/Files/碰撞侧文件、相对XML引用、必要字体和说明；示例记录明确标识。DLL已存在，属于Win64导入/依赖/实际加载检查，不重复添加/升级；当前构建机本机MuJoCo绝对包路径可解析，不是老师Player运行的必改项。
- 仅修改父/子四份记忆，清单已整理；运行脚本/资源/场景/Prefab/meta/设置/包和现场配置未改，未构建、Play、启动服务/设备或Git提交。无运行变更不跑编译测试，收尾文档diff/空白检查。下一步按五类实施后目标机验登录、管理预览/编辑、保存重开、规划/普通仿真、记录/导出及退出；Editor到实施阶段检查Win64插件/三正式场景/窗口，本轮无新Inspector绑定。

## 2026-11-27：公开 CATPart 原生模型实际测试，当前转换器未通过

- 用户要求自己寻找CATIA模型测试。重读父/本工程规则/记忆及Git/加载代码，保留前文档、Windows任务记录和未跟踪文件。经GitHub只读接口及NIST模型目录找到sheetd/BatchProcess的SS_PL_8x6x0.5_B.CATPart、NIST FTC07原生CATPart/同设计公开STEP，下载核对V5_CFV2文件头、来源SHA及板件Git blob哈希，保留许可和来源；不依赖用户再提供公共样例。
- 新开源cadmpeg可读CATIA，固定官方发行0.6.12+9d7592c64b11，发布包SHA核对。Linux二进制需要glibc2.35，宿主2.31；从Ubuntu官方索引取libc6 2.35-0ubuntu3.18，核对SHA后仅解压到/tmp/wulaoshi-catia-native-20261127/runtime并私有加载，不安装/替换系统库。没有安装脚本、注册账号/取得商业许可或上传生产文件。
- 默认inspect/convert两份CATPart均退出0且输出STEP，无allow-errors。独立OCP核对板件只有20边、0面/0实体；NIST转换STEP文本302个ADVANCED_FACE，但实际只恢复22面/0实体，公开对应STEP为306面/1实体。板件边界图未输出、复杂件边/面丢失已由报告/实际读取确认；不把容器成功/文件存在/退出码作为完整模型验收，也不因未保留全部参数历史/PMI禁止普通显示。
- 板件STEP继续导GLB函数true，实际仅264字节、0mesh；同版本隔离Unity/glTFast复核CATPart直读false，转换GLB加载/实例化true、1场景、0MeshFilter/顶点，状态IMPORT_NOT_USABLE。诊断JSON/日志已写出，随后退出等待超过120s被外层timeout终止（124），不记正常退出或原生通过；等待原因未定位，不泛化主工程。在线备用网页客户端请求403，未进行其转换，不算另一个转换器的结果。未Play、设备/服务/生产库操作。
- 新增tests/CadImportFixtures/native原始2份CATPart、参考STEP、MIT许可、sources.json和README；新增.codex/CATIA_NATIVE_TEST_2026-11-27.md，更新前中间转换报告的后续状态和父/子WORKLOG/PROJECT_CONTEXT。固定工具/运行库/转换输出/完整日志留/tmp，运行代码/场景/Prefab/meta/Packages/ProjectSettings/设备JSON及Git HEAD/索引保持；最终核对证据/哈希/范围和空白。
- 找样例及实际测试完成，本次工具版本/两个样例未通过，原生功能仍未实施，不能泛化成所有开源工具都不可用。后续换完整转换器/SDK后用已存样例复测显示/完整性/尺寸/方向/保存重开，再接ModelImport及两个入口；CATProduct、Windows及老师实际文件未覆盖。无需Inspector操作，未提交推送；87/110项仍仅为前STEP中间链路。

## 2026-11-27：收窄 Windows 为老师审阅运行包

- 目标：按用户澄清纠正交付范围，Windows 仅供老师查看软件并提修改意见，不承担开发。读取父/本工程 AGENTS、WORKLOG、PROJECT_CONTEXT 近期记录，检查 Git；已有两份记忆、CAD 验证报告及原未跟踪文件保持。
- 推荐完整 Windows x64 运行包并带示例项目/模型，老师解压运行即可审阅界面和可离线体验的流程；不要求安装 Unity/Visual Studio 或配置真实设备、整套视觉/拧紧 Python。设备相关页面保留审阅价值，无设备不能验证真实动作或用假数据宣称实测。
- 仅更新父/子四份记忆，避免后续按 Windows 开发/整套硬件迁移扩大任务；没有改运行源码/场景/Prefab/meta/设置/配置，未打包、启动服务或连接设备。用途记录完成，Windows 构建与目标机验证未开始；收尾核对文档 diff/空白，因无代码改动不运行编译测试。
- 下一步准备审阅包并验证登录、管理编辑/预览、保存重开、规划/仿真、记录页面和中文/缩放，原生库依赖由打包端核对；本轮无 Inspector 新字段或需用户执行的 Unity 操作。

## 2026-11-27：验证 STEP 转 GLB 与现有 Unity 后续链路

- 用户同意先验证。读取父/本工程规则/日志/上下文、ModelImport/ModelMouseInteraction、FileManager/PathTool/GlbModel及glTFast包实现；保留上一轮文档与未跟踪文件，HEAD3080449不动。收尾另一任务新增Windows核对条目，原样保留，本轮只验证Linux。工程、/tmp、Downloads未发现可用CATIA样例，未找到已装可用CAD工具，已异步请求实际样例路径。
- /tmp/wulaoshi-catia-validation-20261127隔离下载官方PyPI OCP7.7.0 wheel并SHA校验，不安装系统Python。首次沙盒网络失败后只授权下载；系统Python3.8匹配manylinux2_31，7.7.2对应cp38包为manylinux2_35。无商业SDK/账号/许可操作。
- 自建100×60×20mm红色单件及底座＋两个蓝色立柱的装配，输出STEP后由新XCAF文档重新读取/网格化/导GLB，最终87项转换检查通过。明确mm→m及Z-up→Y-up，检查结构/三角形/尺寸/颜色/层级/实例。数据不是CATIA原生或老师实际导出的STEP，后半段通过不等于原生格式已支持。
- 隔离Unity2022.3.62f2c1/glTFast6.14.1与已有包，原样复制4份生产FileManager/PathTool/GlbModel/ModelMouseInteraction，最终110项通过、进程0、无C#编译错。检查glTFast实际加载/尺寸/轴向/层级/位置/材质、网格可创建Collider、生产预览重置、Files复制/XML相对路径重开/节点路径稳定及中文空格路径。非Play/nographics，无画面/完整管理交互/生产碰撞编辑恢复或Windows验收。
- 实际发现默认单位正确但轴向未转换；真实ResetModelTransform会清根旋转，将直接旋转根的100×20×60方向变回100×60×20。试验GLB增加零旋转外层CadImportRoot后，坐标修正层不被清除；最终110项包含反例与修正后检查。相同立柱几何/位置正确但mesh未复用；Gamma材质按实际glTFast转换验证。只改临时转换/测试，不改主工程导入。
- 临时老OCP绑定接口按实际适配，材质断言按Gamma纠正，复制UGUI测试依赖Audio/Physics2D仅补临时manifest；以最终conversion-result.json及unity-result.json/日志为准，110项结果替代早先96项。所有本轮Unity/下载进程已退出，未启动现场服务或设备。
- 新增.codex/CATIA_IMPORT_VALIDATION_2026-11-27.md，更新父/子日志/上下文；运行源码/场景/Prefab/meta/设置/配置/原件与Git HEAD/索引保持，4份生产源哈希保持。证据、脚本、STEP与最终GLB在上述/tmp；最后检查文档diff/空白，不提交推送。已知几何中间链路验证完成，原生解析/真实样例/完整功能接入未完成。
- 下一步需真实CATPart、完整CATProduct/引用零件和CATIA版本；允许中间格式亦需实际CATIA导出STEP。可先手动导入最终known_part.glb/known_assembly.glb看外观，无新增Inspector字段。选适配SDK/许可并验证真实样例后再接ModelImport/两个入口及碰撞编辑保存重开；Windows另按专门记录构建验收。

## 2026-11-27：Windows 使用与部署可行性核对（未实施迁移）

- 目标：回答老师在 Windows 使用本系统的注意事项。读取父/本工程规则和两份记忆的当前/相关历史记录，核对 Git；保留已有两份记忆改动及未跟踪 `pace=cr-at-eol diff --cached --checkq`。读取 ProjectVersion、manifest/lock、MuJoCo 本机包/绑定、DLL/SO/meta、ExternalRuntimeBuildPostprocessor、PathTool、FileDialogUtility、XmlConfigTool、OperationLogTool、RunRecorder、StepDetailPanel、FieldCommissioningSettings、ServoTighteningController、VisionImageReceiver、RealRobotFollower 及 Python 入口。
- 已确认 Unity 2022.3.62f2c1，MuJoCo 包依赖 Linux 绝对路径；Assets/mujoco.dll 为 Windows x86_64，静态字符串 3.3.7，与当前本机包及绑定 337 一致，Windows VHACD DLL 也已存在。因此重点是包可移植性、插件平台配置和实际加载，不能误报 Windows DLL 缺失；不替换或升级库。
- Python 默认 /usr/bin/python3，视觉虚拟环境默认 vision_env/bin/python，Windows 需实际 python.exe。后处理只接受 StandaloneLinux64，Windows 会跳过外部脚本、compliance_config.json、可选视觉模型及中文字体复制；要单独准备交付。文件选择与 PathTool 已有 Windows 分支。
- 推荐仿真用户使用完整 Windows x64 Player，开发用户另用匹配 Editor/修复 MuJoCo 包位置；程序目录 Data/Files 等需可写，persistentDataPath 中的现场 JSON/报告/档案另行迁移。纯仿真不要求相机/电批完整环境；视觉和实物联动再核对 SDK、Python 依赖、端点/防火墙及既有互锁，保持真实动作安全开关。
- 修改仅父/子四份记忆，说明为什么 Windows 不能只拷 Linux 包或直接搬开发目录；未改运行代码、meta、场景、Prefab、设置、包引用或现场配置，未启动服务/设备、打包、暂存/提交。静态文件/二进制类型/版本字符串及官方 MuJoCo 3.3.7 Unity 插件、Unity 2022.3 Windows 构建文档核对完成，未做 Windows 加载、编译或 GUI/实机验证。
- 当前建议答复完成，Windows 移植与验收仍未实施。下一步准备独立 Windows 包并验导入 GLB、保存重开、碰撞/规划、仿真、历史/ZIP与目标机缩放；Editor 检查 MuJoCo/VHACD 插件 Windows x86_64 平台、包位置和 LoginScene→MainScene→RunScene，纯仿真不启用真实设备/反馈跟随，无本轮新增 Inspector 字段。

## 2026-11-27：分析 CATIA 原生模型导入方案

- 目标：用户询问模型需要支持 CATIA 时的改造思路；先分析，不实施。重读父/本工程规则、日志和上下文，查看Git，读取ModelImport、JointEdit、SceneEdit、GlbModel、PathTool、manifest及相关路径/保存引用。当前HEAD已为用户提交的3080449，本地新标签/同名origin跟踪分支一致；本轮未远端复核。开始仅有未跟踪 `pace=cr-at-eol diff --cached --checkq`，保持不动。
- 当前加载器glTFast 6.14.1；基类对话框GLB/glTF，接头/场景派生页均显式只允许GLB。保存复制modelFilePath到Files并持久化相对路径，碰撞恢复依赖文件/节点层级，替换模型也直接使用glTFast。因此新增CATIA文件后缀必须配套真实CAD转换器，不能直接将原生文件交给既有加载方法。
- 查询官方依据：Unity Asset Transformer SDK产品页 https://unity.com/products/unity-asset-transformer-sdk 、格式表 https://docs.unity.com/en-us/asset-transformer-sdk/2025.7/manual/functions/import-export 、导出建议 https://docs.unity.com/en-us/asset-transformer-sdk/2026.5/manual/sdktips/export-guidelines ；CAD Exchanger CATIA→GLB https://cadexchanger.com/catia-to-glb/ 及SDK授权 https://cadexchanger.com/products/sdk/pricing/ ；CAD Assistant https://opencascade.com/products/cad-assistant/ 。2026.5/2026.6 IO页面本轮访问失败，不以旧表推断最新版本上限或实际Ubuntu兼容。
- 推荐架构：CATPart/CATProduct等经本机独立转换进程输出GLB，Unity继续现有加载/预览/保存；商业SDK仅为候选，未选型采购或安装。若允许CATIA端先导出STEP，先采用离线转换成GLB的过渡路径；该路径不算直接读取CATIA原生格式。通过异步问题澄清老师要求，不能把等待答复当作同意某路线。
- 预计最小改动是ModelImport接转换、JointEdit/SceneEdit同步入口校验、GlbModel可选来源字段及转换辅助工具；旧XML/旧GLB继续兼容。转换成功再写入模型记录，输出GLB入项目Files，来源另记；保留装配层级/名称/实例变换、统一单位/轴向及合适三角化精度，避免破坏碰撞引用。转换器缺失/无许可仅报当前CAD导入不可用，不影响其他功能。GLB只承载运行网格，不将参数历史/精确曲面处理宣称已实现。
- 本轮只更新父/子WORKLOG和PROJECT_CONTEXT四份文档；源码/场景/Prefab/meta/设置/真实配置及Git索引保持，无Unity/设备/服务/网络上传操作。分析阶段完成、实现未开始，无新增编译/运行测试；最终git diff范围/空白核对。下一步需要具体CATIA后缀/版本和单件、带引用完整装配样例，先做转换验证再接入；Editor当前无需操作，实施后验尺寸/层级/颜色、保存重开、碰撞/替换及旧GLB。

## 2026-11-27：新 UI 与 V4 装配版本 GitHub 备份教学

- 目标：用户要求先上传一版并继续逐条讲解命令，由用户亲自操作。重读父/本工程 AGENTS、WORKLOG、PROJECT_CONTEXT、PUBLISH_2026-11-12 和 Git 忽略规则，核对分支/日志/标签/工作区/暂存区及 GitHub 引用；不覆盖现有 UI/连接快捷按钮/V4 改动。
- 当前 integration/wulaoshi-ui-20261112，HEAD f22d6b424ec585cff4270ebfcad2344b0a7d53d0，尚无上游/暂存内容；准备前 66 个已跟踪修改、121 个未跟踪文件，全部位于 .codex/Assets/ExternalCode/tests。GitHub 只读核对集成分支尚未上传、release/software-v1.0 仍为旧提交；建议新标签 v1.12-test.20261127 本地及远端未发现。
- 新增 .codex/PUBLISH_2026-11-27.md，更新父/子日志与上下文；解释八步命令的作用及预期结果，使用当前分支 push -u，独立创建/上传日期标签，再比较 HEAD/远端分支/标签解引用哈希。保留发布分支和旧标签，不要求先切分支或合并。
- 暂存范围含新 UI 和 meta、顶层 V4 运行文件、原始 V4 ZIP/解压资料、测试夹具和说明；沿用已有忽略规则，提醒原本被忽略的模型/字体需要本机副本。CRLF 差异用单条命令 core.whitespace=cr-at-eol 检查，不修改文件或 Git 配置。
- 本轮只变更五份文档，未改业务源码/场景/Prefab/meta/设置/现场配置或运行服务；不编译/跑硬件和旧回归。Git 差异空白检查通过，8组教程命令bash语法及188项add dry-run预览通过，HEAD/索引哈希保持，暂存区仍空。上传教学准备完成，真正 add/commit/fetch/push/tag 均未代用户执行；未执行前不声称备份成功。
- 下一步用户按教程执行，再核对三处哈希并从 GitHub 分支下拉框选择集成分支查看。Unity 仅需保存、退出 Play 等待导入编译，无新增 Inspector 操作；实际 Play、设备工艺/反馈验证继续沿用 UI/V4 记录，不由 Git 上传替代。

## 2026-11-12：V4共用装配链路移植完成（源码/无硬件验证）

- 目标与授权：用户同意此前V4方案，并要求参考历史适配。读取父/本工程AGENTS、WORKLOG、PROJECT_CONTEXT、V4分析/方案、0910统一通信、0923原节奏、V2迁移与现场误拦/预算/停止诊断；读取FieldSettings/Panel/Sequence、Servo、Dobot及实际任务、V26/ContactCycle/Session/Client/原算法、新V4柔顺/配置/工序及构建/测试。保留此前全部未提交UI、设备快捷按钮及上传V4原件，任务起点1628文件哈希/关键副本保存在/tmp。
- 新增运行副本ExternalCode/compliant_controller.py、compliance_profile.py、compliance_config.json、contact_plan.py、assembly_workflow.py。在现有Unity IO底座迁入V4联合载荷减载/有界Y/Z搜索、独立泄力和机械工序；旧V2底座与数值回归保留供兼容，实际ContactCycle明确调用新controller。微倾与齿位找正不开放，关闭/未填不会挡普通装配；不运行原件Tk/直接机器人TCP或第二套锁。
- 修改Assets/FieldCommissioningSettings.cs、FieldCommissioningPanel.cs、ServoTighteningController.cs、DobotController.Commissioning/Gateway/MotionDiagnostics.cs、ConnectCommander.FieldWorkflow.cs和Editor/ExternalRuntimeBuildPostprocessor.cs；Python顶层servo_contact_cycle/contact_session/unity_robot_client/cr10af_hybrid_x/V26/commissioning_preflight。策略contact-recovery-v4-20261105、接口6，调试/正式继续共用入口；Dobot只改相关参数检查/策略握手/泄力诊断，不重构运动或原规划/仿真后端。
- 配置按动作和设备解耦，保存/连接不要求完整动作参数，仅J1/J2不检查Python/接触预算，纯接触不查未用关节轨迹节奏/视觉/底盘/升降；实际任务才检查底盘/升降参数和相应停止/监控。必要范围/实时反馈/硬限/控制权/停止确认保留。所选V4配置在启动前冻结，关闭微倾/未用退出阈值不阻断卡入；电批时限只在有效完整周期准备时更新，不因未使用的无效拧紧参数改变手动动作。
- 新缺省卡入/退出预算0=自动；C#/Python统一公式按有效速度和段数加查询/有限恢复余量，默认20mm为150/111s。原明确预算仍为明确上限，不暗改旧JSON/行程/力限/方向；显式补足保存入口同步V4。C#外层排除人工确认等待而保留动作超时，新增原生产方法提取测试证明等待超过动作时限仍能继续、实际执行超时/取消/换周期/首因仍处理。
- 共用周期为准备→卡入→套接确认→本次拧紧OK且停转→固定扳手释放确认→泄力→轴向路径确认→退出→脱离确认→开口复位确认→已验证避让确认。正式粗定位已有准备确认传入周期，不重复；按钮显示当前事件，收起面板仍可见。确认编号绑定周期/事件，重复/旧点击/取消不越阶段。NG不自动退出或返程，单阶段成功不报整套完成。机械动作/最终侧移仍是人工核定，未伪造执行器控制或轨迹。
- 成功卡入/泄力记录awaiting_exit，同一服务/身份可在明确确认后继续泄力或退出，避免自己成功后被自己的记录永久拦住。异常/停转未确认/重启仍要求原恢复；取消尚未开始的新接触不留假锁，但取消尚未开始的续退会保留上次接触。新包Stop异常仍completed通过已有检查式停止修正；保留原GetForce/实际位移/expected_target/普通停止与取消/ToolTrace/首因和控制权。未知扭矩单位拒绝并可诊断，单位0/1不变。
- 新增Assets/Editor/V4ContactValidation.cs及meta、tests/test_v4_integration.py、smoke_contact_v4.py、ServoCycleHarness三文件；更新相关Python/C#回归与三类服务smoke，旧smoke_contact_v2保留兼容入口。JsonUtility测试替身改为忽略只读属性，准确对应Unity仅字段语义，避免估算属性在测试序列化时触发未选阶段校验。
- 最终Python153项通过、无跳过，含完整20mm实测模拟卡入/泄力/退出，111.883s。C#共384项：FieldWorkflow129、FieldRobot129、Offline22、DeviceConnectionUI98、ServoCycle6。隔离Unity2022.3.62f2c1无C#编译错，原SemiAutomatic检查及V4新增61条UI/JSON/预算检查通过，退出0；保留既有警告，不称零警告。
- 实际Python服务＋生产C#假网关/假电批验证全工序、旧确认拒绝、成功卡入→泄力→退出、重启阻断/显式只读恢复；工具smoke验证曲线/CSV/正转OK及新鲜停转/反转/手动停，隔离smoke验证模拟完成/取消、六实物命令拒绝和电批零连接。协议网络全部本机回环，Python/子进程附加非回环拒绝；首次沙盒socket/许可证IPC受限，后续仅对本机测试/隔离Unity提权。未Play、启动现场设备或读生产数据；测试暴露的未知单位诊断签名错误已修正并覆盖。
- 新增.codex/TIGHTENING_V4_MIGRATION_2026-11-12.md，更新FIELD_COMMISSIONING、旧适配/V2指引和方案实施状态、父/子上下文/日志。构建后处理加入必需compliance_config.json和V4说明；没有改场景/Prefab/既有meta/ProjectSettings/Packages或现场JSON，原件/ZIP及原UI工作保留，没有打包/暂存/提交推送/改refs。
- 本阶段源码移植与无硬件验收完成。证据/tmp/wulaoshi-v4-migration-20261112：python-final.log、csharp-final.log、unity-final.log、contact-final.log、tool-final.log、offline-service-smoke.log及final-audit.json。下一步用户退出Play等待导入，非Play可运行Tools/Validation/V4 contact UI and parameters，完整Linux构建新目录并安全关闭旧服务后部署。Inspector无新增绑定；需手验预算/两入口/每个机械确认/单阶段继续与取消重启、实际反馈/行程/避让和返程起点。实机工艺和原零有效反馈根因未据离线结论排除。
- 最终范围审计：无设备预检16项通过；72份原件/历史来源及ZIP保持输入哈希；本任务34个既有文件修改、13个新增，既有UI、场景/Prefab/meta/设置及Git索引保持，新增GUID无冲突，最终运行源与隔离Editor副本一致。六类最终进程均退出0；早期等待stdin的自建假网关已按精确DLL路径清理，无遗留本次设备服务。

## 2026-11-12：V4移植与避免过度防御方案

- 目标：用户询问怎么移植、怎样避免再次因过度防御无法运行；本阶段先回答具体方案，不开始替换代码。读取父/本工程规则/日志/上下文、V4分析报告，复核Settings.Validate、独立连接校验、ReadSettings、BeginFieldWorkflow及前次共用入口/网关证据；保留前面UI、设备快捷按钮、新V4目录/ZIP的全部未提交内容。
- 新增 `.codex/TIGHTENING_V4_MIGRATION_PLAN_2026-11-12.md`，同步父/子WORKLOG和PROJECT_CONTEXT。当前广域Validate确会检查无关设备/Python/其他运动域；不把这一问题泛化为已有独立机械臂连接和预算解耦失效，也不误称正式流程未接既有修复。
- 推荐沿用Unity独占机器人IO、现有Python电批服务及共用调试/正式流程，适配V4纯算法与新工序。保留公开入口、坐标/单位、tool_io诊断、取消/停止和恢复；修正新包停止异常仍completed的问题，不复制独立GUI/TCP/目录锁或新增大框架。
- 校验按所选动作和使用设备分开；可选找正/微倾缺配置只影响本功能，参数静态解释集中而设备动态条件仍执行端复核。明确每项新增阻断的适用动作、风险、实际值和解除办法，防止跨模块检查和阶段交接自锁。
- 两入口共用当前动作配置与预算；缺省自动计划、建议值、显式最大时限分开，不静默改旧JSON/力限/行程/授权。C#/Python/网关时限协调，人工等待与动作预算区分；停止/反馈监控仍保持。V4必要机械事件才人工确认，不每小步弹窗；单阶段成功不直接推进旧自动返程。
- 计划验收先验证有效配置可运行，再验证故障拒绝，覆盖可选功能关闭、只卡入不受退出/无关设备参数影响、旧JSON、正式/调试参数预算一致、软载荷恢复、停止失败及正常继续；先隔离假设备/Unity，实机另分阶段验收。
- 本轮仅五份Markdown变更，无运行源码/原件/现场配置/Unity资源改动，不需编译或新增运行测试；未启动Unity/服务/设备、未暂存提交推送。1629输入快照及文档差异审计在 `/tmp/wulaoshi-v4-plan-20261112`，Git索引/refs保持。
- 方案完成、实施未开始。下次从V4算法IO适配和按动作配置/预算着手，小步接入共用工序，无须先重构全部UI。当前无Inspector绑定和必须Editor操作；实施后手验正式RunScene/调试同阶段、暂停继续停止、人工机械确认及基础功能不受可选功能影响。

## 2026-11-12：只分析新交付管接头柔顺装配V4源码

- 目标：用户将新拧紧源码放到ExternalCode，要求先分析，未授权移植。重读父/本工程AGENTS、WORKLOG、PROJECT_CONTEXT、Git状态与前次共用链路结论。既有UI/设备快捷按钮全部未提交工作保留，新原件目录和ZIP已由用户放入；阶段快照1626个输入。
- 原件为ExternalCode/管接头柔顺装配_V4完整源码/ubuntu20_04_v4_20261105，VERSION=v4-20261105。读取版本/文档/找正说明、assembly/compliance配置、run/operator_panel/assembly_workflow、bounded_motion/compliant_controller/cr10af_hybrid_x、V26、v55_alignment/driver_settings_readonly、contact_session/action_lock/action_result/stop_runtime及8个测试文件，比较当前V2适配、C#Servo/Field共用入口、UnityRobotClient/网关/配置与诊断。
- 架构为独立Tk/Matplotlib→CLI子进程→机器人/电批直接TCP；现有应用为Unity独占机器人IO→网关→Python接触周期。V4无当前9100/9101监听/曲线、unity_status/configure_contact/auto_cycle契约，默认启动check，C#当前SERVO_TOOL_IP/PORT与新SERVO_IP/PORT不同，run_exit五参变两参并自行创建Dashboard/Feedback；不能直接覆盖。
- 功能变化：有界联合载荷评价与恢复、Y/Z0.025mm/路径1.2mm/偏移0.3mm/最多12轮20s、退出前独立泄力；可选Ry/Rz微倾默认关闭，专用电批低速找正commissioned=false。工序增加套接/固定扳手释放/完全脱离/脱离后开口复位/最终避让人工确认，重启撤销旧确认、job_id独立结果及父子进程锁。旧自动串联和反转回位明确禁用；本包不提供固定扳手执行机构控制或最终侧向避让路径。
- 时间预算核实：机器人CLI未显式传max-runtime-s时默认至少90s，显式值保留；隔离dry-run20mm/0.4mm/s理论50s，却仍接受显式12s。执行中有deadline，因此这是缺前置合理预算拒绝，不是无超时保护，更不是自动补全Unity旧JSON。现有分阶段预算校验和统一配置/时限仍需保留。
- 另外两项离线探针：随包内存Plant注入Stop异常，V4仍completed；再交guarded_run会清该阶段记录。低层reset_session对blocked记录即使PID存在仍删除；探针未走顶层action_lock，正常同目录动作锁还有保护，不能泛称所有命令均绕锁。当前Stop失败不成功/完整周期持久记录/身份及停止复核必须保留。新V26去掉我们加的结构化tool_io和ToolTrace，不能丢失原零反馈诊断；新未知扭矩单位拒绝更明确，但不证明旧现场零有效反馈已经解决。
- 验证：原ZIP33文件与解压逐字节一致，32条完整性清单大小/SHA256通过，23个Python源AST解析通过。复制到/tmp/wulaoshi-v4-review-20261112/package，使用临时sitecustomize禁真实socket（父/子进程继承）、禁桌面/Agg及临时缓存，不安装依赖；随包93测试92通过1桌面测试跳过，socket调用0。故障探针和CLI均为假Plant或无execute；没有原件import执行、生产服务、GUI/Play/设备动作。证据inventory.json/offline-tests.log/probes.json/probes.log/servo-v4-vs-current.diff。
- 新增.codex/TIGHTENING_V4_REVIEW_2026-11-12.md，包含差异表、工序图、预算/兼容点、离线复现和建议迁移范围；更新父/子WORKLOG/PROJECT_CONTEXT。仅文档/记忆改变，原件/ZIP、所有运行代码/现场JSON、场景/Prefab/meta/设置及现有测试不变；核对哈希和git空白/索引/refs，未提交推送/打包。
- 本轮分析完成，移植未开始。建议后续保留Unity独占通信和现有停止/取消/持久互锁，迁纯算法及共用分阶段编排，调试与正式入口同时适配；统一预算和冻结参数，微倾/找正保持关闭。现场释放/开口原点/最终避让及真实反馈仍待验证。用户本轮无需Unity/Inspector操作，下一步按分析结论确定迁移范围后再实施。

## 2026-11-12：核对拧紧修复是否只覆盖调试而遗漏正式全流程（只读）

- 同日用户追问“V2时间预算确实没有修到全局对吧”：再次读取父/子规则和记忆、git状态、ReadSettings/SupplementContactBudgets/RunAsync、Settings及Python validate_stage_budgets。明确没有全局自动给旧JSON补足预算；但正式全流程和调试共用校验，手动补足保存会更新configText及文件，后续正式流程会用新值。外部改文件需重读。仅更新父/子WORKLOG/PROJECT_CONTEXT；没有源码/参数/服务/设备变化，无需编译或Editor操作。澄清已完成，仍等待新程序后统一评估，不提前实施自动补时。

- 用户担心之前拧紧报错只在调试程序修改，明确要求先不修改，等待新拧紧程序。重读父/本工程AGENTS、WORKLOG、PROJECT_CONTEXT，TESTDATA_DIAGNOSIS_2026-10-30、V2审查/修复记录；读取Simulation/FieldCommissioningPanel/Settings、ConnectCommander/FieldWorkflow、ServoTighteningController、Dobot相关接口、RunScene开始按钮事件、顶层V26/servo_contact_cycle/unity_robot_client/cr10af算法和启动路径。之前UI及快捷连接改动全部保留。
- 正式入口核实：RunScene/StatusReal/StartBtn仅持久绑定Simulation.StartRun；该方法真实模式转到同对象FieldCommissioningPanel.StartSemiAutomaticAsync（48行）→RunAsync（333行）。调试面板Contact/Single/Multiple与正式SemiSingle/SemiMultiple共用RunAsync，406—415行分别直接/作为序列回调调用同一ContactAsync（571行）；统一servo.PrepareFieldServiceAsync，再由RunContactCycleAsync(false)发同一auto_cycle。没有额外一份正式完整周期未更新的已知代码分支。
- Python共用关系：Servo默认启动顶层ExternalCode/servo_tcp_client_fault_control_v26_28Nm_abnormal_stop_only.py，Assets场景/Prefab未发现另一个序列化Servo实例覆盖路径；该文件1594行构造同一ContactCycle并传prepare/hold/start/stop/finish回调。servo_contact_cycle._run完整周期调用共用start_cycle_tool→_do_start_forward，卡入与退出统一_stage；只读检查10个核心C#/Python文件均与HEAD=f22d6b4一致，之前UI迁移未覆盖这些后端。
- 已知修复确认：共享UnityRobotClient在无preview时省略expected_target；hard_stop_driver、quick_stop_for_home、fast_stop_after_home_reverse不再设/清stop_requested，完整周期的卡入前hold/正常结果停止也走这些已修逻辑；tool_io及ToolTrace经Servo主线程队列进入Field报告日志。接口仍5/profile contact-compliant-v2-20261029。上述是源码覆盖确认，不是现场错误已全部消失的证明。
- 预算易混点：ReadSettings解析同一configText，RunAsync按实际模式ValidateContactBudget；完整周期验证双方向。SupplementContactBudgets（259行）只在显式点击时补时、AtomicWrite并更新configText，调试与正式入口随后共用更新值；外部修改需重读/重新加载，完整流程不自动替旧JSON改预算。旧20mm/30s仍可正确被预检拒绝；90s也不能保证包含查询/停止/搜索后完成20mm。
- 遗留边界：10-30完整周期的电批零有效反馈，当时补的是收发/帧/停转证据，根因仍需新现场报告确认，不能说已修好。退出查询/调度导致90s耗尽亦无实物修复证明。底部手动开始拧紧/反转仅发forward/reverse；全流程验证（模拟）走auto_cycle_sim，不是实物完整周期验收。现场旧构建目录/已驻留Python是否新版本，本次未检查，不以本机源码一致替代部署核对。
- 验证：仅15项调用链/修复存在性静态核对、5个Python源AST解析、场景事件及HEAD哈希；未import生产Python、编译/跑动态回归、Play、启动/停止服务、读写现场JSON或连接硬件。/tmp/wulaoshi-tightening-audit-20261112保存1592输入哈希及review.json；最后核对仅父/子WORKLOG/PROJECT_CONTEXT变化，Git索引/分支/HEAD/备份标签保持。
- 本次只读核对已完成，无运行代码/配置修改。用户本轮无需Unity/Inspector检查；下一步等新程序提供后统一比较接口、停止/取消、反馈证据、配置/预算和共用调度，再决定迁移范围，当前不提前改旧版。

## 2026-11-12：在设备连接窗口旁添加快捷连接与断开

- 目标：用户保留现有收放窗口，同时要求旁边有简单的连接/断开按钮。读取父/本工程AGENTS、WORKLOG、PROJECT_CONTEXT、DeviceConnectionPanel、Simulation、正式RunScene内StatusReal/按钮/文本RectTransform、FieldCommissioningPanel及ChassisJog入口、Dobot/Robokit只读状态、现有DeviceConnectionUiHarness；保留全部原未提交UI/底部栏改动，保存1592输入哈希。
- 先梳理实际设备链路：快捷入口调用现有DeviceConnectionPanel.ConnectAllAsync/DisconnectAll，后续使用Dobot.ConnectAsync、Robokit.ConnectAllAsync、Lift.ConnectAsync和原断开/流程停止守卫；只建立/断开通信。机械臂每次连接重读已保存现场JSON端点，底盘/升降保留原窗口草稿；不改仿真对象、协议、速度/单位或运动路径。
- 仅修改Assets/DeviceConnectionPanel.cs：保留ConnectBtn的“设备连接”窗口开关，将原隐藏ConnectBaseBtn和DisconnectBtn复用为80×38“连接”“断开”，整个运行时ButtonClickedEvent重建以去掉原持久回调；设备窗口入口152×38向左让位，三按钮间距12，开始运行位置保持。新增快捷回调直接共用原三设备入口；Update使用已缓存引用刷新interactable，连接中/任务占用不可重复连接，但断开可沿原取消或安全停止处理；快捷回调在仿真模式拒绝操作。OnDestroy清理三个监听，无新增场景绑定/对象。
- 修改tests/DeviceConnectionUiHarness/Program.cs与Stubs.cs，旧回归加快捷行为共98项通过，覆盖三设备路径/旧回调隔离、窗口独立保留、端点重读/不保存配置、不上电/使能/重定位、连接中重复/取消、流程占用停止而不直接断线、仿真模式和缺绑定、重复初始化/监听清理。使用/tmp artifacts构建后直接dotnet执行新DLL，确保没有误跑默认bin中的旧程序；临时JSON结束清理。
- 隔离Unity2022.3.62f2c1编译通过，QuickConnectionUiPreview临时帮助器15项通过：实际场景三按钮标签/引用、持久事件隔离、复用不增对象、真实/仿真/连接中状态及1080p/720p间距。目视确认设备连接→连接→断开→开始运行无重叠，左侧动态工具栏也有余量，正常退出0。帮助器只反射UI构建/状态，RuntimeConsole.Start仅创建工具栏；未调用DeviceConnectionPanel/设备/服务Start、任何网络连接回调或生产JSON，没有Play或实物动作。
- 更新父/子WORKLOG、PROJECT_CONTEXT及UI_AUDIT。证据/tmp/wulaoshi-quick-connect-20261112/{device-ui-tests.log,unity-preview.log,quick-connect-1080.png,quick-connect-720.png}；预览的右侧“已连接/在线”是原序列化占位，不代表实际连接。未新增主Assets测试帮助器或meta。
- 本次源码和无设备验证完成，场景/Prefab/既有meta、ProjectSettings/Packages/ExternalCode、现场配置、控制器和原连接/停止后端保持；最终核对哈希及git -c core.whitespace=cr-at-eol diff --check。仅1运行时C#、2测试文件和记录改动，未暂存/提交/推送或打包。
- 用户停止Play等编译，进入真实运行页检查三按钮与原窗口开关，连接中应禁重复连接且保留断开，设备状态应看实际通道/反馈，细节仍进原窗口查看；任务占用时遵循原停止流程。无需Inspector重挂。实际网络/实物连接待现场验证，下次从实际界面反馈或连接结果继续。

## 2026-11-12：修正用户截图中的运行页工具栏重叠

- 目标：用户反馈“查看已布置的接头”与“隐藏碰撞”重叠。重读父/本工程AGENTS、WORKLOG、PROJECT_CONTEXT、UI_AUDIT、RuntimeConsole、JointReplace、RunScene底部RectTransform及Canvas Prefab，核对VisionImageReceiver/ServoTighteningController的视频/服务/手动按钮工厂。已说明上轮预览漏看此重叠；原38项检查属于绑定/状态检查，没有保证所有运行时按钮几何均不重叠。保留全部原未提交UI工作，阶段起点保存1592输入哈希。
- 原因：CreateColliderToggleButton固定把碰撞按钮放在日志左侧120单位，未给接头记录按钮（含隐藏的Show/Hide状态）保留178单位宽度，造成重叠。
- 仅修改Assets/RuntimeConsole.cs：CreateToggleButton按JointReplace四个动作按钮的真实边界预留碰撞按钮宽度和两个12单位间隔；已有同一锚点/同一行、位于日志及右侧的按钮一起右移，兼容视频/伺服UI先创建，后创建仍沿日志新位置。碰撞按钮按日志实际宽度定位，已有对象也重新定位；再次初始化不累积位移。不改公共接口、监听行为、日志过滤、碰撞功能、认证/数据库、设备通信或执行路径；无Update新增查找。
- 验证：隔离Unity2022.3.62f2c1编译通过；修前12组均复现遮挡，修后182条断言通过，覆盖1920×1080/1280×720、无记录/记录收起/记录展开，以及视频/服务按钮先/后创建；验证幂等、相邻按钮间距、最右侧动态按钮不侵入运行操作区。两种分辨率渲染目视通过，批处理正常退出0。测试帮助器仅在/tmp工程，调用生产UI工厂和内存显示状态，不进入Play、不启动服务/视频流、无设备网络或记录保存。
- 更新父/子WORKLOG、PROJECT_CONTEXT及UI_AUDIT，并在旧预览图库顶部标注新底部栏预览；原28图保留当时证据，不当最终底部布局。证据/tmp/wulaoshi-toolbar-20261112，before.log/after.log及before-/after-*.png；临时ToolbarOverlapPreview帮助器没有加入主Assets。
- 本处修正完成，哈希核对本阶段仅RuntimeConsole及文档变化，场景/Prefab/既有meta/设置/外部与设备程序均保持；日志缓冲、碰撞执行及后台逻辑未变，git空白通过。没有暂存/提交/推送。仍需实际Play验收；四处原有Missing Script不属于本次修改。
- 用户停止Play等编译，重进运行页检查“替换接头→查看已布置的接头→隐藏碰撞→展开日志”，切换接头列表及日志展开/收起，再看真实页的视频/服务按钮间距。无需Inspector重新挂载，下次从实际分辨率反馈小范围调整。

## 2026-11-12：检查全部正式入口UI并修正发现的问题

- 目标：用户要求“再检查一下，全部的UI”，随后要求继续。重读父/本工程AGENTS、WORKLOG、PROJECT_CONTEXT、移植说明、场景和Prefab引用、登录/用户/权限/状态/三编辑页/UIUtil/历史/操作日志/Simulation/RuntimeConsole及相关验证；读取老师交付和旧工程定位缺失脚本。任务开始时已有新UI迁移及历史样式等未提交工作，全数保留，保存1589个输入哈希。
- 检查LoginScene→MainScene→RunScene正式入口：登录、顶部/侧边导航、项目/场景/接头列表及编辑、用户、操作日志、日期资源、记录/详情、确认/消息/状态、两种运行页、运行日志和设备UI。旧Main虽在构建列表但不是登录目标，RunScene16/21等实验场景未列为正式界面重新验收。
- 修改9个既有运行时文件：Scripts/Function/UserEdit.cs补TitlePanel/BackBtn的一次性缓存、部门占位、失败消息与每次打开初始化权限；Scripts/Behaviour/PrivilegeToggleControl.cs空账号/空权限清六项开关；Behaviour/StatusPanel.cs用Color32修正HDR错误；Tool/UIUtil.cs新增AlignFooterActions；Function/ProjectEdit.cs、JointEdit.cs、SceneEdit.cs在整页入口调整底部按钮边界；Function/Login.cs无相机时创建场景内cullingMask=0的清屏相机并防重复；Assets/RuntimeConsole.cs右对齐过滤框以免遮挡日志标题。
- 新增Assets/Editor/AllUiValidation.cs及meta，38项无硬件检查；修改Assets/Editor/SemiAutomaticValidation.cs过期“启动程序”断言以匹配原有“启动拧紧服务”，没有修改生产伺服逻辑。新增.codex/UI_AUDIT_2026-11-12.md，更新移植说明及父/子WORKLOG/PROJECT_CONTEXT。当前阶段没有改场景、Prefab、既有meta、设置、外部程序、实际账号/数据库或设备后端。
- 验证：/tmp/wulaoshi-ui-20261112/project隔离Unity2022.3.62f2c1编译通过，全UI38、管理84、半自动工具栏检查通过；53条隔离LiteDB夹具19项历史检查通过并清理。DeviceConnectionUiHarness81、ChassisJogUiHarness28、RuntimeConsoleHarness23项通过，产物走/tmp。23张页面/状态批量渲染，另单独渲染日志Canvas，复用6张历史1080p/720p图，选28张建立可检索图库。日志过滤框修复另有标题避让/边界检查、实际渲染及编译通过；两个批处理正常退出0。
- 非Play测试处理：隐藏TMP下拉模板遵循包Awake行为，显式驱动滚动布局；glTFast使用测试代理；独立Overlay日志Canvas只在帮助器转相机供截图，不写入生产场景。运行页中央3D/视频/实时曲线未验收，序列化设备状态文字不是实物证据；日志正文实际可读性仍须Play复查。没有调用Simulation.Start、硬件回调、生产账号保存/数据库或真实ZIP导出。
- 已查明4处旧Missing Script：LoginScene/Canvas/Background、MainScene/SimulationPlatform/TransformHandler、MainScene/SimulationPlatform/Canvas/MainWindow、RunScene/SimulationPlatform/RunObject。RunObject旧GUID在21.1对应DynamicEdgeArrowGuide，会创建DontDestroyOnLoad Canvas；当前已有PointerCanvas，未直接恢复以免重复。其余3处来源未找到。与HEAD核对原序列化组件块保留；外部MuJoCo包已纳入GUID盘点，未误报为缺失。
- 最终审阅本阶段差异、原场景/Prefab/meta/核心/Packages/ProjectSettings/ExternalCode哈希、资源GUID及git -c core.whitespace=cr-at-eol diff --check。当前源码补漏与隔离检查完成，完整Play和实物验收未完成；未暂存/提交/推送/打包，HEAD及发布分支/备份标签保持f22d6b4。证据/tmp/wulaoshi-ui-audit-20261112/{verified.log,console-final.log,inventory.json,index.html}。
- 下次从实际Play反馈及旧脚本来源继续。停止Play等编译后从LoginScene检查登录→三列表/编辑/返回→编辑用户再新建（权限清空）→操作日志→记录筛选/分页/详情→运行页/日志正文；还要看实际模型预览/切割重开、视频/曲线、有效目录/ZIP。无需新增Inspector挂载，UserEdit.BackButton运行时补齐；不需要重配设备参数。

## 2026-08-13 - 最终复测通过与碰撞生成问题完整结论

### 本次任务目标

- 复核修复后的最新Unity运行日志。
- 验证碰撞生成、机器人位姿、MuJoCo稳定性和后续规划是否正常。
- 整理本次“切割后机器人被推飞/卡顿/闪退”的完整原因链。

### 读取的关键文件和证据

- `AGENTS.md`、`.codex/WORKLOG.md`、`.codex/PROJECT_CONTEXT.md`
- `Logs/Log_2026-08-13_16-44-01.log`
- Unity当前`Editor.log`及上一轮崩溃的`Editor-prev.log`
- 项目`MUJOCO_LOG.TXT`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`中`default (1)`和`geom_13`

### 最新运行结果

- 同一装配模型31个源Mesh成功生成80个凸包、1930个顶点、3540个三角面，耗时
  11.14秒；生成后有80个MjGeom。
- MuJoCo场景只重建1次，64M arena生效，状态恢复和`mj_forward`完整返回。
- `ncon=1 / nefc=12`；修复前相同模型为`247 / 1220`，异常约束已基本消失。
- 唯一初始接触为`default (1) <-> geom_13`，1个接触点，`dist=-0.004098 m`。
  两个名称均为RunScene中原先存在的序列化MjGeom，不属于本次动态创建的`_Hull_`
  凸包；生成后机器人位移`0.0000 m`、转角`0.00°`，因此它不是本次支架凸包造成的
  强制分离。
- PhysX包围盒重叠0、确认穿透0；用户随后用Ctrl拖动机械臂接触支架，碰撞响应正常。
- 后续BIT*完成2个任务，任务流程正常结束；当前Editor.log没有fatal signal、invalid
  pointer、arena溢出或新的Nan/Inf QACC。`MUJOCO_LOG.TXT`修改时间仍停在16:25旧故障。
- BIT*过程中出现少量采样超时警告，但每次搜索最终成功，与碰撞生成故障无关。

### 问题原因整理

1. **装配体卡顿和第一次大位移**：旧生成器每处理一个Mesh就激活MjBody/MjGeom并让出
   一帧，31个零件触发31次完整MjScene重建；插件只有限恢复状态，造成明显停顿和机器人
   15.6483米跳变。改为全部未激活生成、最后一次交换并完整保存/恢复运行状态。
2. **批量后第一次闪退**：一次恢复全部几何后，由错误几何产生265个接触、1310个约束，
   MuJoCo默认约200KB arena不足，在`mj_projectConstraint`栈分配失败。arena改为64M，并
   用`2/1`过滤禁止固定场景凸包互相碰撞。
3. **不再闪退但机器人仍被推开**：GLB网格顶点以毫米保存，glTFast把顶层`0.001`比例
   保留在Unity Transform；PhysX会继承该比例，MuJoCo的`MjMeshShape`却只导出
   `mesh.vertices`，忽略Transform缩放。结果MuJoCo中的支架凸包约放大1000倍，产生
   `247/1220`接触/约束并把机器人推走1.0673米。现给MuJoCo单独使用烘焙完整层级变换
   的网格副本，PhysX和可视化继续使用原网格。
4. **缩放修复后的诊断闪退**：几何已经正确并降到`1/12`，但新增诊断调用自动生成的
   `mj_id2name` C#字符串绑定，错误释放MuJoCo内部只读指针，触发
   `munmap_chunk(): invalid pointer`。现改为按活动`MjGeom.MujocoId`构建纯托管名称映射。

### 修改情况与当前结论

- 本轮只更新项目内`.codex/WORKLOG.md`和`.codex/PROJECT_CONTEXT.md`，没有继续修改代码、
  场景或碰撞参数。
- 本问题现已通过运行验收：生成不再推飞机器人、不再闪退，规划和主动接触测试正常。
- 当前诊断仍会输出“31个非单位缩放”“同时创建PhysX与MuJoCo”等提示，它们用于说明
  模型特征和排障配置，不代表本次运行失败。

### 后续建议

- 保存一次该场景的`.collider.xml`后，再退出并重新进入RunScene测试自动加载路径；
  `Simulation.CreateColliderObject`已使用同一缩放烘焙工具，但该持久化路径尚未得到本轮
  实际运行验收。
- 若以后导入其他单位或带非均匀缩放的GLB，应保留`[MuJoCo缩放诊断]`和接触对摘要，
  以便快速判断模型单位问题。

## 2026-08-13 - 缩放修复复测闪退：修复mj_id2name无效释放

### 本次任务目标

- 定位缩放烘焙版本生成结束后Unity再次闪退的直接原因。
- 保留安全的接触对诊断，同时避免任何MuJoCo原生字符串内存所有权问题。

### 读取的关键文件和证据

- `AGENTS.md`、`.codex/WORKLOG.md`、`.codex/PROJECT_CONTEXT.md`
- `Logs/Log_2026-08-13_16-40-39.log`、Unity `Editor.log`、项目`MUJOCO_LOG.TXT`
- `Assets/AutoColliderGen_Final.cs`和MuJoCo `MjBindings.cs`、`MjComponent.cs`

### 闪退证据与结论

- 31个零件和80个凸包均完成生成，状态恢复后的`mj_forward`成功返回：arena为64M，
  `ncon=1`、`nefc=12`。相比修复前的`247/1220`大幅下降，说明缩放烘焙本身有效，且
  这次不是arena耗尽。
- 上述日志之后立即出现`munmap_chunk(): invalid pointer`和fatal signal 6；调用位置正好
  是新增接触名称诊断。
- MuJoCo的`mj_id2name`返回模型内部只读`const char*`，但当前自动生成绑定声明为返回
  C# `string`。Linux P/Invoke封送在返回后错误处理该指针，导致无效释放并终止Unity。
- `MUJOCO_LOG.TXT`修改时间仍停留在16:25，未产生新的MuJoCo求解器错误。

### 修改的文件与内容

- `Assets/AutoColliderGen_Final.cs`
  - 接触诊断完全移除`MujocoLib.mj_id2name`调用。
  - 改为扫描当前活动`MjGeom`，使用已经绑定的`MujocoId`建立`id -> MujocoName`纯托管
    字典；未找到的ID只显示`geom#数字`。
  - 接触数组和距离统计保留，不读取、不修改也不释放MuJoCo名称缓冲区。
- `.codex/PROJECT_CONTEXT.md`、`.codex/WORKLOG.md`

### 验证情况

- `dotnet build Assembly-CSharp.csproj --no-restore`通过：0错误，18条项目原有警告。
- `git diff --check -- Assets/AutoColliderGen_Final.cs`通过。
- 未修改场景、模型、碰撞参数、arena或机器人控制逻辑。

### 当前状态与下次检查

- 本次由诊断代码引入的原生无效释放已修复；仍需Unity重新运行确认不再退出。
- 重新生成同一模型后，预期仍为约`ncon=1/nefc=12`，并能安全输出这一组接触对象。
- 若机器人保持原位，则缩放问题完成；若仍有轻微异常，再根据唯一接触对名称判断它是
  正常机器人-地面接触还是场景凸包与机器人接触。

## 2026-08-13 - 机器人生成后散开：补充MuJoCo接触对与运行时缩放取证

### 本次任务目标

- 继续排查批量生成后Unity不再退出、但机械臂与底座被MuJoCo推散的问题。
- 纠正把截图右上深蓝色UI画布误认成异常碰撞几何的判断。
- 先增加不改变物理行为的诊断证据，再决定是否修改网格坐标或接触过滤。

### 读取的关键文件和证据

- `AGENTS.md`、`.codex/WORKLOG.md`、`.codex/PROJECT_CONTEXT.md`
- `Assets/AutoColliderGen_Final.cs`、`Assets/ColliderGenerationDiagnostic.cs`
- 本地MuJoCo插件的`MjEngineTool.cs`、`MjMeshShape.cs`、`MjcfGenerationContext.cs`、
  `MjBindings.cs`
- `Logs/Log_2026-08-13_16-29-48.log`与
  `Files/9abf8d61-8941-4b75-a575-fe01ed3e385c/simple_20260813144530.glb`

### 修改的文件

- `Assets/AutoColliderGen_Final.cs`
- `Assets/ColliderGenerationDiagnostic.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动及原因

- 在状态恢复后的第一次`mj_forward`之后，按几何体对汇总MuJoCo接触：输出总接触点数、
  接触对象组数、最深20组几何体名称、每组接触点数和最小`dist`。这样能直接判断接触
  来自生成场景与机器人、机器人内部，还是其他对象，同时限制日志数量避免刷屏。
- 每个参与生成的源Mesh现在记录运行时层级路径、`lossyScale`、Mesh局部Bounds尺寸和
  Renderer世界Bounds尺寸；生成摘要单独列出最多20个非单位缩放对象。
- 进一步核对glTFast 6.14.1源码，确认其会把GLB矩阵比例写入`Transform.localScale`；
  MuJoCo插件的网格导出和组件坐标转换均不处理该缩放，因此无需依赖截图即可确认比例
  在MuJoCo路径中丢失。
- 新增`MujocoMeshTransformUtility.CreateBakedMesh`：从Unity完整`localToWorldMatrix`
  中剥离MuJoCo本来会写入的位置/旋转，把剩余缩放、镜像和剪切烘焙到专用网格副本。
- 生成时只有`MjMeshShape`使用烘焙副本；MeshCollider、彩色诊断Mesh和原模型继续使用
  原始网格，避免Unity重复缩放。`Simulation.CreateColliderObject`重新加载保存碰撞体时
  也调用同一工具，保存文件仍保持原局部坐标。
- 没有关闭场景与机器人接触，也没有修改现有接触过滤参数；用户指出的深蓝色UI画布
  不再作为任何碰撞判断依据。

### 当前判断

- 16:30实测确认状态恢复成功后仍立即存在`247`个MuJoCo接触和`1220`个约束；约5秒后
  机器人移动`1.0673 m`，而PhysX穿透为0。问题已从“反复重建/状态丢失”进一步收敛到
  MuJoCo中的实际接触或坐标表示。
- 原始GLB确有毫米网格和顶层`0.001`矩阵；glTFast保留该Transform比例，而MuJoCo导出
  漏掉比例，因此生成碰撞体在MuJoCo中尺寸错误已由完整代码链确认。新增接触日志用于
  验收修复后接触是否消失，并排除同时存在的其他接触问题。

### 验证情况

- 缩放烘焙和接触诊断完成后，`dotnet build Assembly-CSharp.csproj --no-restore`通过：
  0错误，18条均为项目原有警告。
- `git diff --check`对本轮两个脚本通过。
- 未修改场景YAML、GLB、机器人控制、真实设备逻辑或碰撞行为。

### 当前是否完成与下一步

- 代码层缩放修复和诊断增强已完成，Unity运行验收尚未完成。
- 在Unity重新生成一次后，搜索`[MuJoCo接触诊断]`和`[MuJoCo缩放诊断]`；重点保存最深
  接触对名称、源Mesh的lossyScale和局部/世界尺寸。
- 预期同一模型的`ncon/nefc`会从`247/1220`明显下降，机器人位移应接近0；若仍有接触，
  直接按新增接触对名称继续处理实际相交零件，不再猜测。

## 2026-08-13 - 批量 MuJoCo重建首次测试闪退与原生内存修复

### 闪退证据与根因

- 最新测试日志为 `Logs/Log_2026-08-13_16-25-03.log`；31个源 Mesh均完成 V-HACD，
  项目日志在最后一个零件后立即中断，说明闪退发生在统一启用 MjGeom/重建阶段。
- `MUJOCO_LOG.TXT` 在16:25:26给出明确原生错误：
  `mj_stackAlloc: out of memory, stack overflow at mj_projectConstraint`；当时
  `ncon=265`、`nefc=1310`，arena最大约204768字节、可用99864字节，但一次还需
  104800字节。
- 随后 `Editor-prev.log`记录 Unity收到 fatal signal 5并退出。这不是托管C#异常，也不是
  状态数组越界的现有证据，而是一次性保留机器人当前位置后，较多接触约束超过 MuJoCo
  默认自动分配的内部 arena。

### 修复内容

- `RunScene`的 `MjGlobalSettings.GlobalSizes.Memory`由`-1`改为`64M`；生成器也新增
  `mujocoArenaMemory=64M`并在批量重建前运行时确保该设置生效，避免其他入口仍使用过小
  自动值。
- 新增`disableGeneratedGeomSelfCollision`：生成的场景凸包使用
  `contype=2 / conaffinity=1`。依据本地 MuJoCo 3.3.7的`filterBitmask`规则，两个生成
  凸包之间不会碰撞；默认`1/1`机器人仍能与生成场景发生接触。
- `Simulation.CreateColliderObject`加载已保存碰撞体时同样应用2/1过滤，避免重新加载后
  恢复无意义的场景内部接触。
- 状态恢复的`mj_forward`成功返回后新增arena字节数、`ncon`和`nefc`日志，下一次可直接
  判断内存余量与接触规模。

### 验证与下一步

- `dotnet build Assembly-CSharp.csproj`通过：0错误，18条项目既有警告。
- 尚未完成Unity运行复测。下一次应先确认不再闪退，再检查日志中的arena、ncon/nefc、
  MjScene重建次数和机器人位移；若ncon仍高且机器人移动，则说明机器人确实与某批
  MuJoCo凸包接触，需要继续输出具体 geom接触对，而不是继续增加内存掩盖几何问题。

## 2026-08-13 - MuJoCo碰撞体批量重建与运行状态保护

### 修改目标

- 修复装配体碰撞生成时每个源 Mesh分别触发一次 `MjScene.RecreateScene()`，导致机器人
  位姿跳变15.6483米和明显卡顿的问题。
- 恢复场景模型的 MuJoCo碰撞表示，使 BIT*/IK仍能使用新生成障碍物，而不是长期停留在
  仅 PhysX诊断模式。

### 修改文件

- `Assets/AutoColliderGen_Final.cs`
- `Assets/ColliderGenerationDiagnostic.cs`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`（只将实际运行引用的生成器重新开启
  MuJoCo，并明确启用两个新保护开关；保留场景中其他既有改动）
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 实现内容

- 新增 `batchMujocoSceneRebuild`，默认开启。运行时生成的新 `_MjRoot`先保持未激活，全部
  V-HACD凸包准备完成后在同一帧统一启用；旧生成物也在同一次批量交换中移除。
- 新增 `restoreMujocoStateAfterRebuild`，默认开启。在批量交换前保存 MuJoCo的时间、
  `qpos/qvel/act/ctrl`、warm-start、外力和 mocap状态；等待唯一一次重建完成后恢复状态，
  调用 `mj_forward`并同步 Unity对象。
- 不再在每个零件开始时单独清理旧 `_MjRoot`，避免重新生成时因逐零件 OnDisable再次造成
  多次重建。
- 移除循环中每10个 Mesh执行的 `GC.Collect/WaitForPendingFinalizers`，保留每个源 Mesh
  后短暂让出主线程，但此时 MuJoCo组件尚未激活，不会触发重建。
- 清理命令改为直接查找所有生成根节点，能覆盖未激活的批量节点。
- 诊断位姿错误提示不再一概归因于碰撞强制分离：有 PhysX穿透时提示检查凸包；无穿透
  但发生 MjScene重建时提示检查重建和状态恢复。
- 诊断现在以“MjScene仅重建1次”为批量成功标志；超过1次会明确提示存在其他脚本同时
  增删 MjComponent。

### 验证情况与下一步

- `dotnet build Assembly-CSharp.csproj --no-restore`通过：0错误，18条均为项目既有警告。
- 尚未在 Unity运行时执行新的 MuJoCo对照测试。下一次应使用同一装配体生成，预期日志：
  `MjGeom=80`、`MjScene重建=1`、机器人位移接近0、PhysX穿透0，并出现
  `[MuJoCo批量重建] ...成功恢复重建前运行状态`。
- 若仍发生位姿变化，应保留本次日志再核对重建前后 qpos地址；不要先扩大改动到真实设备
  控制或规划逻辑。

## 2026-08-13 - 仅 PhysX 对照实验确认机器人位姿跳变根因

### 测试配置与结果

- 用户取消 `createMujocoGeoms`，保留 `createUnityPhysicsColliders`，使用同一装配体
  `simple_20260813144530` 再次生成。
- 最新项目日志：`Logs/Log_2026-08-13_16-07-46.log`。
- 本次仍由31个源 Mesh生成80个凸包，最终 MeshCollider仍为111个，说明 V-HACD与
  PhysX凸包生成流程完整执行；MjGeom为0、MjScene重建为0。
- 结束检查：PhysX疑似重叠0、确认穿透0，机器人位移0.0000米、转角0.00°。
- 耗时由同时创建 MuJoCo时的18.29秒下降到10.95秒，减少7.34秒，约快40%。

### 已确认结论

- 同模型、同80个凸包，在仅 PhysX模式下机器人完全不移动；启用 MuJoCo时机器人移动
  15.6483米且发生31次 MjScene重建。因此本次“机器人被弄飞”的主因已经锁定为运行中
  逐零件添加 MjGeom导致的 MuJoCo场景反复重建/状态同步跳变，不是 PhysX切割凸包
  对机器人的强制分离。
- 现有原始31个 MeshCollider与新增80个凸包 MeshCollider仍属于重复物理表示，可能影响
  后续性能和碰撞精度，但不是本次机器人位姿突变的直接原因。
- 后续修复方向应是先离线/批量建立全部 MjBody/MjGeom，再只请求一次 MjScene重建，并
  在重建前后完整保存、恢复和前向计算机器人状态；修复前不应恢复当前逐零件 MuJoCo
  动态生成方式。
- 本轮只复核日志并确认根因，没有修改运行代码或场景。

## 2026-08-13 - 首次装配体碰撞诊断结果复核

### 日志位置纠正

- 用户在 15:59 已实际执行诊断。Unity 随后发生过重启/日志轮转，本次完整控制台记录
  位于 `~/.config/unity3d/Editor-prev.log`，不是新的 `Editor.log`。
- 项目内对应运行日志为 `Logs/Log_2026-08-13_15-58-55.log`。后续排查必须先按时间
  检查 `Editor.log`、`Editor-prev.log` 和项目 `Logs`，避免因轮转漏掉本次执行。

### 本次实测结果

- 当前模型 `simple_20260813144530`：源 Mesh 31，理论凸包上限 992，实际生成凸包
  80，耗时 18.29 秒。
- 生成前已有 31 个 MeshCollider；生成后为 111 个 MeshCollider，并新增 80 个
  MjGeom。80 个 V-HACD输出均缺法线，已由新代码补算。
- 生成结束检查：PhysX包围盒疑似重叠 0，`Physics.ComputePenetration`确认穿透 0。
- 同一期间机器人记录到 15.6483 米位移、0.76°转角；MjScene共重建 31 次，数量与
  装配体源 Mesh数完全一致。

### 当前判断

- 现有结果不支持把这次 15.65 米跳变直接归因于“最终凸包仍压住机器人”。结束时没有
  PhysX重叠；虽然一次性结束检查不能完全排除生成过程中的瞬时穿透，但 31 次 MjScene
  重建与位姿突变同时出现，使 MuJoCo运行时逐零件重建/状态恢复不完整成为第一嫌疑。
- 诊断脚本当前红色提示把明显位姿变化直接解释成碰撞强制分离，措辞过度，需要后续改为
  同时提示“瞬时物理穿透或 MuJoCo场景重建导致的状态跳变”，并用隔离测试再下结论。
- 下一次应先测仅 PhysX：`createUnityPhysicsColliders=true`、
  `createMujocoGeoms=false`。若 MjScene重建降为 0 且机器人不再移动，即可确认主要根因
  是 MuJoCo动态重建；再决定批量创建后单次重建及完整状态保存方案。
- 轮转日志中大量 Gizmo缺法线及 MuJoCo运行时异常包含更早的执行/脚本热重载阶段；本次
  15:59生成区间内未出现新的异常堆栈，不能把整份历史计数直接算到本次生成上。
- `LoginScene` 等场景的 Missing Script警告是另一项场景引用清理问题，目前没有证据表明
  它导致此次机器人位姿跳变。

## 2026-08-13 - 装配体碰撞生成诊断脚本与卡顿根因定位

### 本次任务目标

- 为 `My project21.5` 的 V-HACD 碰撞生成增加一次性诊断工具。
- 定位整体模型和装配体模型在切割后都可能把机器人推飞、装配体还会明显变卡的原因。
- 本轮以诊断和隔离测试为主，保留现有默认碰撞生成行为，不直接决定最终物理方案。

### 读取的关键文件和证据

- `AGENTS.md`、`.codex/WORKLOG.md`、`.codex/PROJECT_CONTEXT.md`
- `Assets/AutoColliderGen_Final.cs`、`Assets/MissionController.cs`、`Assets/RobotData.cs`
- `ModelImport.cs`、`SceneEdit.cs`、`Simulation.cs`、`ColliderManager.cs`
- 本地 MuJoCo Unity插件的 `MjComponent.cs`、`MjScene.cs`、`MjMeshShape.cs`
- Unity `Editor.log`

### 修改的文件

- `Assets/ColliderGenerationDiagnostic.cs`（新增）及其 `.meta`
- `Assets/AutoColliderGen_Final.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动及原因

- 生成器默认自动给场景模型添加 `ColliderGenerationDiagnostic`。
- 每次生成统计有效源 Mesh数、理论凸包上限、实际凸包/顶点/三角面数、每个零件
  的凸包数和耗时、原有/最终 MeshCollider数、最终 MjGeom数及 MjScene重建次数。
- 诊断网格默认使用多种半透明颜色；与机器人 Collider包围盒相交的凸包标红。
- 生成结束后只检查一次 PhysX重叠，尽量用 `Physics.ComputePenetration` 输出凸包、
  机器人碰撞体、分离方向和深度；详细日志限制前20条，避免诊断自身刷屏。
- 自动记录生成前后机器人位移/转角，超过 `0.01 m / 1°` 时提示状态突变。
- 增加 `createUnityPhysicsColliders`、`createMujocoGeoms` 隔离开关，可做仅 PhysX、
  仅 MuJoCo和仅显示测试；两项默认都开，保持旧行为。
- 将写死的 `doVHACD = true` 改为 `forceVHACDForAllMeshes`；默认仍开，关闭后才真正
  按 `hollowParts` 区分 V-HACD和快速实心模式。
- V-HACD输出在交给 `MjMeshShape` 前检查并补算法线，避免 Scene Gizmo持续报缺法线错误。
- `ShouldSkip` 会检查整个父层级是否位于 `_MjRoot` 下，避免仅 PhysX模式的可视 Mesh
  在下一次生成时被再次分解。
- 移除了在空根节点上调用且实际不会添加任何碰撞体的
  `ModelTool.AddMeshCollidersToModel(root, true)`。

### 当前定位结论

- 旧代码无条件让所有 Mesh执行 V-HACD；`hullCount=32` 是每个 Mesh最多32个，不是
  整个装配体最多32个，零件数增加会使凸包和组件数成倍增长。
- 模型导入时已有原始 `MeshCollider`；分解后又添加凸包 `MeshCollider` 并同时创建
  `MjGeom`，存在原始整网格、PhysX凸包和 MuJoCo凸包多重碰撞表示。
- MuJoCo插件在运行中新增 `MjComponent` 会请求重建整个 MjScene；生成器每个零件后
  `await` 让出一帧，装配体可能触发多次整场景重建。插件只缓存恢复关节 qpos/qvel，
  不完整恢复 act/ctrl，是卡顿和机器人状态突变的重要嫌疑。
- 生成器每10个源 Mesh同步执行 `GC.Collect/WaitForPendingFinalizers`，会周期性停顿。
- 当前 `Editor.log` 统计到124次缺少 positions/normals 的 Gizmo错误，确认控制台刷屏
  也是编辑器变卡的实际原因；新生成网格已补法线。

### 验证情况

- 临时将新脚本加入 Unity自动生成的 `Assembly-CSharp.csproj` 后执行 `dotnet build`：
  编译成功，0错误；仅工程既有18条警告。随后撤销了对自动生成 csproj的临时修改。
- 对本轮脚本执行的 `git diff --check` 通过；全仓检查仍会报告用户原有场景/窗口脚本
  改动中的行尾空格，本轮未改动或格式化那些文件。
- 未自动操作用户当前 Unity场景，实际凸包数、重叠对象和重建次数需下一次测试确认。
- 没有修改场景 YAML、模型文件、数据库或真实设备控制逻辑。

### Unity手动检查与下一步

- 进入 `RunScene` 后先 Clear Console，再用当前装配体生成；搜索 `[碰撞诊断]`，记录
  生成统计、红色凸包、重叠明细、机器人位移和 MjScene重建次数。
- 清理生成物后依次测试：仅 PhysX（true/false）、仅 MuJoCo（false/true）、仅显示
  （false/false）。
- 若红色凸包覆盖机器人，优先检查模型坐标和切割结果；若仅 MuJoCo会飞且重建次数
  大于0，下一步应批量生成后只重建一次并完整保存 qpos/qvel/act/ctrl；若仅 PhysX
  会飞，则应去掉原始与凸包 MeshCollider的重复表示。

## 2026-07-26 - 视觉服务自动切换独立 Python 环境

### 本次任务目标

- 配合正式工控机的 Python 3.11 独立视觉环境，使现有 Unity 构建继续通过
  `/usr/bin/python3` 启动脚本时，也能安全切换到 GPU视觉环境。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `ExternalCode/realsense_image_server.py`
- `Assets/VisionImageReceiver.cs`
- `Assets/Editor/ExternalRuntimeBuildPostprocessor.cs`
- `TEST/AGENTS.md` 及 TEST 上下文

### 修改的文件

- `ExternalCode/realsense_image_server.py`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`
- 同时在顶层 `TEST` 增加正式工控机安装验证 TXT

### 具体改动及原因

- 脚本在导入 OpenCV/RealSense 前查找独立解释器：
  - 优先使用 `VISION_PYTHON_EXECUTABLE`。
  - 默认根据软件目录定位 `/home/a/software/vision_env/bin/python`。
- 切换前用独立解释器检查 OpenCV、NumPy、RealSense、PyTorch、
  Ultralytics和 CUDA；全部通过才使用 `os.execve()` 重启自身。
- 环境不存在、依赖不完整或 CUDA不可用时不切换，继续使用现有系统 Python，
  保留普通实时图降级能力。
- 这样无需让 V26拧紧程序共用视觉依赖，也无需修改 `/usr/bin/python3`。

### 当前状态与验证

- 代码修改完成，`python3 -m py_compile` 语法检查通过，
  `git diff --check` 未发现空白错误。
- 未连接或控制机械臂、电批和相机；独立解释器切换、CUDA和模型加载仍需在正式
  工控机按 TXT 验证。
- 正式工控机必须将新版脚本复制到现有软件的 `ExternalCode`，或重新打包软件。

### 下一步和 Unity 检查

- 先完成独立环境依赖/GPU验证，再单独启动视觉服务验证两个模型。
- 最后在真实运行 UI 点击“开启视觉”，确认 `preview_mode=processed`、
  推理计数增长、双击放大和关闭相机均正常。
- 同时确认启动拧紧程序后力矩曲线未受独立视觉环境影响。

## 2026-07-25 - 正式工控机视觉原图降级根因确认

### 工控机环境补充

- 系统 Python：`/usr/bin/python3` 为 Python `3.8.10`。
- 显卡：检测到 NVIDIA PCI 设备 `2b87`，具体型号和驱动/CUDA 能力仍需通过
  `nvidia-smi` 确认。
- 软件所在分区：总容量约 `1.9T`，可用约 `1.7T`，不存在磁盘空间不足问题。
- 后续应优先使用独立视觉 Python 环境；不要向拧紧程序共用的系统 Python
  直接安装或升级整套视觉依赖。

### 状态证据和结论

- 用户提供 `http://127.0.0.1:8080/status`：
  - `ok=true`、`preview_ready=true`。
  - D435 RGB-D启动正常，USB为 `3.2`，深度可用，普通帧持续增长。
  - 两个模型路径均正确指向构建目录的 `ExternalCode/models`。
  - `inference_count=0`，说明尚未进入任何一次推理。
  - `vision.model_error` 和 `last_error` 明确为
    `No module named 'ultralytics'`。
- 根因已确定为 Unity实际调用的 `/usr/bin/python3` 未安装 Ultralytics，不是
  相机、USB、权重路径、HTTP或Unity显示问题。

### 建议和后续

- 不建议直接把最新版 Ultralytics/Torch安装进共享的系统/用户 site-packages：
  该机的 `/usr/bin/python3` 同时运行 V26拧紧曲线，直接安装可能再次升级
  NumPy/OpenCV并破坏系统 Matplotlib兼容性。
- 推荐建立视觉专用虚拟环境，并让视觉脚本自动切换到该解释器；V26继续使用原来的
  `/usr/bin/python3`。
- 安装前先采集 `/usr/bin/python3 --version`、CPU/GPU信息和磁盘空间，再确定
  CPU版或CUDA版 Torch及兼容版本。
- 本轮只确认根因和安装边界，没有安装软件、修改依赖或控制设备。

## 2026-07-25 - 视觉模型已复制但仍原图降级的排查方案

### 本次任务目标和现象

- 用户已将 `best.pt`、`sam2_b.pt` 放入构建软件的
  `ExternalCode/models`，但 Unity日志仍显示 `raw_fallback`。
- 截图中普通 `1280×720` 实时图正常，说明相机、8080 HTTP服务、Unity拉流和
  降级机制均正常；故障范围仅在模型加载或视觉推理。

### 排查结论和顺序

- 第一证据来源是保持“开启视觉”时访问
  `http://127.0.0.1:8080/status`：
  - `vision.state=raw_fallback`
  - `vision.model_error` 记录模型文件、Ultralytics/Torch或权重加载错误。
  - `vision.last_error` 记录运行期 YOLO/SAM处理错误。
- 若是依赖错误，必须用 Unity实际调用的 `/usr/bin/python3` 检查
  `torch`、`ultralytics` 版本和加载位置，不能只检查另一个虚拟环境或 `pip`。
- 若依赖导入正常，再在软件根目录单独加载两个权重，区分 YOLO权重、SAM权重或
  Ultralytics版本接口不兼容。
- 若权重能加载但服务仍降级，应以 `/status` 的 `vision.last_error` 为准检查
  推理调用；连续3次异常后服务会按设计熔断回原图。
- 本轮只提供只读诊断步骤，没有安装依赖、修改代码或控制机械臂。

### 手动检查

- 保持“关闭视觉”按钮可见（表示服务正在运行）时获取 `/status` 完整 JSON并回传。
- 同时可检查两个 `.pt` 的文件大小，排除零字节、不完整复制或错文件。
- Unity Inspector本轮无需检查。

## 2026-07-25 - V26实时曲线 JPEG/PNG 正式兼容修复

### 本次任务目标

- 将此前在正式工控机手动完成的 PNG修改正式写回工程，确保以后重新打包不再手动
  修改 V26 Python文件。

### 修改内容

- 修改 `ExternalCode/servo_tcp_client_fault_control_v26_28Nm_abnormal_stop_only.py`：
  - 优先使用 `print_jpg`，其次使用 `print_jpeg`。
  - 有 JPEG接口但不接受 `pil_kwargs` 时使用兼容调用。
  - 两个 JPEG接口都不存在时自动使用 `print_png`。
  - HTTP响应使用实际 `image/jpeg` 或 `image/png`，不再固定声明 JPEG。
  - `/status` 新增 `content_type`。
- 曲线 URL、Unity C#、最终 CSV/PNG保存、力矩算法、电批命令和安全逻辑均未改变。

### 验证情况

- Python语法编译通过。
- 模拟 Canvas的 JPEG和仅 PNG两条分支均通过。
- 使用 `127.0.0.1:1` 假电批地址安全启动嵌入模式，曲线服务返回
  `ok=true`、`render_count>0`、`last_error=""`；开发机选择
  `content_type=image/jpeg`。
- 测试没有发送正转或反转命令，结束时正常关闭。

### 当前状态和手动检查

- 工程源文件已修复，后续打包会自动带上，不需要再手改工控机。
- 正式工控机更新脚本后，应检查 `/status` 为 `ok=true`、
  `content_type=image/png`、`last_error=""`，并确认曲线正常显示。
- 本轮无需 Inspector检查，没有连接或驱动真实电批。

## 2026-07-25 - 视觉程序使用两个模型的职责说明

- 本轮目标：解释 `best.pt` 和 `sam2_b.pt` 为什么同时存在，未修改代码。
- 检查了 `measure copy.py` 的模型加载及处理链路：
  - `best.pt` 是视觉同学训练的 YOLO检测模型，负责识别目标并给出矩形框。
  - `sam2_b.pt` 是 SAM分割模型，以 YOLO框为提示获得精确像素轮廓。
  - 程序随后从轮廓计算最小外接旋转矩形、中心和角度，再结合 D435I深度计算 XYZ。
- 当前忠实复现原算法需要两个模型；若只保留 YOLO，可直接使用检测框中心，速度更快
  但中心/角度精度通常下降。长期可训练一个 YOLO分割模型，直接输出掩膜并移除 SAM。
- 本轮无需 Unity Editor手动检查；下一步由用户确认优先保持原算法，还是先采用单
  YOLO轻量方案。

## 2026-07-25 - 视觉处理失败自动返回普通实时图

### 本次任务目标

- 开始实施视觉程序第一阶段集成。
- 保证 YOLO/SAM 模型缺失、依赖缺失、模型加载失败或推理异常时，Unity
  “现场视频”仍能显示普通 RealSense 实时图像，不出现黑屏。

### 读取和检查的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `ExternalCode/measure copy.py`
- `ExternalCode/realsense_image_server.py`
- `Assets/VisionImageReceiver.cs`
- `Assets/Editor/ExternalRuntimeBuildPostprocessor.cs`
- `ExternalCode/point_move_demo.py`

### 修改的文件和内容

- `ExternalCode/realsense_image_server.py`
  - 改为单一常驻 RGB-D 相机服务；独立采集线程持续保留普通彩色 JPEG。
  - 优先启动对齐的彩色/深度流；RGB-D配置失败时重试彩色流。
  - 后台异步加载 `ExternalCode/models/best.pt` 和 `sam2_b.pt`。
  - 模型缺失、依赖/加载失败时进入 `raw_fallback`，继续返回普通实时图。
  - 模型就绪后执行 YOLO、SAM、轮廓/旋转矩形/中心点绘制和相机 XYZ 计算。
  - 连续3次处理异常后自动熔断回原图。
  - 增加 `X-Vision-Mode` 响应头、详细 `/status` 和结构化 `/result`。
- `Assets/VisionImageReceiver.cs`
  - 按钮文字改为“开启视觉/关闭视觉”，保留原 public 方法和场景绑定。
  - 仅在模式变化时记录“显示处理图”或“自动显示普通实时图”，避免刷屏。
- `Assets/Editor/ExternalRuntimeBuildPostprocessor.cs`
  - Linux构建后可选复制 `ExternalCode/models` 下的 `.pt` 文件。
  - 模型缺失只警告，不阻止打包；软件仍可使用原图模式。
- `ExternalCode/models/README.txt`
  - 记录默认模型文件名和环境变量覆盖方式。

### 为什么这样改

- RealSense必须保持唯一所有者，不能由原视频服务和视觉原型各打开一次。
- 模型加载和推理比采集更容易受权重、依赖和算力影响，算法异常不能同时破坏现场
  观察能力。
- Unity仍请求 `127.0.0.1:8080/latest.jpg`，现有小窗、双击放大、启停和
  Texture生命周期无需重写。

### 验证情况

- Python语法编译通过。
- 无模型降级测试通过：状态进入 `raw_fallback`，不会在模块导入时强制加载
  Ultralytics。
- 原图选择测试通过：视觉未就绪时返回普通 JPEG和 `raw_fallback`。
- `Assembly-CSharp-Editor.csproj` 编译通过，0错误；仅有工程既有警告。
- 开发机当前没有连接 RealSense；真机启动测试只能确认“无设备”，无法在本机
  验证实际 RGB-D 帧与模型推理。

### 当前状态、遗留问题和手动检查

- 第一阶段“算法失败仍有原图”代码已经完成。
- 工程当前没有两个 `.pt`，所以点击“开启视觉”应显示普通实时图并提示原图降级，
  这是预期行为。
- 下一步需将正确权重放到：
  - `ExternalCode/models/best.pt`
  - `ExternalCode/models/sam2_b.pt`
- 还需在装有模型及 Torch/Ultralytics 的电脑上验证当前 Ultralytics版本的
  SAM调用、推理帧率、标注布局和 `/result` 数值。
- Unity Editor手动检查：
  - 按钮显示“开启视觉/关闭视觉”。
  - 无模型时视频仍正常且只提示一次降级。
  - 双击小图仍能放大。
  - `/status` 显示 `preview_mode=raw_fallback` 和明确的模型错误。
- 本阶段没有接入或执行 `point_move_demo.py`，没有向 CR10AF 下发命令。

## 2026-07-25 - 视觉处理程序替换现场视频的集成方案分析

### 本次任务目标

- 在视觉机械臂运动逻辑尚未完成前，规划如何先把视觉检测/分割程序集成到 Unity。
- 判断视觉程序是否应始终打开相机，以及是否可以用处理后的图像直接替换现有
  “现场视频”区域。

### 读取和检查的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `ExternalCode/measure copy.py`
- `ExternalCode/realsense_image_server.py`
- `ExternalCode/point_move_demo.py`
- `Assets/VisionImageReceiver.cs`
- `Assets/Editor/ExternalRuntimeBuildPostprocessor.cs`

### 当前程序行为与结论

- `measure copy.py` 在进程启动时立即：
  - 加载 YOLO 和 SAM 模型。
  - 独占启动 D435I 彩色和深度 `1280×720@30 FPS`。
  - 在无限循环中逐帧取同步 RGB-D。
  - 每帧执行 YOLO；每个检测框再执行一次 SAM。
  - 在 `result_img` 上绘制分割轮廓、旋转矩形、中心点和相机坐标 XYZ。
  - 同时打开“Center Position”和“Depth”两个 OpenCV 窗口。
  - 直到按 `q` 或程序退出才停止并释放相机。
- 因此当前原型确实是“进程存活期间持续开相机并持续推理”，但不建议从软件登录
  到退出无条件一直运行；更合理的是“开启视觉/自动任务开始”时启动，任务结束、
  切回仿真或用户关闭时释放。
- 可以而且推荐用 `result_img` 直接替换现有“现场视频”里的原始彩色图：
  - 保留现有 UI 位置、RawImage、双击放大和 Unity 拉流逻辑。
  - 将现有 `realsense_image_server.py` 与视觉原型合并成唯一视觉服务。
  - 继续由 `127.0.0.1:8080/latest.jpg` 返回最新处理结果图。
- 不能让旧相机服务与 `measure copy.py` 同时运行；两者都会创建独立
  RealSense pipeline 并抢占同一台 D435I。

### 推荐运行结构

- 相机采集和视觉推理解耦：
  - 单一采集线程持续取得对齐后的 RGB-D。
  - 推理线程按受控频率处理最新帧，避免 HTTP 每次请求都触发一次 YOLO/SAM。
  - HTTP `/latest.jpg` 只返回最新 `result_img`，Unity仍可按现有方式刷新。
- 第一阶段可以在“开启视觉”后持续推理并显示标注图；考虑 YOLO+SAM算力，
  实际处理帧率应以工控机实测为准，不要求达到相机 30 FPS。
- 为后续全自动流程预留：
  - `/status`：相机、模型、推理帧率、最近错误。
  - `/result`：最新 XYZ、像素中心、矩形角度、置信度和时间戳。
  - `/measure`：机械臂确认静止后触发一次或一组稳定测量。
  - `/save`：替代键盘 `s`，由 Unity 控制保存。
- 相机可在完整真实任务阶段保持打开，但“相机在线”不等于“测量结果可用于运动”；
  机械臂运动时只预览，只有反馈确认静止后才采纳新的视觉测量。
- 保存内容继续保留原程序的彩色图、16位深度图、结果图和中心坐标文本，但保存根目录
  改为软件目录下的相对路径，不能继续使用 Windows `F:\...`。

### 当前阻塞和下一步

- 本轮只完成架构分析，没有修改用户提供的视觉原型、Unity 或场景。
- 当前还缺：
  - YOLO `best.pt` 和 SAM `sam2_b.pt` 的确定位置。
  - Linux工控机上的 Torch/Ultralytics运行环境和实际推理性能。
  - 模型路径、保存路径改为相对/可配置。
  - HTTP状态、图像和测量结果接口。
  - 构建后处理复制 `.pt` 模型文件。
- `point_move_demo.py` 是新出现的未跟踪 Dobot直连运动示例，当前会独立连接
  29999/30004并执行示例点位，不应在本阶段随视觉服务启动，也不应绕过 Unity
  的 CR10AF 单一控制权方案。
- 下一步建议先把视觉原型改造成“不连接机械臂的本地视觉服务”，先验收
  “开启视觉→显示处理图→读取结果→保存→关闭并释放相机”，再接自动流程。

## 2026-07-25 - Unity“开始拧紧”首次点击无动作说明

### 本次任务目标

- 分析正式工控机中 V26 已启动、实时曲线已恢复，但点击 Unity
  “开始拧紧”后电批没有动作，而单独运行 Python 程序时按钮可直接动作的问题。

### 读取和检查的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/ServoTighteningController.cs`
- 用户提供的 Unity 运行截图和日志

### 诊断结论

- 截图已显示 `First live torque curve received: 960x540`，说明前述 PNG
  兼容修改有效，实时曲线链路已经恢复。
- 日志 `Motion confirmation required: forward` 表明 Unity 已收到第一次
  “开始拧紧”点击，但按既有真机安全设计只进入待确认状态，没有下发 `forward`。
- 第一次点击后按钮文字会临时变为“再次确认”；必须在 3 秒内再次点击同一个按钮，
  第二次点击才会临时解锁真实电批运动并发送命令。
- 单独运行 Python 图形程序时没有 Unity 这一层二次确认，所以单击就会动作，两种
  表现符合当前代码设计。
- `UpdateButtonState()` 只有在 `ProgramReady && ToolConnected` 时才允许点击
  “开始拧紧”。截图中首次点击已经进入确认逻辑，因此当前不是曲线格式修改造成的，
  也不是按钮事件失效。

### 当前状态、后续问题和手动检查

- 本轮仅说明现有安全交互，没有修改 Unity、Python 或场景。
- 在确保人员、工件和急停条件安全后，按“开始拧紧”一次，并在按钮显示
  “再次确认”的 3 秒内再按一次。
- 若第二次点击后仍不动作，应保留第二次点击之后的新日志，检查是否出现
  `forward_queued`、电批连接中断或设备无回传；不要在未确认现场安全时连续点击。
- 不建议为方便测试直接删除真机二次确认。后续自动流程应通过明确的流程状态、
  电批连接状态和运动安全开关解锁，而不是模拟人工双击。

## 2026-07-25 - 正式工控机力矩曲线 HTTP 503 初步诊断

### 本次任务目标

- 分析另一台正式工控机点击“启动程序”后，拧紧程序保持运行但右下角实时力矩
  曲线黑屏，并持续出现 `HTTP/1.1 503 Service Unavailable` 的原因。

### 读取和检查的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/ServoTighteningController.cs`
- `ExternalCode/servo_tcp_client_fault_control_v26_28Nm_abnormal_stop_only.py`
- 用户提供的正式工控机运行截图和 Unity 日志

### 诊断结论

- 此次现象与实验工控机先前的 NumPy/Matplotlib 导入失败不同：
  - Unity 已显示 `V26 bridge is ready at 127.0.0.1:9100`。
  - “启动程序”按钮已切换为“关闭程序”。
  - 因此 Python 主进程、9100 控制桥和 Unity 到本机的控制通信均已启动，
    不是整个 Python 程序提前退出。
- Unity 随后请求 `http://127.0.0.1:9101/curve.jpg`，收到的是 Python
  曲线服务主动返回的 HTTP 503。
- 按当前 Python 实现，只有 `latest_curve_jpeg is None` 时才会返回该 503；
  这说明 9101 HTTP 服务已经在线，但后台 `curve_render_worker` 尚未成功生成
  第一张 JPEG。
- 该线程会把具体绘图异常写入
  `http://127.0.0.1:9101/status` 的 `last_error`。在读取正式工控机的
  `last_error` 前，不能准确判定是 Pillow/JPEG、Matplotlib API、中文字体文件
  还是其他渲染环境问题。
- 端口被占用或普通网络不通的可能性较低：如果 9101 没有监听，Unity 通常会得到
  连接失败，而不是由当前曲线服务返回的 HTTP 503。
- 电批尚未连接也不是空闲曲线无法显示的原因；设计上即使没有电批数据，后台也应
  生成带坐标轴的空闲曲线。
- 正式工控机随后通过 `/status` 返回了准确异常：
  `'FigureCanvasAgg' object has no attribute 'print_jpg'`。
- 因此最终根因已确定：该机加载的 Matplotlib Agg 后端没有项目脚本调用的
  `print_jpg()` 接口。曲线线程在第一次 JPEG 编码时异常，导致
  `render_count` 始终为 `0`、`latest_curve_jpeg` 始终为空并持续返回 503。
- 正式工控机进一步确认使用 Ubuntu 系统包 Matplotlib `3.1.2`，并且
  `print_jpg=False`、`print_jpeg=False`。因此不能只更换 JPEG 方法名。
- 更适合多台工控机部署的修复方向，是在脚本中优先使用 JPEG 接口；当两个 JPEG
  接口都不存在时退回 Agg 一直支持的 PNG 输出，同时由 HTTP 响应返回正确的
  `image/png` 类型。Unity 的 `DownloadHandlerTexture` 可继续读取该纹理，
  无需更改力矩数据、控制协议或最终 CSV/PNG 保存逻辑。

### 当前状态、下一步和手动检查

- 本轮只做诊断，没有修改 Unity、Python业务代码、场景或设备参数。
- 已完成 `/status` 取证，无需继续检查网络和端口。
- 下一步采用 JPEG/PNG 自动回退的代码级兼容修复，重新打包或只替换构建目录中的
  V26 Python 文件；重启后验证 `/status` 的 `ok=true`、
  `render_count>0`，且 Unity 曲线区域出现空闲坐标图。
- Unity Editor 本轮无需检查 Inspector；这是目标工控机 Python 曲线渲染阶段的
  运行时诊断。

## 2026-07-25 - CR10AF 视觉引导集成与控制权架构分析

### 本次任务目标

- 检查视觉同学放入 `ExternalCode` 的程序。
- 分析“仿真规划→粗定位→视觉引导→拧紧”流程中，越疆 CR10AF 应持续由
  Unity 连接，还是在视觉阶段断开并把连接交给 Python。

### 读取和检查的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `ExternalCode/measure copy.py`
- `ExternalCode/realsense_image_server.py`
- `Assets/DobotController.cs`
- `Assets/ConnectCommander.cs`
- `Assets/RealRobotFollower.cs`
- `Assets/MissionController.cs`
- `Assets/ArmController.cs`
- `Assets/VisionImageReceiver.cs`
- `Assets/Editor/ExternalRuntimeBuildPostprocessor.cs`
- `RunScene.unity` 中的 CR10AF IP、端口和按钮绑定
- 越疆 CRAF/CRA 产品资料及 TCP/IP 二次开发接口 V4.6.0

### 代码检查结论

- 新文件 `ExternalCode/measure copy.py` 当前不包含任何 Socket、机械臂 IP、
  端口或运动指令，不会与 Unity 抢占 CR10AF 控制连接。
- 该脚本当前功能是：
  - 独占打开 D435I 彩色流和深度流，均为 `1280×720@30 FPS`。
  - 使用 YOLO 检测和 SAM 分割。
  - 用目标轮廓最小外接矩形中心及 11×11 深度中值计算相机坐标
    `X/Y/Z`，单位毫米。
  - 通过 OpenCV 独立窗口显示，并按 `s` 保存 PNG/TXT。
- 当前尚不能直接打包或由 Unity 调用：
  - YOLO 权重路径硬编码为 Windows `F:\...best.pt`。
  - 保存目录硬编码为 Windows `F:\...center_result`。
  - `sam2_b.pt`、YOLO `best.pt` 均未放入工程。
  - 开发机当前未安装 `ultralytics` 和 `torch`。
  - 构建后处理只复制 `ExternalCode/*.py`，不会复制 `.pt` 权重。
  - 脚本没有启动/停止/状态/测量结果 API，只有键盘和终端输出。
  - 它会再次独占 RealSense pipeline，不能与现有
    `realsense_image_server.py` 同时打开同一台相机。
  - 当前结果只有相机坐标 XYZ，没有完成相机到 CR10AF 基坐标的手眼标定变换，
    也没有提供拧紧所需的可靠 6D 姿态、结果稳定性、置信度和时间戳。

### CR10AF 当前连接链路

- RunScene 中 CR10AF 地址为 `192.168.192.19`。
- `DobotController` 使用：
  - `29999`：Dashboard 控制和命令应答。
  - `30005`：每 200ms、1440 字节的机械臂反馈。
- Unity 连接后发送 `RequestControl()`，然后通过同一控制器执行
  `EnableRobot()`、`SpeedFactor()` 和 `MovJ(...)`。
- `ConnectCommander` 将仿真规划结果转换为六关节角并调用
  `DobotController.MoveJoints()`。
- 当前机械臂“完成”主要依赖估算等待时间；虽然 Unity 已接收实际关节和 RobotMode，
  但尚未在 `SendArmRoutine` 中用反馈闭环确认到位。这一点必须在触发视觉测量前补齐。

### 推荐控制权架构

- 推荐 Unity 在进入真实运行后，持续保持 CR10AF 的 29999 控制连接和
  30005 反馈连接，作为整条自动流程的唯一机械臂运动控制者。
- 视觉 Python 进程只作为计算服务：
  - 从唯一的 RealSense 相机服务取得同步 RGB-D。
  - 返回相机坐标下的目标位置/姿态、置信度和时间戳。
  - 不直接连接 CR10AF，不直接发运动命令。
- Unity 用状态机串联：
  `粗定位→反馈确认静止/到位→视觉测量→坐标变换与安全检查→精定位→反馈确认→拧紧`。
- “持续连接”不代表持续发命令；视觉和拧紧阶段可保持 TCP 在线但禁止机械臂运动。
- 不推荐粗定位后断开 Unity、让视觉程序接管，再切回 Unity：
  - 增加控制权交接竞态、重连失败、反馈中断和状态过期。
  - 越疆 V4 的 `RequestControl()` 只有在未上电或下使能状态才允许切换到 TCP 模式，
    反复交接可能迫使机器人下使能。
  - Unity 的停止、状态显示和后续全自动恢复会失去统一入口。
- 如果未来需要高频连续视觉伺服，应增加一个始终独占 CR10AF 的“机器人网关”进程，
  Unity 和视觉都只向网关提交经过仲裁的请求；仍然不让两个进程轮流直连机器人。

### 当前状态、后续问题和手动检查

- 本轮只完成只读分析，没有修改视觉、Unity、场景或真实设备配置。
- 新视觉文件保持用户原样，仍为 Git 未跟踪文件。
- 下一步建议先把视觉脚本改造成可独立测试的本地服务，统一相机所有权和模型相对路径，
  暂时只返回测量结果，不接机械臂。
- 随后补齐：
  - 确认相机是眼在手上还是固定安装。
  - 手眼标定矩阵、工具坐标系和坐标单位。
  - 粗定位真实反馈闭环。
  - 视觉结果稳定性和最大修正范围。
  - CR10AF 真机 TCP 模式、固件/控制器版本和各命令返回码验证。
- Unity Editor 暂时无需绑定新组件；后续实现时先在真实运行 UI 添加视觉服务状态，
  再做不下发运动的“只测量”联调。

## 2026-07-25 - 工控机力矩曲线程序提前退出诊断

### 本次任务目标

- 分析 v1.6 打包程序在开发电脑运行正常、复制到工控机后力矩曲线失效的问题。

### 读取和检查的关键内容

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/ServoTighteningController.cs`
- `ExternalCode/servo_tcp_client_fault_control_v26_28Nm_abnormal_stop_only.py`
- `DEPLOYMENT.md`
- 用户提供的工控机终端报错和 Unity 运行日志
- 开发电脑当前 Python 模块版本
- NumPy 官方兼容性说明及 PyPI 上 `opencv-python 5.0.0.93` 的依赖元数据

### 诊断结论

- 不是 Unity 曲线 RawImage、HTTP 拉流或 UI 自适应先发生故障，而是 V26
  Python 进程在启动阶段就已退出。
- Unity 日志“拧紧程序启动后提前退出，退出码: 1”与控制器的进程存活检测一致；
  Python 进程退出后，`127.0.0.1:9100` 控制服务和
  `127.0.0.1:9101/curve.jpg` 曲线服务都不会启动。
- 工控机当前从用户目录加载 `NumPy 2.2.6`，但从
  `/usr/lib/python3/dist-packages` 加载由 NumPy 1.x ABI 编译的系统
  Matplotlib。脚本在第 47 行导入 Matplotlib 时触发二进制 ABI
  不兼容并退出。
- 冲突来源是工控机安装了 `opencv-python 5.0.0.93`；该版本在
  Python 3.9 及以上声明需要 `NumPy >= 2`，因此直接安装最新 OpenCV
  会把 NumPy 升到 2.x。
- 开发电脑可用组合为：
  - Python 3.8.10
  - NumPy 1.24.4
  - Matplotlib 3.7.5
  - OpenCV 4.10.0.84
- 力矩脚本本身不导入 OpenCV；OpenCV 只供 RealSense 图像服务使用，
  但两个程序当前共用 `/usr/bin/python3`，所以相机依赖升级破坏了力矩绘图环境。

### 当前状态、建议和后续

- 本轮只完成诊断，没有修改 Unity、Python 业务代码，也没有在工控机卸载或安装模块。
- 短期修复不应只降级 NumPy；还需要把 OpenCV 从 5.0 降到支持 NumPy 1.x
  的版本，并一次性验证 `numpy`、`matplotlib`、`cv2`、`pyrealsense2`
  四个导入。
- 长期推荐给外部 Python 程序建立独立、固定版本的运行环境，并让 Unity
  明确使用该环境的 Python，避免目标电脑的系统包和用户级 pip 包混用。
- 下次继续位置：先在工控机采集 `python3 -m pip show` 和四模块导入结果，
  再按确认后的固定版本方案处理环境，随后测试 V26 的 9100/9101 服务及相机 8080 服务。
- Unity Editor 手动检查：本轮无需检查 Inspector；环境修复后应在真实运行页面验证
  “启动程序”、空闲曲线、开始拧紧、最终 CSV/PNG 保存和现场视频。

## 2026-07-24 - Ubuntu 1850×1015 自适应窗口

### 本次任务目标

- 解决 1920×1080 Ubuntu 桌面无法完整容纳 1920×1080 窗口内容区的问题。
- 保留按 1920×1080 设计的正式界面，同时避免右侧曲线、视频区域和底部按钮发生重叠。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `ProjectSettings/ProjectSettings.asset`
- `ProjectSettings/EditorBuildSettings.asset`
- `Assets/SimulationPlatform/Scripts/Tool/SceneWindowSetting.cs`
- LoginScene、Main、RunScene、MainScene 中的窗口配置和 Canvas Scaler

### 修改的文件和内容

- `ProjectSettings/ProjectSettings.asset`
  - Player 默认窗口恢复为 `1850×1015`。
- `Assets/SimulationPlatform/Scripts/Tool/SceneWindowSetting.cs`
  - 新组件默认窗口尺寸改为 `1850×1015`。
- Build Settings 中四个正式场景的 `SceneWindowSetting`
  - LoginScene、Main、RunScene、MainScene 均统一为 `1850×1015`。
- Main、RunScene、MainScene 的正式屏幕空间 Canvas
  - `UI Scale Mode` 改为 `Scale With Screen Size`。
  - `Reference Resolution` 改为 `1920×1080`。
  - `Screen Match Mode` 改为 `Expand`。
- LoginScene 原本已经使用自适应 Canvas，因此没有改动其 Canvas Scaler。
- RunScene 中用于世界空间指示物的 `PointerCanvas` 保持原配置，未被误改。

### 为什么这样改

- 1920×1080 内容区再加上 Ubuntu 顶栏、标题栏和窗口边框，物理上无法完整放进 1920×1080 桌面。
- 只把窗口缩回 1850×1015、但继续使用 `Constant Pixel Size`，会重新造成固定像素 UI 重叠。
- 使用 1920×1080 作为设计参考并选择 `Expand`，可以将正式 UI 等比缩小到可用窗口内，同时保证设计区域完整可见。

### 验证情况

- Main、RunScene、MainScene 的场景差异均严格为 Canvas Scaler 的 3 个参数。
- LoginScene 在清理换行符差异后没有产生实际修改。
- 四个正式场景和脚本默认值均核对为 `1850×1015`。
- 完整 `Assembly-CSharp` 编译通过，没有错误；仅有工程原有警告。
- 没有执行 Player 打包，也没有连接或控制真实设备。

### 当前状态、遗留问题及手动检查

- 代码和场景配置修改已完成。
- 需要在 Unity Game 视图中使用 `1850×1015` 检查 Main、RunScene、MainScene：
  - 顶部导航、右侧状态栏和底部工具栏完整可见。
  - “实时力矩曲线”和现场视频不侵入底栏。
  - 日志、视频、拧紧程序及三个拧紧动作按钮没有重叠。
- 重新打包后，需在目标 Ubuntu 电脑上确认窗口完整放入桌面，并检查登录和场景切换后窗口尺寸保持一致。
- `ProjectSettings.asset` 仍有用户先前产生的
  `Server: ObservParam;(1)` Scripting Define Symbols，本次未改动；正式打包前建议单独确认并清理。
- 下次继续位置：先完成上述 1850×1015 编辑器和 Player 视觉验收；如仍有个别控件偏移，再只调整对应控件锚点，不改回固定 1920×1080 窗口。

## 2026-07-24 - 1920×1080 Ubuntu 窗口容纳问题评估

### 本次任务目标

- 评估固定 1920×1080 Player 在 1920×1080 Ubuntu 桌面中无法完整容纳的问题。

### 检查内容与结论

- 确认当前 Player 和四个正式场景均请求窗口内容区 `1920×1080`。
- Ubuntu 窗口模式还需要系统顶栏、应用标题栏和边框，因此 1080 像素高的内容区不可能完整放进 1080 像素高的桌面。
- LoginScene 已使用 `Scale With Screen Size`；Main、RunScene、MainScene 的正式屏幕空间 Canvas 仍为 `Constant Pixel Size`。
- 只恢复 `1850×1015` 会重新引入底部按钮和右侧曲线重叠；只使用 1920×1080 则窗口放不下。

### 推荐方案

- 保留窗口模式，将 Player 和四个正式场景恢复为适合 Ubuntu 桌面的 `1850×1015`。
- 将 Main、RunScene、MainScene 的正式屏幕空间 Canvas 改为：
  - `Scale With Screen Size`
  - Reference Resolution `1920×1080`
  - Screen Match Mode `Expand`
- 这样 UI 按 1920×1080 设计稿整体缩放到 1850×1015，避免固定像素重叠。
- 备选方案是 1920×1080 无边框全屏，但在 2560×1440 等显示器上仍需考虑 Canvas 自适应。

### 当前状态

- 本轮只完成检查和方案评估，没有再次修改窗口尺寸或 Canvas。
- 等用户确认采用“自适应窗口”还是“无边框全屏”后再实施。

## 2026-07-24 - 四个正式场景统一为 1920×1080

### 本次任务目标

- 修复 Player 被场景脚本重新改为 `1850×1015`，导致右侧曲线和底部按钮重叠的问题。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `ProjectSettings/EditorBuildSettings.asset`
- `ProjectSettings/ProjectSettings.asset`
- `Assets/SimulationPlatform/Scripts/Tool/SceneWindowSetting.cs`
- LoginScene、Main、RunScene、MainScene

### 修改的文件和内容

- `Assets/SimulationPlatform/Scripts/Tool/SceneWindowSetting.cs`
  - 新组件默认窗口尺寸改为 `1920×1080`。
- Build Settings 中四个启用场景的 `SceneWindowSetting` 序列化参数均由
  `1850×1015` 改为 `1920×1080`：
  - `LoginScene.unity`
  - `Main.unity`
  - `RunScene.unity`
  - `MainScene.unity`
- 每个场景差异均严格为两行数值修改，没有改变其他对象、组件、锚点或资源。

### 为什么这样改

- `SceneWindowSetting.Awake()` 会覆盖 Player Settings；只修改 Player 面板不足以改变最终窗口尺寸。
- 四个场景必须保持一致，否则切换场景时仍会重新缩回 1850×1015。

### 验证情况

- 四个场景逐一检查，均为 `windowWidth=1920`、`windowHeight=1080`。
- 完整 `Assembly-CSharp` 编译通过，没有新增错误；仅有项目原有警告。
- 没有执行 Player 打包，也没有连接真实设备。

### 当前状态、遗留问题及手动检查

- 固定 1920×1080 的场景配置修复已完成。
- 重新打包并运行后，Player 日志应显示
  `requesting resize 1920 x 1080`，不应再出现 1850×1015。
- 需要在真实运行界面检查右侧曲线不侵入底栏、“立即停止”不再与“重置底盘”重叠。
- `ProjectSettings.asset` 当前仍有用户未提交的
  `Server: ObservParam;(1)` Scripting Define Symbols，本次未改动；正式打包前仍建议清除。

## 2026-07-24 - Player 与 Game 视图尺寸不一致诊断

### 本次任务目标

- 查明 Game 视图设为 `1920×1080` 时正常，但 Linux Player 中右侧曲线和底部按钮发生重叠的原因。

### 读取的关键文件与证据

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `ProjectSettings/ProjectSettings.asset`
- `Assets/SimulationPlatform/Scripts/Tool/SceneWindowSetting.cs`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`
- Linux Player 日志与
  `~/.config/unity3d/DefaultCompany/飞机导管拧紧系统/prefs`

### 诊断结论

- Player Settings 当前默认值虽已改为 `1920×1080`，但 `RunScene/RunObject`
  上的 `SceneWindowSetting` 仍序列化为 `1850×1015`。
- `SceneWindowSetting.Awake()` 会调用
  `Screen.SetResolution(windowWidth, windowHeight, isFullScreen, 0)`，
  所以进入 Login、Main、RunScene 等场景后会覆盖 Player Settings。
- Player 日志多次明确记录：
  - `requesting resize 1850 x 1015`
  - `resizing window to 1850 x 1015`
- Player prefs 也已记住当前分辨率 `1850×1015`，默认分辨率才是
  `1920×1080`。
- 正式 UI 根 Canvas 使用 `Constant Pixel Size`，不会随 1850×1015 自动缩放。
- 右侧力矩区域使用固定顶部锚点和 `y=-725`，底部工具栏按钮也使用固定像素位置；
  高度减少 65 像素、宽度减少 70 像素后就会侵入底栏并互相覆盖。
- Unity Game 视图选择固定 `1920×1080` 时不会按 Player 的场景窗口方式呈现，
  因此编辑器内看起来正常。

### 当前状态

- 本次只做诊断，没有修改场景、Canvas 或窗口脚本。
- `v1.6` 已由用户提交并推送。
- 当前 `ProjectSettings.asset` 还有用户未提交修改：
  - 默认分辨率改为 `1920×1080`。
  - 意外出现 `Server: ObservParam;(1)` Scripting Define Symbols；打包前应移除。

### 推荐下一步

- 当前固定 1920×1080 版本：统一四个 Build Settings 场景的
  `SceneWindowSetting` 为 `1920×1080`，并清理旧 Player prefs。
- 后续若要支持不同显示器：再将主 Canvas 改为
  `Scale With Screen Size / 1920×1080 / Match 0.5`，并逐项校正右侧曲线和底部按钮锚点。
- 修改后至少验证 `1920×1080`、`1850×1015` 两种 Game 视图尺寸。

## 2026-07-24 - v1.6 发布与 GitHub 上传准备（进行中）

### 本次任务目标

- 对当前版本执行 Unity 软件打包前检查。
- 生成 Linux 64 位正式包。
- 将本版提交到 `release/software-v1.0` 并发布为 GitHub `v1.6`。

### 已读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `.gitignore`
- `ProjectSettings/ProjectSettings.asset`
- `ProjectSettings/EditorBuildSettings.asset`
- `Assets/VisionImageReceiver.cs`
- `Assets/ServoTighteningController.cs`
- `ExternalCode/*.py`
- 当前 Git 分支、远程、标签、状态和场景差异

### 当前修改

- 产品名从 `My project2` 改为“飞机导管拧紧系统”。
- `bundleVersion` 从 `0.1` 改为 `1.6.0`。
- 新增 `Assets/Editor/ExternalRuntimeBuildPostprocessor.cs`：
  - Linux 打包完成后自动复制 `ExternalCode/*.py`。
  - 自动复制 `Assets/微软雅黑.ttf`。
  - 缺少脚本或字体时主动令构建失败，避免生成不能运行的假完整包。
- 新增 `DEPLOYMENT.md`，记录 Linux 打包、Python/RealSense 依赖、端口、数据目录和人工验收清单。
- `.gitignore` 新增 Python 缓存、拧紧结果日志和外部程序日志排除规则。

### 审计结论

- 当前分支为 `release/software-v1.0`，远程为
  `https://github.com/siwazuixih/My-project21.git`。
- 远程当前提交和本地基线均为 `SoftWare1.5`，且已有 `v1.5` 标签；
  本次应使用新提交和 `v1.6` 标签，不能覆盖旧标签。
- Build Settings 已启用 Login、Main、RunScene、MainScene 四个场景。
- `Assets/微软雅黑 SDF.asset` 约 128 MB，超过 GitHub 普通文件上限并已被忽略；
  其他电脑从仓库打开时会使用已有 TMP 中文字体回退。
- `dipan2.fbx`、`机舱.fbx` 和 `Files/` 大型数据仍按现有规则不进入 GitHub，
  完整迁移工程时需要另行提供或后续启用 Git LFS。
- 未发现本次待提交脚本中的密码、Token 或 API Key。

### 当前阻塞和下一步

- 第一次命令行构建未开始，因为 Unity 检测到该工程正在另一个 Editor 实例中打开；
  Unity 正常拒绝多实例，没有生成半成品。
- 用户需要先在 Unity 中保存并关闭工程。
- 关闭后继续：
  1. 生成 `Builds/SoftWare1.6/AircraftTubeTighteningSystem.x86_64`。
  2. 核对外部 Python 脚本、字体和构建日志。
  3. 更新本条记录的最终结果。
  4. 提交、创建 `v1.6` 标签并推送 GitHub。

## 2026-07-24 - Unity 拧紧程序控制按钮

### 本次任务目标

- 将 V26 原程序的三个控制动作放到 Unity“启动程序”按钮旁边。
- 明确区分“启动 Python 程序”和“让真实电批开始运动”。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/ServoTighteningController.cs`
- `Assets/VisionImageReceiver.cs`
- `ExternalCode/servo_tcp_client_fault_control_v26_28Nm_abnormal_stop_only.py`
- `Assets/SimulationPlatform/Scenes/RunScene.unity` 中底部工具栏尺寸和位置

### 修改的文件

- `Assets/ServoTighteningController.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动

- 原“启动拧紧/关闭拧紧”改名为“启动程序/关闭程序”，该按钮只管理 V26 Python 后台程序。
- 在其右侧运行时创建三个紧凑按钮：
  - “开始拧紧” → `forward`
  - “反转回位” → `reverse`
  - “立即停止” → `stop`
- 三个按钮沿用日志按钮的字体和交互样式，宽度缩为 82 像素，避免与右侧原有运行控制按钮重叠。
- 只有 V26 程序就绪且处于真实运行界面时才显示可操作状态；两个运动按钮还要求电批连接成功。
- “开始拧紧”和“反转回位”保留真实设备安全门：
  - 第一次点击只进入确认状态，按钮显示“再次确认”。
  - 必须在 3 秒内再次点击同一按钮才会临时解锁并发送运动命令。
  - 命令入队后立即重新锁定，下一次运动仍需再次确认。
- “立即停止”不要求确认；点击时同时取消待确认动作并锁住后续运动。
- 切换到仿真界面时，新增按钮随原程序按钮隐藏，现有安全停止程序逻辑保持不变。
- 没有修改场景 YAML，也没有连接或驱动真实电批。

### 为什么这样改

- “启动程序”与“开始拧紧”分开后，操作含义清楚，也适合后续自动流程分别调用程序生命周期和运动指令接口。
- 对真实运动保留二次确认，同时让停止命令始终直接可用，可降低误触风险。

### 验证情况

- 使用 Unity 2022.3.62f2c1 的完整 `Assembly-CSharp` 参数编译通过。
- 没有新增 C# 错误，仅有项目原有警告。
- 静态检查确认按钮映射继续复用 `StartTighteningAsync`、`ReverseHomeAsync` 和 `StopToolAsync`，没有新建旁路协议。
- 未做真实电批动作测试。

### 当前状态、后续及手动检查

- 代码和编译验证已完成。
- 重新进入 Play Mode 和“真实运行”后，检查按钮是否依次显示为：
  - 启动程序
  - 开始拧紧
  - 反转回位
  - 立即停止
- 未启动程序时三个动作按钮应为禁用；程序和电批连接就绪后两个运动按钮启用，停止按钮在程序就绪后启用。
- 在确保设备周围安全、急停可用后，再测试二次确认和停止功能。
- 检查新增按钮与右侧原有“重置底盘”等按钮是否保持间距。

## 2026-07-24 - 去除力矩曲线区域的 LIVE 标记

### 本次任务目标

- 去掉“实时力矩曲线”右上角从视频占位图继承的 `LIVE` 标记。
- 保留“现场视频”区域原有的 `LIVE` 标记。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/ServoTighteningController.cs`
- `Assets/VisionImageReceiver.cs`
- `Assets/SimulationPlatform/Resources/Run/Camera.png`

### 修改的文件

- `Assets/ServoTighteningController.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动及原因

- 确认 `LIVE` 来自公用视频占位图 `Camera.png`，不是 Python 力矩曲线绘制内容。
- 力矩控制器绑定曲线区域后，始终显示自己的深色空白 `RawImage`；启动程序后再用实时曲线纹理替换。
- 拧紧程序关闭或异常退出时，曲线图层恢复为空白深色而不再隐藏，防止下层带 `LIVE` 的视频占位图重新露出。
- 没有修改公用 `Camera.png`，避免影响现场视频区域；没有修改 `RunScene.unity`。

### 验证情况

- 使用 Unity 2022.3.62f2c1 的完整 `Assembly-CSharp` 编译参数检查通过。
- 没有新增 C# 错误，仅有项目原有警告。
- `git diff --check` 通过。

### 当前状态、后续及手动检查

- 代码处理已完成。
- 需要重新进入 Unity Play Mode，确认力矩框在程序启动前、运行中和关闭后均不再显示 `LIVE`。
- 同时确认现场视频右上角的 `LIVE` 仍正常保留。

## 2026-07-24 - 现场视频双击放大窗口

### 本次任务目标

- 为右侧“现场视频”增加与力矩曲线一致的双击放大交互。
- 放大时继续使用现有 RealSense 采集和 Unity纹理，不增加第二路相机或网络请求。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/VisionImageReceiver.cs`
- `Assets/TorqueCurvePointerHandler.cs`
- `Assets/ServoTighteningController.cs`

### 修改的文件

- `Assets/VisionImageReceiver.cs`
- 新增 `Assets/VisionVideoPointerHandler.cs`
- 新增 `Assets/VisionVideoPointerHandler.cs.meta`
- 更新 `.codex/PROJECT_CONTEXT.md`
- 更新 `.codex/WORKLOG.md`

### 具体改动

- `RealSenseLiveImage` 开启 UI Raycast，并绑定 `VisionVideoPointerHandler`。
- 双击右侧小视频后，在根 Canvas 上运行时创建：
  - 全屏半透明遮罩 `VisionVideoPopupOverlay`
  - 居中视频面板 `VisionVideoPopupPanel`
  - 标题“现场视频（双击缩小）”
  - 右上角关闭按钮
  - 大图 `LargeVisionVideoImage`
- 弹窗根据当前根 Canvas 尺寸自适应，上限约 1120 像素宽；视频区域保持约 16:9。
- 弹窗标题优先使用项目现有“微软雅黑 SDF”，找不到时回退到视频按钮现有 TMP 字体。
- 支持以下关闭方式：
  - 双击大视频
  - 点击右上角“×”
  - 点击面板外半透明遮罩
  - 按 `Esc`
- 视频小图和弹窗大图共用 `latestTexture`：
  - 每次收到新帧时同时更新两个 RawImage引用。
  - 不新增 HTTP 请求。
  - 不重复启动相机。
  - 不复制额外 Texture2D。
- 关闭视频、切回仿真、切换场景或退出应用时，会先关闭弹窗，再销毁纹理和释放相机。
- 没有修改 `RunScene.unity` 或其他场景 YAML。

### 为什么这样改

- 复用现有纹理可以保持大小画面完全同步，并避免增加相机、JPEG下载和内存负担。
- 运行时创建弹窗不会干扰用户当前已修改的正式场景布局。

### 验证情况

- 使用完整 Linux Player `Assembly-CSharp` 参数编译通过：
  - `VisionImageReceiver.cs`
  - `VisionVideoPointerHandler.cs`
  - 同时包含力矩弹窗相关脚本，未产生类型冲突。
- 没有本次新增的 C# 错误；只存在项目原有警告和旧 Roslyn分析器警告。
- `git diff --check` 对本次视频脚本通过。
- 静态检查确认：
  - 新帧会更新弹窗纹理。
  - `StopVideo()` 会先关闭弹窗再释放纹理。
  - `ReleaseLatestTexture()` 会清空弹窗纹理引用。

### 当前是否完成

- 视频双击放大功能和编译验证已完成。
- 需要在 Unity Play Mode 中手动确认点击范围、弹窗大小和关闭交互。

### 还存在的问题

- 当前没有自动化的 Unity UI 指针点击测试。
- 放大画面的清晰度取决于当前 RealSense `1280×720` JPEG，正常情况下足以显示约 1120 像素宽的大图。

### 下一步

- 重新进入 Play Mode并开启视频。
- 双击右侧小视频，依次测试四种关闭方式。
- 确认弹窗打开期间视频持续更新，关闭视频时弹窗自动消失且相机释放。

### 需要在 Unity Editor 检查

- 单击小视频不应打开弹窗，双击应打开。
- 弹窗视频是否保持比例、没有明显拉伸。
- 双击大图、“×”、遮罩和 `Esc` 是否均能关闭。
- 曲线弹窗与视频弹窗是否互不影响。

## 2026-07-24 - 力矩曲线中文化与双击放大窗口

### 本次任务目标

- 将实时力矩曲线和最终保存 PNG 中的可见内容中文化。
- 使用项目已有微软雅黑字体，避免中文显示为方框。
- 支持双击右下角小曲线，在 Unity 内显示清晰的大图弹窗。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/ServoTighteningController.cs`
- `ExternalCode/servo_tcp_client_fault_control_v26_28Nm_abnormal_stop_only.py`
- `Assets/微软雅黑.ttf`
- `Assets/微软雅黑 SDF.asset`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`

### 修改的文件

- `ExternalCode/servo_tcp_client_fault_control_v26_28Nm_abnormal_stop_only.py`
- `Assets/ServoTighteningController.cs`
- 新增 `Assets/TorqueCurvePointerHandler.cs`
- 新增 `Assets/TorqueCurvePointerHandler.cs.meta`
- 更新 `.codex/PROJECT_CONTEXT.md`
- 更新 `.codex/WORKLOG.md`

### 具体改动

- 字体处理：
  - Python/Matplotlib 使用项目字体源文件 `Assets/微软雅黑.ttf`。
  - Unity弹窗优先查找并使用 `Assets/微软雅黑 SDF.asset`。
  - 如果运行时未找到指定 SDF，弹窗回退到现有拧紧按钮使用的 TMP 字体。
  - Unity启动 V26 时通过 `SERVO_CURVE_FONT` 传入字体绝对路径。
- 绘图中文化：
  - `Time-Torque Curve` → `时间—力矩曲线`
  - `Time (s)` → `时间（秒）`
  - `Torque` → `力矩`
  - `filtered` → `滤波力矩`
  - `raw` → `原始力矩`
  - `OK threshold` → `合格阈值`
  - `Target` → `目标力矩`
- 状态只在显示层翻译，内部协议和自动化状态码保持不变：
  - `IDLE` → `空闲`
  - `MONITOR` → `监控中`
  - `RUN_FORWARD` → `正在拧紧`
  - `OK` → `拧紧合格`
  - `NG_SLIP` → `滑牙异常`
  - `JAM/JAM_WARN` → `卡滞异常/卡滞预警`
  - `NG_DEVICE` → `设备异常`
  - `STOP` → `已停止`
  - `HOME_READY` → `回位完成`
- 中文化同时应用于：
  - Unity实时预览 JPEG。
  - V26 最终保存的高分辨率 PNG。
  - 单独运行 V26 时的 Matplotlib桌面图和三个控制按钮。
- 将实时图从 `574×324` 提升到 `960×540`，小框自动缩小，大图弹窗保持清晰。
- 双击放大：
  - `ServoTorqueCurveImage` 开启 UI Raycast。
  - 新增 `TorqueCurvePointerHandler`，使用 `PointerEventData.clickCount` 识别双击。
  - 双击右下角小图打开 Unity内部模态弹窗。
  - 弹窗尺寸根据根 Canvas 自适应，上限约 1120 像素宽，曲线区域保持约 16:9。
  - 弹窗与小图共用同一个实时 Texture2D，不增加第二路 HTTP 请求。
  - 弹窗标题为“实时力矩曲线（双击缩小）”，使用微软雅黑 SDF。
  - 支持双击大图、右上角“×”、点击遮罩或按 `Esc` 关闭。
  - 关闭拧紧程序、程序异常退出、切换场景或退出应用时自动关闭弹窗并释放纹理。
- 没有直接修改用户当前改动较多的 `RunScene.unity`。

### 为什么这样改

- SDF字体资产只能供 Unity TMP 使用，Matplotlib绘入 JPEG 必须使用原始 `.ttf`，因此两端分别复用同一微软雅黑字体族的正确资源。
- 内部状态码继续使用英文，避免中文显示改动破坏 TCP协议和后续自动流程判断。
- 大小图共享纹理可避免重复网络拉取和额外纹理内存增长。

### 验证情况

- Python源码语法编译检查通过。
- 使用完整 Linux Player `Assembly-CSharp` 参数编译通过：
  - `ServoTighteningController.cs`
  - `TorqueCurvePointerHandler.cs`
  - 仅有项目原有警告和旧 Roslyn 分析器警告。
- 对本次脚本执行 `git diff --check` 通过。
- 使用隔离配置验证中文实时曲线：
  - 电批地址 `127.0.0.1:1`
  - 控制端口 `19100`
  - 曲线端口 `19101`
  - 未连接或驱动真实电批。
- 曲线接口返回：
  - HTTP 200
  - 有效 `960×540` JPEG
  - 测试图约 37 KB
  - `/status` 为 `ok=true`
  - `last_error` 为空。
- 视觉检查确认“时间—力矩曲线”“空闲”“目标力矩”“滤波力矩”“原始力矩”“合格阈值”以及中文坐标轴均正确显示，没有缺字方框。
- 隔离 V26 测试进程已正常结束。

### 当前是否完成

- 曲线中文化、高清实时图、Unity双击弹窗和编译验证已完成。
- 需要在 Unity Play Mode 中手动确认双击手感、弹窗尺寸和遮罩效果。

### 还存在的问题

- 当前没有自动化的 Unity UI 点击测试，因此双击、Esc和各关闭方式需要在实际 Game 视图验证。
- 实时 JPEG 分辨率提高后单帧约 37 KB；本机 5 FPS 负担较低，但仍需观察长期运行时CPU占用。

### 下一步

- 重新进入 Play Mode，启动拧紧程序。
- 双击右下角曲线，检查大图窗口和微软雅黑 SDF 标题。
- 分别测试双击大图、右上角“×”、遮罩和 `Esc` 关闭。
- 确认真实拧紧结束后保存 PNG 也已中文化。

### 需要在 Unity Editor 检查

- 小图文字是否清晰且全部中文。
- 双击小图是否只打开一个弹窗。
- 大图是否保持比例且没有拉伸。
- 弹窗打开期间曲线是否继续实时更新。
- 关闭拧紧程序时弹窗是否自动关闭。

## 2026-07-24 - V26 实时力矩曲线显示到正式 UI

### 本次任务目标

- 将 V26 实时绘制的时间—力矩曲线显示到用户在 `RunScene` 中复制的新区域。
- 保持 V26 原有 CSV 和最终 PNG 保存目录、命名和内容不变。
- 曲线显示随“启动拧紧/关闭拧紧”按钮启停。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`
- `Assets/ServoTighteningController.cs`
- `Assets/VisionImageReceiver.cs`
- `ExternalCode/servo_tcp_client_fault_control_v26_28Nm_abnormal_stop_only.py`

### 发现的现有场景改动

- 用户已经保存了新区域：
  - GameObject：`ObservParam (1)`
  - 标题：`实时力矩曲线`
  - 子级画面框：`Image`
  - 画面框尺寸：`287×162`
  - 使用与现场视频相同的 `Camera.png` Sprite。
- `RunScene.unity` 同时包含大量其他用户/Unity生成的场景修改和内嵌 Mesh 变化。
- 本次没有直接编辑、整理或回退该场景 YAML，只通过运行时脚本绑定新区域。

### 修改的文件

- `ExternalCode/servo_tcp_client_fault_control_v26_28Nm_abnormal_stop_only.py`
- `Assets/ServoTighteningController.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动

- V26 新增 Unity 实时曲线输出：
  - 仅在 `SERVO_UNITY_EMBEDDED_MODE=1` 时启用。
  - 后台以默认 `0.2` 秒间隔绘制 `574×324` JPEG。
  - 默认接口为 `http://127.0.0.1:9101/curve.jpg`。
  - `/latest.jpg` 是同一图像的兼容路径。
  - `/status` 返回绘制次数、最近绘制时间和错误。
- 实时预览曲线包含：
  - 原始力矩 `raw`
  - 滤波力矩 `filtered`
  - 当前 V26 状态
  - 目标力矩 28 N·m
  - OK 阈值 27.4 N·m
  - 最近 8 秒时间窗口
- 实时预览使用深色配色以匹配正式运行 UI。
- 实时曲线使用独立 Figure 和 Agg Canvas，不修改 V26 原有桌面 Figure，也不修改 `save_run_outputs()`：
  - 最终 CSV 内容不变。
  - 最终高分辨率 PNG 内容和保存方式不变。
  - 保存位置继续为 `ExternalCode/servo_logs/YYYYMMDD/`。
- 实时预览绘制和最终归档 PNG 绘制共用渲染锁，避免两个线程同时调用 Matplotlib。
- Unity 控制器新增曲线绑定和拉取：
  - 自动查找标题严格等于“实时力矩曲线”的旧版 `Text`。
  - 找到其直接子级、Sprite 名为 `Camera` 的 `Image`。
  - 在不透明占位图上方创建 `ServoTorqueCurveImage` RawImage。
  - 四边缩进 1 像素，保留原蓝色边框。
  - 拧紧程序就绪后约 5 FPS 拉取曲线。
  - 关闭拧紧程序、切换场景或程序异常退出时停止拉取、销毁纹理并恢复占位框。
  - 第一帧成功后记录曲线分辨率日志。
- Unity 启动 V26 时同步传入曲线端口和绘制间隔环境变量。

### 为什么这样改

- Unity 显示的是 V26 根据同一批实时数据绘制的曲线，不需要在 C# 中复制滤波和状态判断逻辑。
- 实时预览与最终归档职责分离，既能保持 UI 连续刷新，也不会高频覆盖最终保存 PNG。
- 运行时绑定避免直接修改当前改动量很大的场景 YAML。

### 验证情况

- Python源码语法编译检查通过。
- 使用 21.5 完整 Linux Player `Assembly-CSharp` 参数编译通过。
- 没有本次新增的 C# 错误；只存在项目原有警告和旧 Roslyn 分析器版本警告。
- 对本次脚本和记录文件执行 `git diff --check` 通过。
- 全仓库 `git diff --check` 仍报告用户现有 `RunScene.unity` 中 Unity序列化的尾随空格，本次未改动这些行。
- 使用隔离配置完成实时曲线测试：
  - 电批地址：`127.0.0.1:1`
  - 控制测试端口：`19100`
  - 曲线测试端口：`19101`
  - 未连接或驱动真实电批。
- 曲线接口验证：
  - HTTP 200
  - `Content-Type: image/jpeg`
  - 有效 JPEG，尺寸 `574×324`
  - 测试文件约 20 KB
  - `/status` 返回 `ok=true`
  - 绘制间隔实测约 5 FPS
  - `last_error` 为空
- 视觉检查确认深色背景、坐标轴、图例和阈值线显示正常。
- 测试后已正常结束隔离 V26 进程。

### 当前是否完成

- V26 实时力矩曲线生成、HTTP输出、Unity正式区域绑定和编译验证已完成。
- 需要用户在 Unity Play Mode 中确认实际布局和真实反馈数据曲线。

### 还存在的问题

- 当前曲线显示刷新目标约 5 FPS，适合力矩曲线；如现场反馈频率很高，可在验证稳定后再调高。
- 当前正式 UI 仍只有程序启停按钮，连接、正转、回位、停止等接口已存在但尚未制作正式按钮。
- `enableRealToolMotion` 仍默认关闭，不会因曲线接入而允许真实正转/反转。

### 下一步

- 进入真实运行，点击“启动拧紧”，确认新区域出现 IDLE 曲线底图。
- 使用电批物理开关产生反馈时，确认 raw/filtered 曲线随时间变化。
- 确认一次拧紧结束后原目录仍生成同名 CSV 和最终 PNG。
- 曲线确认后，再设计正式的连接、开始拧紧、回位和急停 UI。

### 需要在 Unity Editor 检查

- Console/运行时日志是否出现：
  - `[ServoTightening] Bound live torque curve ...`
  - `[ServoTightening] First live torque curve received: 574x324.`
- “实时力矩曲线”框是否完整显示曲线且保留蓝色边框。
- 未启动拧紧程序时是否显示原占位框。
- 点击“关闭拧紧”后曲线是否隐藏并恢复占位框。

## 2026-07-24 - V26 拧紧程序 Unity 控制第一阶段

### 本次任务目标

- 将旧 `My project21` 中的 V26 电批拧紧程序迁入正式项目 `My project21.5`。
- 在真实运行底部工具栏、现有“开启视频”按钮右侧增加拧紧程序启停按钮。
- 建立 UI 和后续全自动流程共用的 Unity 控制接口。
- 第一阶段只允许启动程序、查询状态和安全停止，不自动驱动真实电批。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- 旧项目 `My project21/ExternalCode/servo_tcp_client_fault_control_v26_28Nm_abnormal_stop_only.py`
- 旧项目 `My project21/Assets/ServoToolUnityController.cs`
- `Assets/VisionImageReceiver.cs`
- `Assets/RuntimeConsole.cs`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`

### 修改的文件

- 新增 `ExternalCode/servo_tcp_client_fault_control_v26_28Nm_abnormal_stop_only.py`
- 新增 `Assets/ServoTighteningController.cs`
- 新增 `Assets/ServoTighteningController.cs.meta`
- 更新 `.codex/PROJECT_CONTEXT.md`
- 更新 `.codex/WORKLOG.md`

### 具体改动

- 将旧 21 的 V26 控制、力矩判定、异常停止、CSV/PNG 保存及 `127.0.0.1:9100` Unity 控制协议迁入 21.5。
- V26 原有命令保持不变：
  - `connect`
  - `forward`
  - `reverse`
  - `stop/reset`
  - `status`
- V26 原有保存规则保持不变：
  - 保存到 `ExternalCode/servo_logs/YYYYMMDD/`
  - 同一次拧紧生成同名 CSV 和 PNG。
- 新增 Unity 运行时单例 `ServoTighteningController`：
  - 自动在 `RuntimeConsoleToggleButton` 右侧 240 像素创建 `ServoTighteningToggleButton`，即位于视频按钮右侧。
  - 仅在 `StatusReal.activeInHierarchy=true` 的真实运行界面显示。
  - 按钮在“启动拧紧”和“关闭拧紧”之间切换。
  - 启动时先检查并连接已有 V26；不存在时才启动自己管理的 Python 进程。
  - 等待 `9100` 控制端口真正返回状态后才标记程序就绪。
  - 每 0.5 秒查询一次状态，并缓存电批连接、状态及最近 CSV/PNG 路径。
  - 切回仿真模式会请求安全停止并关闭自己启动的程序。
- 对后续 UI 和全自动任务流程提供统一方法：
  - `StartProgramAsync()`
  - `ConnectToolAsync()`
  - `StartTighteningAsync()`
  - `ReverseHomeAsync()`
  - `StopToolAsync()`
  - `QueryStatusAsync()`
  - `StopProgramAsync()`
- 增加真实设备运动安全开关：
  - `enableRealToolMotion` 默认关闭。
  - 默认拒绝 `forward` 和 `reverse`。
  - 必须显式调用 `SetRealToolMotionEnabled(true)` 后才允许运动命令。
  - `stop` 不受该开关限制。
- 关闭程序时先发送 `stop` 并查询安全状态；未确认停止时拒绝杀死 V26 进程。
- 增加 `SERVO_UNITY_EMBEDDED_MODE=1`：
  - Unity 启动 V26 时使用 Matplotlib `Agg` 后端，不弹出独立绘图窗口。
  - 后台 TCP 控制、力矩采集和原有 CSV/PNG 保存继续运行。
  - 单独运行脚本且未设置该环境变量时，仍保留原 `plt.show()` 行为。
- 为 `/usr/bin/python3` 用户环境安装了兼容 Python 3.8 的 `matplotlib 3.7.5`。

### 为什么这样改

- UI 手动按钮和未来全自动流程必须调用同一控制层，避免出现两套设备通信逻辑。
- “启动程序”和“驱动电批”属于不同安全层级；启动 Python 不应等同于立即正转。
- 关闭 Python 前必须确认真实电批已经停止，不能用杀进程代替设备急停。
- Unity 最终要在正式 UI 内显示力矩曲线，因此 Unity 启动模式不需要额外 Matplotlib 桌面窗口。

### 验证情况

- Python 源码语法编译检查通过，未产生缓存文件。
- `/usr/bin/python3` 已可导入：
  - NumPy `1.24.4`
  - Matplotlib `3.7.5`
- 使用 21.5 完整 Linux Player `Assembly-CSharp` 参数编译通过。
- 没有本次新增的 C# 错误；只存在项目原有警告和复用旧 Roslyn 的分析器版本警告。
- `git diff --check` 通过。
- 使用隔离配置完成控制口实测：
  - 电批地址强制设为 `127.0.0.1:1`，未接触真实设备。
  - Unity 测试控制口设为 `127.0.0.1:19100`。
  - V26 嵌入模式持续运行，没有因 `plt.show()` 返回而退出。
  - `status` 返回 `ok=true`、`state=IDLE`、`tool_connected=false`、`samples=0`。
  - 测试后通过 `Ctrl+C` 正常结束进程。
- 没有测试 `connect`、`forward`、`reverse` 或真实电批动作。

### 当前是否完成

- 第一阶段程序迁移、UI启停按钮、统一控制 API、安全门和隔离通信验证已完成。
- 实时力矩曲线尚未显示到用户复制的 UI 区域。
- 正式 UI 中尚未增加连接、正转、回位和急停按钮；相应 API 已准备好。

### 还存在的问题

- 用户复制的力矩图区域需要保存场景，并使用与“现场视频”不同的标题和对象名称。
- 后续需要给 V26 增加当前 Matplotlib 曲线图输出接口，再由 Unity 显示到该区域。
- `enableRealToolMotion` 当前默认关闭；在真实设备联调前应先完成 UI 二次确认、急停和状态显示。
- 当前“启动拧紧”会启动 V26 的后台连接/监控线程，但不会自动发送正转或反转命令。

### 下一步

- 在 Unity Play Mode 验证真实运行工具栏上的“启动拧紧/关闭拧紧”按钮位置和状态。
- 确认用户复制的区域名称后，接入实时力矩曲线。
- 增加正式状态显示和连接/拧紧/回位/急停控制，再接入全自动任务状态机。

### 需要在 Unity Editor 检查

- 仿真模式不显示“启动拧紧”按钮。
- 真实运行模式下，该按钮位于“开启视频”右侧。
- 点击“启动拧紧”后按钮变为“关闭拧紧”，日志出现控制端口就绪信息。
- 未解锁真实运动安全开关时，不测试正转或反转。
- 点击“关闭拧紧”后，确认日志显示完成安全停止检查并关闭 V26。

## 2026-07-24 - 真实运行视频手动启停按钮

### 本次任务目标

- 明确 RealSense 相机和视频传输的启动时机。
- 取消进入 `RunScene` 后自动打开相机的行为。
- 在日志按钮旁增加“开启视频/关闭视频”按钮，并且只在“真实运行”UI 中显示。
- 关闭视频或切回仿真模式时释放相机。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/VisionImageReceiver.cs`
- `Assets/RuntimeConsole.cs`
- `Assets/SimulationPlatform/Scripts/Function/Simulation.cs`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`

### 修改的文件

- `Assets/VisionImageReceiver.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动

- 原行为：
  - `RunScene` 加载并找到“现场视频”区域后立即启动 Python。
  - Python 启动时立即打开 D435I。
  - Unity 随即开始轮询 JPEG。
- 新行为：
  - 进入 `RunScene` 时只绑定预留画面框并创建控制按钮，相机默认关闭。
  - 运行时在 `RuntimeConsoleToggleButton` 右侧 120 像素创建 `VisionVideoToggleButton`。
  - 按钮复制日志按钮的尺寸、颜色、字体和交互过渡。
  - `StatusReal.activeInHierarchy=false` 时按钮隐藏。
  - 切换到“真实运行”后显示“开启视频”。
  - 点击“开启视频”后才启动 Python、打开相机并开始 HTTP/JPEG 拉取；按钮文字变为“关闭视频”。
  - 点击“关闭视频”会停止 Unity 拉流、销毁纹理、终止自己启动的 Python 进程并隐藏实时画面。
  - 从真实运行切回仿真模式时，如果视频仍开启，会自动执行同一关闭流程并释放相机。
  - 场景切换和退出 Play Mode 时也执行关闭流程。
- 没有修改 `Simulation.UpdateModeUI()`、`RunScene.unity` 或 Prefab。

### 为什么这样改

- 相机属于真实运行资源，不应在仿真模式或只进入场景时自动占用。
- 复用 `StatusReal` 的显隐状态可以与现有“仿真实验/真实运行”切换保持一致，不需要改正式模式控制脚本。
- 运行时创建按钮可以避免直接编辑场景 YAML，并且位置相对日志按钮稳定。

### 验证情况

- 使用 21.5 完整 Linux Player `Assembly-CSharp` 参数重新编译通过。
- 没有本次新增的 C# 错误；只存在项目原有警告和命令行复用旧 Roslyn 时的分析器版本警告。
- `git diff --check` 通过。
- 检查确认旧自动启动的 `realsense_image_server.py` 进程已经不存在。
- 随后独立打开 D435I 读取一帧成功，并在 `finally` 中停止 pipeline，证明相机已释放。

### 当前是否完成

- 手动启停逻辑、真实模式可见性和编译验证已完成。
- 需要在 Unity Play Mode 中检查按钮位置、显示条件和点击启停结果。

### 还存在的问题

- 视频按钮目前是运行时对象，位置由日志按钮位置加 `X=120` 得到；如果以后移动日志按钮，视频按钮会自动跟随，但不能在非运行状态 Hierarchy 中单独拖动。
- Python 进程使用 `Process.Kill()` 终止；操作系统会释放 USB 设备，已经通过重新打开相机验证。

### 下一步

- 重新进入 `RunScene` Play Mode。
- 仿真模式确认不显示视频按钮且相机未打开。
- 切换“真实运行”，点击“开启视频”，确认现场视频出现。
- 点击“关闭视频”，确认恢复占位框并可用 Viewer 或独立测试重新打开相机。

### 需要在 Unity Editor 检查

- 仿真模式：日志按钮可见，视频按钮不可见。
- 真实运行：日志按钮右侧出现“开启视频”。
- 开启后：按钮显示“关闭视频”，现场画面开始变化。
- 关闭后：按钮恢复“开启视频”，画面回到原占位图。
- 真实运行开启视频后切回仿真：视频按钮消失，相机自动释放。

## 2026-07-24 - RealSense 现场视频第一阶段接入

### 本次任务目标

- 将已验证可用的 Intel RealSense D435I 彩色画面接入正式软件 `My project21.5`。
- 直接使用 `RunScene` 中预留的“现场视频”区域，不创建额外悬浮测试窗口。
- 保持场景和 Prefab 不变，先独立验证相机 HTTP 服务，再由 Unity 运行时绑定画面。

### 读取的关键文件和状态

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`
- `Assets/SimulationPlatform/Resources/Run/Camera.png`
- 旧项目 `My project21` 的 `Assets/VisionImageReceiver.cs`
- 旧项目 `My project21` 的 `ExternalCode/vision_static_image_server.py`
- 独立相机测试区的 RealSense USB 3.x 验证记录
- Git 状态：修改前位于 `release/software-v1.0`，基准提交为 `61a1ea4 SoftWare1.5`，工作区干净

### 修改的文件

- 新增 `ExternalCode/realsense_image_server.py`
- 新增 `Assets/VisionImageReceiver.cs`
- 新增 `Assets/VisionImageReceiver.cs.meta`
- 更新 `.codex/PROJECT_CONTEXT.md`
- 更新 `.codex/WORKLOG.md`

### 具体改动

- Python 服务：
  - 使用 `pyrealsense2` 启动 D435I 彩色流。
  - 默认配置为 `1280×720`、`BGR8`、`15 FPS`。
  - 使用 OpenCV 将请求到的帧编码为 JPEG。
  - 提供 `http://127.0.0.1:8080/latest.jpg` 和 `/status`。
  - 响应头 `X-Image-Source` 包含 RealSense 序列号和 USB 类型。
  - 在正常中断时停止 pipeline 并释放相机。
- Unity 接收器：
  - 通过 `RuntimeInitializeOnLoadMethod` 自动创建，不要求手工修改场景。
  - 每次加载场景时查找文字为“现场视频”的现有 UI 区域。
  - 识别该区域下使用 `Camera.png` 的 `287×162` 边框覆盖层。
  - 首版运行时在边框下创建同尺寸 `RawImage`。
  - 找到目标区域后才启动 Python 服务，以免在登录等无关场景占用相机。
  - 以默认约 5 FPS 拉取 JPEG；替换纹理时销毁旧纹理。
  - 退出运行时停止自己启动的 Python 进程并释放纹理。
- 未修改 `RunScene.unity`、`Canvas.prefab` 或其他正式 UI 资源。

### 为什么这样改

- `RunScene` 已明确预留“现场视频”位置和透明边框，直接复用比新增调试窗口更符合正式软件布局。
- 运行时绑定避免直接编辑体量较大的场景 YAML，也保留以后在 Unity Editor 中调整预留框位置的自由。
- Python 负责 RealSense SDK，Unity 只通过本机 HTTP 接收 JPEG，可复用已经验证过的图像传输边界并降低 Unity 与硬件 SDK 的耦合。

### 验证情况

- Python AST 语法检查通过。
- 独立启动服务成功识别：
  - 设备：Intel RealSense D435I
  - 序列号：`243222071170`
  - USB 类型：`3.2`
- `/latest.jpg` 返回 HTTP 200、`Content-Type: image/jpeg`。
- 返回图像为有效 `1280×720` JPEG，OpenCV 解码结果为 `(720, 1280, 3)`。
- `X-Image-Source` 为 `realsense:243222071170:3.2`。
- `Ctrl+C` 停止服务后日志确认 camera pipeline 已释放。
- 首次 C# 编译发现项目自定义 `Scene` 类型与 Unity Scene 同名，已用 `UnityScene` 别名消除冲突。
- 使用 21.5 的完整 Linux Player `Assembly-CSharp` 编译参数重新编译通过；没有本次新增的 C# 错误，只有项目原有警告。
- `git diff --check` 通过。
- 首次 Play Mode 日志确认已经收到真实帧：
  - `[VisionImage] First frame received: 1280x720`
  - `source=realsense:243222071170:3.2`
- 实际界面只看到原深色画面框；移动相机时局部线条变化，但完整视频被遮挡。
- 检查 `Camera.png` 原始像素确认：
  - PNG 有 Alpha 通道。
  - 四角透明。
  - 中心像素 Alpha 为 `255`，属于完全不透明背景，并非透明覆盖层。
- 已修正 UI 层级：
  - `RealSenseLiveImage` 改为放在原 `Camera.png` Image 上方。
  - 视频层四周缩进 1 像素，露出原蓝色边框。
  - 在视频层右上角动态创建新的红色 `● LIVE` 标记。
- 修正后再次使用完整 Linux Player 编译参数编译通过；没有新增 C# 错误。

### 当前是否完成

- Python 相机服务、正式 UI 运行时绑定、遮挡修复和编译验证已完成。
- 尚需重新进入 Unity Editor 的 `RunScene` Play Mode，确认遮挡修复后的实际画面。

### 还存在的问题

- 当前 HTTP/JPEG 拉取间隔为 `0.2` 秒，目标约 5 FPS；这是稳定性优先的第一阶段，不是最终低延迟视频方案。
- Editor 测试依赖 `/usr/bin/python3` 中已安装的 `pyrealsense2`、NumPy 和 OpenCV。
- 正式 Player 打包后，`ExternalCode/realsense_image_server.py` 需要随可执行文件一起部署到 Player 同级 `ExternalCode/`；本阶段尚未修改打包流程。
- Udev rules 尚未系统级安装，但当前用户权限已经通过独立相机和 HTTP 服务验证。

### 下一步

- 在 Unity 打开 `Assets/SimulationPlatform/Scenes/RunScene.unity` 并进入 Play Mode。
- 确认“现场视频”框内出现 D435I 实时彩色画面，边框和 `LIVE` 标记仍在画面上方。
- 退出 Play Mode 后确认 Python 服务停止，相机可再次被 `test.py` 或 Viewer 打开。
- 视觉确认通过后，再增加连接状态、帧率显示和 Player 外部脚本部署。

### 需要在 Unity Editor 检查

- Console 是否出现：
  - `[VisionImage] Bound RealSense preview ...`
  - `[VisionImage] RealSense HTTP server started.`
  - `[VisionImage] First frame received: 1280x720 ...`
- “现场视频”画面是否完整位于原 `287×162` 框内。
- 原蓝色边框和右上角红色 `LIVE` 是否仍可见。
- 退出 Play Mode 后终端是否不存在残留的 `realsense_image_server.py` 进程。

## 2026-07-23 - 恢复 21.5 的原 Git 历史并准备 v1.5 提交

### 本次任务目标

- 让 `My project21.5` 延续 `My project21.2` 的原 Git/GitHub 历史。
- 继续使用原分支 `release/software-v1.0`，准备提交 `SoftWare1.5` 和标签 `v1.5`。
- 在真正提交和推送前核对远程状态、暂存文件与 GitHub 大文件限制。

### 读取的关键文件和状态

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `My project21.2/.git` 中的分支、标签、远程地址和提交历史
- `My project21.5/.gitignore`
- `My project21.5` 相对 `v1.4` 的工作区和暂存区状态

### Git 状态

- 远程仓库：`https://github.com/siwazuixih/My-project21.git`
- 当前分支：`release/software-v1.0`
- 当前基准：`2deef7d SoftWare1.4`，标签 `v1.4`
- `git fetch origin` 后，本地与 `origin/release/software-v1.0` 的领先/落后数量均为 `0`。
- 已将 21.5 的 325 个非忽略文件加入暂存区，包括用户确认需要上传的 `Assets/SimulationPlatform/Scenes/RunScene21.qq.unity`。
- 暂存区没有超过 50 MiB 的文件。
- `dipan2.fbx`、`微软雅黑 SDF.asset`、`机舱.fbx` 继续按原 `.gitignore` 排除，不属于本次提交。

### 为什么这样处理

- `21.5` 是从已有项目继续开发，但复制时遗漏了隐藏的 `.git`，不应重新创建无历史的新仓库。
- 继续使用原发布分支并创建 `v1.5` 标签，可以保持与 `v1.2`、`v1.3`、`v1.4` 相同的版本管理方式。
- 先暂存并检查、后提交和推送，便于在上传前发现不应进入仓库的文件。

### 当前是否完成

- Git 历史恢复、远端同步检查和暂存准备已完成。
- 尚未创建 `SoftWare1.5` 提交、`v1.5` 标签，也尚未推送 GitHub。

### 下一步

- 完成敏感信息检查并由用户确认暂存清单。
- 提交 `SoftWare1.5`。
- 创建带说明标签 `v1.5`。
- 推送 `release/software-v1.0` 和 `v1.5`。

## 2026-07-23 - 运行时日志界面默认收起

### 本次任务目标

- 正式运行界面启动时默认收起左侧日志窗口。
- 保留底部“展开日志”按钮和后台日志采集。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/RuntimeConsole.cs`
- `Assets/Canvas.prefab`

### 修改的文件

- `Assets/RuntimeConsole.cs`
- `Assets/Canvas.prefab`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动

- 将 `RuntimeConsole.startCollapsed` 的脚本默认值由 `false` 改为 `true`。
- 将正式运行使用的 `Canvas.prefab` 中已序列化的 `startCollapsed` 由 `0` 改为 `1`。
- 启动时仍调用原有 `SetCollapsed(startCollapsed)`，因此只隐藏日志背景、标题和正文，不停用日志监听。

### 为什么这样改

- Unity Prefab 已经保存了该字段，仅修改 C# 字段初始值不会覆盖现有 Prefab 的序列化值。
- 同时修改脚本默认值和 Prefab 值，既保证当前正式运行界面生效，也保证以后新添加的组件默认收起。

### 验证情况

- 已确认脚本默认值和 Prefab 序列化值均为开启。
- 使用 Unity Linux Player 编译参数重新编译 `Assembly-CSharp`，退出码为 `0`。
- 仅有项目原有警告，没有本次修改产生的错误。
- 当前目录无法发现 `.git` 元数据，因此不能运行有效的 `git status`/`git diff`。

### 当前是否完成

- 默认收起设置和编译验证已完成。

### 还存在的问题

- 无代码问题；需要在 Unity Play Mode 中确认初始视觉状态。

### 下次继续开发从哪里开始

- 如需恢复默认展开，可在 `Canvas.prefab/ConsoleBackground` 的 `RuntimeConsole` 组件中取消勾选 `Start Collapsed`。

### 需要在 Unity Editor 检查

- 进入 `RunScene` Play Mode 后，左侧日志窗口是否默认隐藏。
- 底部按钮初始文字是否为“展开日志”。
- 点击“展开日志”后是否能显示启动期间已经记录的日志。

## 2026-07-23 - 日志折叠按钮迁移到底部公共工具栏

### 本次任务目标

- 将日志“收起/展开”按钮从原日志 Canvas Prefab 移到 `RunScene` 底部蓝色公共工具栏。
- 让按钮不再受 Prefab 子对象限制，可以直接在场景中拖动并保存位置。
- 保证仿真运行和真实运行切换时按钮都存在。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/RuntimeConsole.cs`
- `Assets/Canvas.prefab`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`
- `/home/qq/.config/unity3d/Editor.log`

### 修改的文件

- `Assets/RuntimeConsole.cs`
- `Assets/Canvas.prefab`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动

- 在 `RunScene/SimulationPlatform/Canvas/Panel` 下新增场景原生按钮 `RuntimeConsoleToggleButton`。
- 按钮使用左下角锚点，默认位置为 `Pos X = 650`、`Pos Y = 44.5`，尺寸为 `110 × 34`。
- 按钮位于 `StatusSim`、`StatusReal` 的共同父节点 `Panel` 下，因此切换仿真/真实模式时不会随其中一个状态栏一起隐藏。
- `RuntimeConsole.CreateToggleButton()` 改为优先在当前活动场景中按名称查找按钮并绑定点击事件。
- 如果其他场景没有场景原生按钮，脚本仍会在日志 Canvas 中自动创建按钮作为兼容兜底。
- 原 `Canvas.prefab` 中的按钮改名为 `RuntimeConsoleToggleButtonLegacy` 并停用，避免正式运行时出现重复按钮。

### 为什么这样改

- Prefab 实例的子对象不能直接拖到另一个 Canvas，Unity 会提示 `Cannot restructure Prefab Instance`。
- 把按钮创建为 `RunScene` 自身的场景对象后，它可以在 Hierarchy 中自由调整位置，不需要解包整个 Canvas Prefab。
- 放在底部两个模式状态栏的公共父节点，可避免只在某一种运行模式中显示。

### 验证情况

- 已核对新增按钮的 GameObject、RectTransform、Image、Button 和 TextMeshPro 组件 fileID 唯一，父子引用完整。
- Unity 已成功导入修改后的 `Canvas.prefab`，Editor 日志中没有 Prefab YAML 或反序列化错误。
- 使用 Unity Linux Player 的编译参数重新编译 `Assembly-CSharp`，退出码为 `0`。
- 编译仅有项目原有警告，没有本次修改产生的错误。
- 当前工作目录无法发现 `.git` 元数据，因此不能使用 `git status`/`git diff`；本次只修改上述项目内文件。

### 当前是否完成

- 代码、Prefab 和 `RunScene` 场景迁移已完成。
- 需要用户在 Unity 中重新打开或刷新 `RunScene`，确认按钮位置并按需要拖动。

### 还存在的问题

- 新按钮只作为 `RunScene` 的场景原生对象存在；其他场景继续使用脚本自动创建的兼容按钮。
- 外部修改场景 YAML 后，如果 Unity 弹出场景文件已改变提示，应选择重新加载磁盘版本，不要用旧的内存场景覆盖。

### 下次继续开发从哪里开始

- 在 `RunScene` Hierarchy 展开 `SimulationPlatform > Canvas > Panel`。
- 选中 `RuntimeConsoleToggleButton`，使用 Rect Tool 调整位置。

### 需要在 Unity Editor 检查

- 底部蓝色工具栏是否出现“收起日志”按钮。
- 切换“仿真实验/真实运行”时按钮是否始终显示。
- 点击按钮是否可以正常收起和展开左侧日志。
- 拖动按钮、保存场景并重新打开后，位置是否保持。

## 2026-07-23 - 日志折叠按钮改为可在 Prefab 中直接拖动

### 本次任务目标

- 将原先仅在运行时生成的日志折叠按钮改为真实 Prefab UI 对象。
- 允许用户在 Unity Editor 中使用 Rect Tool 直接拖动按钮，并永久保存位置和尺寸。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/RuntimeConsole.cs`
- `Assets/Canvas.prefab`
- `/home/qq/.config/unity3d/Editor.log`

### 修改的文件

- `Assets/Canvas.prefab`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动

- 在 `Canvas.prefab` 根节点下新增真实 UI 对象 `RuntimeConsoleToggleButton`。
- 按钮包含：
  - `RectTransform`
  - `Image`
  - `Button`
  - 中文 TextMeshPro 文字子对象
- 默认位置为 `Pos X = 295`、`Pos Y = 230`。
- 默认尺寸为 `Width = 110`、`Height = 34`。
- 现有 `RuntimeConsole.CreateToggleButton()` 会优先按名称找到该 Prefab 按钮并绑定点击事件；如果旧 Canvas 中不存在该对象，仍保留运行时创建作为兼容兜底。

### 为什么这样改

- 运行时动态生成的对象只能在 Play Mode 临时拖动，退出运行后不会保存位置。
- 把按钮做成 Prefab 中的真实对象后，可以在 Prefab Mode 使用 Rect Tool 拖动并保存，而且不会改变日志折叠逻辑。
- 本次 Prefab YAML 修改只新增独立按钮和一个根级子节点引用，没有修改现有 Console 或其他按钮绑定。

### 验证情况

- 已确认新增对象、RectTransform、Button、Image、TextMeshPro 的本地 fileID 均唯一且父子引用完整。
- 当前 Unity Editor 已检测项目资源变化，最新日志没有 Prefab YAML 或反序列化错误。
- 使用 Unity 的 Linux Player 编译参数重新编译 `Assembly-CSharp`，退出码为 `0`。
- 编译只出现项目原有警告，没有本次修改产生的错误。

### 当前是否完成

- 可拖动 Prefab 按钮已创建，代码兼容和 Player 编译验证已完成。
- 需要用户在 Unity Editor 中打开 `Assets/Canvas.prefab`，按需要拖动按钮并保存。

### 还存在的问题

- 按钮属于 `Canvas.prefab`，应在 Prefab Mode 中调整；若只在 Play Mode 拖动，退出运行后位置仍不会保存。
- 如果某个场景对 Canvas Prefab 产生了同名按钮的场景级覆盖，需要在该场景中检查是否应用了 Prefab Override。

### 下次继续开发从哪里开始

- 双击 `Assets/Canvas.prefab`。
- 在 Hierarchy 选中 `RuntimeConsoleToggleButton`。
- 按 `T` 切换 Rect Tool，拖动后保存 Prefab。

### 需要在 Unity Editor 检查

- Prefab Hierarchy 中是否能看到 `RuntimeConsoleToggleButton`。
- 拖动并保存后进入正式运行，按钮是否出现在新位置。
- 点击“收起日志/展开日志”是否仍正常切换，并且收起期间日志继续缓存。

## 2026-07-23 - 左侧运行时调试日志支持收起和展开

### 本次任务目标

- 让正式运行界面左侧的 `Console Log` 调试窗口可以收起，避免遮挡模型和操作区域。
- 收起期间继续采集日志，方便需要时重新展开检查。
- 不直接修改正式运行场景或 `Canvas.prefab`。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/RuntimeConsole.cs`
- `Assets/RuntimeConsole.cs.meta`
- `Assets/Canvas.prefab`（只读检查 Console 层级、尺寸和字体）
- `Assets/SimulationPlatform/Scenes/RunScene.unity`

### 修改的文件

- `Assets/RuntimeConsole.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动

- 在 `RuntimeConsole` 启动时动态创建一个独立的中文切换按钮。
- 展开时按钮显示“收起日志”，调试窗口保持原显示。
- 收起时隐藏：
  - 日志背景
  - `Console Log` 标题
  - 日志正文
- 收起后只保留“展开日志”按钮，按钮位于原窗口右上方并保持在 UI 最上层。
- `RuntimeConsole` GameObject 和日志监听不会被停用，所以收起期间仍会缓存新日志。
- 新增 `startCollapsed` 配置，默认值为 `false`，即启动时仍保持展开。
- 动态按钮复用日志文本的中文字体，避免中文按钮缺字。

### 为什么这样改

- `RuntimeConsole` 当前挂在 `Canvas.prefab/ConsoleBackground` 上，如果直接停用整个对象，日志订阅也会在 `OnDisable()` 中取消，而且无法依靠对象内部按钮重新展开。
- 将按钮创建为 Console 背景的同级 UI，只隐藏背景和文字组件，可以同时保证按钮始终可点、日志继续采集。
- 使用运行时脚本创建按钮，不需要手工编辑大型 Prefab YAML，也能自动作用于所有使用该 Canvas Prefab 的运行场景。

### 验证情况

- 已确认日志监听仍由 `OnEnable()` 注册、`OnDisable()` 注销，折叠操作不会触发这两个生命周期。
- 已确认展开/收起按钮只切换 UI 显示，不清空 `logLines`。
- 使用 Unity 的 Linux Player 编译参数重新编译 `Assembly-CSharp`，退出码为 `0`。
- 编译只出现项目原有警告，没有本次修改产生的错误。

### 当前是否完成

- 折叠功能代码和 Player 编译验证已完成。
- 需要在 Unity 正式运行界面实际点击按钮，检查位置、层级和中文字体效果。

### 还存在的问题

- 按钮位置根据当前 Console 面板的 RectTransform 自动计算；如果后续改变 Canvas 缩放或 Console 尺寸，可能需要微调按钮偏移。
- 当前没有保存上一次展开/收起状态；每次进入界面默认按 `startCollapsed` 决定。

### 下次继续开发从哪里开始

- 在 `RunScene` 进入正式运行，点击“收起日志”和“展开日志”。
- 如果希望默认收起，可以在 `Canvas.prefab` 的 `RuntimeConsole` Inspector 中勾选 `Start Collapsed`，或后续把代码默认值改为 `true`。

### 需要在 Unity Editor 检查

- 展开时按钮是否位于日志窗口右上方且不遮挡标题。
- 点击“收起日志”后是否只剩一个小按钮，模型区域能正常操作。
- 收起期间制造几条新日志，重新展开后确认最新日志仍然存在。
- 检查不同窗口分辨率下按钮是否仍在可见区域。

## 2026-07-23 - 正式运行右侧状态参数中文化

### 本次任务目标

- 将正式运行界面右侧的机械臂模式、关节角度、升降缸参数和实物跟随状态改为中文。
- 升降缸未连接时不再显示空白。
- 不修改通信协议、真机控制命令、IP、数值、单位或场景 YAML。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/DobotController.cs`
- `Assets/LiftCylinderController.cs`
- `Assets/RealRobotFollower.cs`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`（只读检查 UI 绑定和文本框尺寸）
- `ProjectSettings/EditorBuildSettings.asset`

### 修改的文件

- `Assets/DobotController.cs`
- `Assets/LiftCylinderController.cs`
- `Assets/RealRobotFollower.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动

- `DobotController`
  - `Mode` 改为“工作模式”。
  - `UNKNOWN` 改为“未知”。
  - 模式状态统一为中文，包括“已下电”“已使能、空闲”“单次运动中”“已暂停”“碰撞状态”等。
  - `J1`～`J6` 改为“关节1”～“关节6”。
  - 预留但当前场景未绑定的 `SpeedScaling`、`JointSpeed` 分别改为“速度缩放”“关节速度”。
  - 每次刷新界面时根据模式编号重新取得中文状态，避免场景中旧序列化值 `UNKNOWN` 继续显示。
- `LiftCylinderController`
  - 已连接时显示“升降缸高度”“升降缸速度”“升降缸转矩”。
  - 未连接、连接失败、主动断开或监控循环检测到断开时显示中文占位状态，不再留空。
  - 未连接时三行分别显示连接状态、高度占位，以及速度/转矩占位。
- `RealRobotFollower`
  - `Real Follow` 改为“实物跟随”。
  - 状态改为“已关闭”“等待真机反馈”“正在跟随真机”“反馈数据不完整”。

### 为什么这样改

- 右侧静态栏目标题原本大多已是中文，英文来自脚本在运行时持续覆盖 TextMeshPro 文本，因此应修改动态赋值代码。
- 使用脚本修改可以同时覆盖 Editor 和正式 Player，也不需要直接修改体量较大的场景 YAML。
- `RunScene` 的升降缸区域只绑定了三个文本框，所以未连接时在现有三行中组合显示连接、参数占位；连接后恢复显示三个真实参数。

### 验证情况

- 已搜索三个脚本，原来的 `Mode:`、`UNKNOWN`、`SpeedScaling:`、`JointSpeed:`、`Lift:`、`Lift Speed:`、`Lift Torque:`、`Real Follow:` 及英文跟随状态均已移除。
- 使用 Unity 失败构建时生成的 Linux Player 编译参数重新编译 `Assembly-CSharp`，退出码为 `0`。
- 编译只出现项目原有警告，没有本次修改产生的错误。
- 本次未连接真实机械臂、底盘或升降缸，也未下发任何真机动作。

### 当前是否完成

- 代码修改和 Player 脚本编译验证已完成。
- 需要在 Unity 正式运行界面检查中文文本在当前分辨率下是否完整显示。

### 还存在的问题

- 当前三个升降缸文本框高度和数量固定，未连接时速度与转矩共用第三行；如果实际界面显得拥挤，需要后续在 UI 中增加第四个文本框或调整布局。
- 当前工作区 Git 元数据在受限环境中不可用，本次未回退或整理任何其他现有修改。

### 下次继续开发从哪里开始

- 打开 Build Settings 中启用的 `Assets/SimulationPlatform/Scenes/RunScene.unity`，进入“真实运行”界面检查右侧文字。
- 如果关节或升降缸文字出现换行、截断，再只调整对应 TextMeshPro 文本框宽度或字号。

### 需要在 Unity Editor 检查

- 未连接设备时：
  - 工作模式应显示“工作模式：0 未知”。
  - 关节应显示“关节1”到“关节6”。
  - 升降缸区域应显示“升降缸连接：未连接”和参数占位。
- 连接设备后：
  - 机械臂模式应显示中文状态。
  - 升降缸应显示高度、速度和转矩的真实数值。
  - 打开“实时同步”后，实物跟随状态应显示中文。
- 检查右侧窄栏是否存在文字换行或被截断。

## 2026-07-23 - 修复 21.5 Player 打包编译失败

### 本次任务目标

- 排查 `My project21.5` 在 Unity Editor 内可以运行、但无法打包成软件的问题。
- 所有诊断记录只写入 `My project21.5/.codex`，不写到项目父文件夹。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `/home/qq/.config/unity3d/Editor.log`
- `Assets/Plugins/ZCalendar/Scripts/ZCalendarModel.cs`
- `Assets/Plugins/ZCalendar/Scripts/LevelChoiceItem.cs`
- Unity 生成的 Player 编译响应文件 `Library/Bee/artifacts/2400b0aP.dag/Assembly-CSharp-firstpass.rsp*`

### 修改的文件

- `Assets/Plugins/ZCalendar/Scripts/ZCalendarModel.cs`
- `Assets/Plugins/ZCalendar/Scripts/LevelChoiceItem.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动

- 删除 `ZCalendarModel.cs` 中未使用的 `using UnityEditorInternal.Profiling.Memory.Experimental;`。
- 删除 `LevelChoiceItem.cs` 中未使用的 `using UnityEditor;`。
- `LevelChoiceItem.cs` 含旧编码字节，本次保留原文件编码和 CRLF，只按字节删除目标行，避免产生整文件重编码改动。

### 为什么这样改

- 2026-07-23 的实际打包日志明确报错：
  - `ZCalendarModel.cs(6,7): error CS0246`
  - Player 编译找不到 `UnityEditorInternal`。
- `UnityEditor` 和 `UnityEditorInternal` 只存在于 Unity Editor 环境，不会随 Player 软件发布。
- Editor 内 Play Mode 会加载编辑器程序集，所以项目能在 Unity 内运行；打包时 Unity 使用独立的 Player 编译配置，因此该引用会导致构建失败。
- 两个引用均未被脚本实际使用，直接移除比增加条件编译更小、更稳妥。

### 验证情况

- 使用 Unity 本次失败构建生成的原始 Linux Player 编译参数，重新编译 `Assembly-CSharp-firstpass`。
- 编译退出码为 `0`，原来的 `UnityEditorInternal` 错误已消失，`LevelChoiceItem.cs` 也未产生 `UnityEditor` 错误。
- 当前只剩 ZCalendar 插件原有的 `CS0618` 和 `CS0414` 警告，不会阻止 Player 打包。
- 为避免与当前已打开的 Unity Editor 争用工程，本次没有从第二个 Unity 进程直接生成正式软件包。

### 当前是否完成

- 已定位并修复本次日志中导致打包中止的 Player 脚本编译错误。
- Player 专用的首层脚本程序集已验证编译通过。
- 仍需在当前 Unity Editor 中重新点击一次 `Build`，完成全流程打包确认。

### 还存在的问题

- 尚未生成完整 Player，因此如果后续构建阶段出现新的资源、原生插件或场景错误，需要根据下一次 `Editor.log` 继续排查。
- 当前工作区的 Git 元数据在受限环境中不可用，本次无法用 `git status` 区分项目原有未提交修改；没有回退或整理任何现有文件。

### 下次继续开发从哪里开始

- 先在 Unity Editor 重新打包。
- 若仍失败，读取最新 `/home/qq/.config/unity3d/Editor.log`，从最后一个 `Error building Player` 向上找第一条 `error`，不要继续处理本次已经消失的 CS0246。

### 需要在 Unity Editor 检查

- 等待脚本刷新完成，Console 中不应再出现 `UnityEditorInternal` 或 `ZCalendarModel.cs(6,7)`。
- 使用与本次相同的平台和 Build Settings 重新点击 `Build`。
- 如果打包成功，启动生成的软件，检查日历/时间选择界面能否正常打开和选择。

## 2026-06-25 - 21.2 两点路径规划闪退防护

### 本次任务目标

- 用户扩大权限后，要求直接检查并修改实际运行的 `My project21.2`。
- 针对“NavMesh 正常后，选择两个点仍闪退”的问题，把之前定位出的 MuJoCo 状态污染修复落实到 `21.2`。

### 读取的关键文件

- `AGENTS.md`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`
- `Assets/BITStarPlanner.cs`
- `Assets/MujocoStaticIKSolver.cs`

### 修改的文件

- `Assets/BITStarPlanner.cs`
- `Assets/MujocoStaticIKSolver.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动

- `BITStarPlanner`
  - 修复 `Plan()` 中 IK 返回值先打印后判空的问题。
  - 对 `q_start`、IK full qpos、`q_goal` 增加合法性检查和关节限位夹紧。
  - 新增 MuJoCo 状态快照，完整备份/恢复 `qpos/qvel/act/ctrl`。
  - `GetPathInWorldSpace()`、`CheckCartesianLimits()`、`IsValidConfig()`、`RecordSampleForDebug()` 改为 `try/finally` 恢复完整状态。
  - 临时 FK/碰撞检查恢复后使用 `mj_forward`，不再只依赖 `mj_kinematics`。
  - 修复 `RecordSampleForDebug()` 原先只恢复 `qpos[0..nv)` 的错位污染风险。
- `MujocoStaticIKSolver`
  - IK 开始时完整备份 MuJoCo 状态，结束时完整恢复。
  - 每次随机重试前恢复到同一个干净起点，避免上一轮尝试污染下一轮。
  - IK 诊断日志临时套用 best qpos 时也使用完整状态快照和 `try/finally`。

### 为什么这样改

- 最新崩溃日志显示，程序在 `BITStarPlanner.Plan()` 打印 IK 结果后立刻出现 native `free(): invalid pointer`，并未进入 `[基准数据]` 日志，说明不是 NavMesh 或 BIT* 长时间搜索导致。
- 两个目标点会连续触发多次 `Plan()`；第一次规划里的 FK、碰撞检查、采样可视化如果只恢复部分 MuJoCo 状态，第二次 IK 更容易在污染后的 `MjData` 上崩溃。
- 完整恢复 `qpos/qvel/act/ctrl` 并调用 `mj_forward`，可以减少 MuJoCo 派生状态不一致引发的 native 崩溃。

### 验证情况

- 已运行 `git diff --check -- Assets/BITStarPlanner.cs Assets/MujocoStaticIKSolver.cs`，通过。
- 尝试 `dotnet build Assembly-CSharp.csproj --no-restore`，仍失败于 Unity 生成文件 `Temp/obj/Assembly-CSharp/project.assets.json` 缺失，未进入 C# 编译阶段。

### 当前是否完成

- `My project21.2` 中针对两点路径规划闪退的代码防护已完成。
- 需要在 Unity Editor 中触发脚本编译，并重新运行“两点目标 -> 路径规划”验证。

### 还存在的问题

- 如果仍闪退，需要继续查看最新 `~/.config/unity3d/Editor.log` 末尾托管栈，看崩溃点是否已经从 `BITStarPlanner.cs:49` 转移。
- 如果不再闪退但路径/末端位置仍不对，需要回到 IK 坐标、末端 site、视觉末端对象和 compact actuator 映射继续排查。

### 下次继续开发从哪里开始

- 先看 Unity 是否有 C# 编译错误。
- 再运行两个目标点规划，观察最后日志是否能越过 `IK:` 并打印 `[基准数据]`、`BIT* 启动竞速模式`、`平滑后节点数`。
- 如果失败，把最新 Console 和 `Editor.log` 末尾贴回。

### 需要在 Unity Editor 检查

- `BIT*Planner` 的 `ikSolver`、`endEffectorSite`、`actuators` 绑定是否完整。
- 重新执行“设置两个目标点 -> 路径规划”。
- 重点观察是否还在 `IK:` 后直接闪退。

## 2026-06-25 - 运行时 NavMesh 烘焙排除机器人本体并保留世界地面

### 本次任务目标

- 用户已在 Inspector 中调整 `NavMeshSurface` 的 Include Layers，并把机器人对象设置为 `Robot` 层，但不确定运行时代码是否调用的是同一个 Surface。
- 按排查结论修改运行时烘焙逻辑，避免机器人本体被 NavMesh 构建收进去。
- 用户补充 `cr10_robot356/ground` 是 MuJoCo 世界地面，不能排除，否则 NavMesh 没有地板；本次同步保留该类地面对象。

### 读取的关键文件

- `AGENTS.md`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`
- `Assets/SimulationPlatform/Scripts/Function/Simulation.cs`
- `Library/PackageCache/com.unity.ai.navigation@1.1.7/Runtime/NavMeshSurface.cs`
- `Library/PackageCache/com.unity.ai.navigation@1.1.7/Runtime/NavMeshModifier.cs`

### 修改的文件

- `Assets/SimulationPlatform/Scripts/Function/Simulation.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动

- `RebuildRuntimeNavMesh()` 不再只给机器人根节点加一个 `NavMeshModifier`。
- 新增 `ApplyIgnoreFromNavMeshBuild()`，对 `MissionController.gameObject` 整棵子层级逐个添加/更新 `NavMeshModifier`。
- 对机器人本体子物体设置：
  - `ignoreFromBuild = true`
  - `applyToChildren = false`
- 对名字为 `ground`、`ground_*`、`floor*`、`plane`、`plane_*` 的世界地面对象设置：
  - `ignoreFromBuild = false`
  - `applyToChildren = false`
- 运行时只重建当前 `Simulation` 所在 Scene 里的 `NavMeshSurface`，避免误重建别的场景或隐藏残留 Surface。
- 新增日志输出实际重建的 Surface 层级路径、排除机器人对象数、保留地面对象数、Surface LayerMask，以及 Surface 是否包含机器人根节点所在 Layer。

### 为什么这样改

- AI Navigation 的 `NavMeshSurface` 会用自身 `LayerMask` 过滤 `NavMeshModifier` 所在 GameObject 的 layer。
- 如果只在 `cr10_robot356` 根节点挂 modifier，而根节点是 `Robot` 层、Surface 又不包含 `Robot` 层，这个根 modifier 可能被跳过。
- 机器人子层级里存在大量机器人几何体，逐子物体添加 ignore modifier 可以明确排除 Default 层漏网机器人零件，不再依赖手动 Layer 设置完全正确。
- `cr10_robot356/ground` 是世界大地，不是机器人本体，所以必须从排除逻辑中跳过并保留进 NavMesh。

### 验证情况

- 已确认 `NavMeshSurface.layerMask` API 存在。
- 已确认 `NavMeshModifier` 默认 affected agents 为 `All`，运行时添加的 modifier 会影响 Humanoid Agent。
- 使用 `git diff --ignore-space-at-eol --ignore-cr-at-eol` 查看，真实代码改动集中在 `RebuildRuntimeNavMesh()` 及新增 helper。
- 尝试 `dotnet build Assembly-CSharp.csproj --no-restore`：
  - 沙箱内失败于 `Temp/obj` 只读。
  - 提权后仍失败于 Unity 生成文件 `Temp/obj/Assembly-CSharp/project.assets.json` 缺失。
  - 该 Unity 工程仍需在 Unity Editor 内触发脚本编译确认。

### 当前是否完成

- 运行时 NavMesh 烘焙排除机器人层级的代码修改已完成。
- 需要用户在 Unity Editor 里等待脚本编译，然后重新点击路径规划验证 Scene 视图中的 NavMesh 是否有地板且不再把机器人本体烘进去。

### 还存在的问题

- `Assets/SimulationPlatform/Scripts/Function/Simulation.cs` 在本次开始前已处于修改状态，且文件存在 CRLF/LF 混合换行；普通 `git diff --check` 会被换行符噪声刷屏。
- 如果运行后仍看到异常 NavMesh，需要根据新日志确认实际重建的是哪个 Surface，以及 `Surface LayerMask` 数值是否符合预期。

### 下次继续开发从哪里开始

- 先看 Console 中 `NavMesh 已根据当前场景重新构建：...` 的 Surface 路径，确认它就是当前 `SampleScene/NavMesh Surface`。
- 再看 `已排除机器人对象数` 是否接近机器人层级对象数量，同时 `保留地面对象数` 应至少包含 `ground`。
- 如果排除数正常但 NavMesh 仍异常，再检查是否有环境模型/碰撞体本身被放在机器人层级外并参与烘焙。

### 需要在 Unity Editor 检查

- 等待脚本编译无红色编译错误。
- 点击路径规划前观察 Console 新日志：
  - 重建的 Surface 路径
  - 已排除机器人对象数
  - 保留地面对象数
  - Surface LayerMask
  - 是否包含 Robot 层
- Scene 视图打开 AI Navigation 的 `Show NavMesh`，确认地面仍有 NavMesh，同时机器人底盘/机械臂本体不再被烘焙为障碍或可达面。

## 2026-06-24 - IK/执行链诊断日志

### 本次任务目标

- 用户手动按 IK 值写入执行器后末端仍到不了目标点，要求按前面判断增加有帮助的注释/输出。
- 本次只增加诊断日志，不改变 IK、BIT*、路径执行或真机控制逻辑。

### 读取的关键文件

- `AGENTS.md`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`
- `Assets/MujocoStaticIKSolver.cs`
- `Assets/BITStarPlanner.cs`
- `Assets/ArmController.cs`
- `Assets/MissionController.cs`

### 修改的文件

- `Assets/MujocoStaticIKSolver.cs`
- `Assets/BITStarPlanner.cs`
- `Assets/ArmController.cs`
- `Assets/MissionController.cs`
- `.codex/WORKLOG.md`

### 具体改动

- `MujocoStaticIKSolver`
  - 在 IK 返回前打印 `[IK诊断]`：
    - `bestAttempt`
    - `converged`
    - 位置误差、姿态误差、rest 距离
    - 目标 Unity 坐标、site 换算后的 Unity 坐标、两者距离
    - full qpos 全量数组
    - actuator 到 qpos 下标的映射和值
- `BITStarPlanner`
  - 打印 `[BIT*诊断] q_start compact` 和 `q_goal compact`，包括 actuator 序号、joint 名称、qpos 下标和值。
- `ArmController`
  - `ExecutePath()` 开始时打印路径点数量、是否 simpleLerp、目标点和姿态。
  - 每个路径点打印原始数组和实际写入的 actuator 控制值。
  - 如果路径点长度不是 actuator 数量，会警告可能是 full qpos / compact state 混用。
  - 运动结束后打印视觉末端位置、锁定目标位置和距离。
- `MissionController`
  - 深度预计算时打印目标点、最终停车点、朝向、观察点和观察姿态。

### 为什么这样改

- 当前最大不确定性是：
  - IK 是否真正收敛，还是只返回了一个 bestQpos。
  - Unity 目标坐标和 MuJoCo site 坐标是否一致。
  - 执行链是否把 10 维 full qpos 当成 7 维 compact actuator state 执行。
  - 视觉末端 `armEndEffector` 和 IK 使用的 `endEffectorSite` 是否一致。
- 新增日志覆盖这些判断点，便于下一次只根据 Console 输出定位修复点。

### 验证情况

- 已运行 `git diff --check -- Assets/MujocoStaticIKSolver.cs Assets/BITStarPlanner.cs Assets/ArmController.cs Assets/MissionController.cs`，通过。
- 尝试 `dotnet build Assembly-CSharp.csproj --no-restore`，仍失败于 Unity 生成文件 `Temp/obj/Assembly-CSharp/project.assets.json` 缺失，无法用 CLI 完整编译验证。

### 当前是否完成

- 诊断日志已添加完成。
- 需要在 Unity Editor 中重新运行同一流程，收集 `[IK诊断]`、`[BIT*诊断]`、`[执行诊断]`、`[预计算诊断]` 日志。

### 还存在的问题

- 还未修复“末端到不了目标点”的根因，本次只是加诊断输出。
- 下一步需要根据日志判断是否修改 IK 收敛条件、坐标转换、full qpos 到 compact state 转换，或 endEffector/site 绑定。

### 下次继续开发从哪里开始

- 优先看 `[IK诊断] converged` 是否为 `False`，以及 `unityDistance` 是否明显大于 `stopThreshold`。
- 再看 `[执行诊断] 路径点长度` 是否出现 10 vs 7 的警告。
- 最后比较 `[IK诊断] siteUnity` 和 `[执行诊断] visualEndEffector` 是否是同一个点。

### 需要在 Unity Editor 检查

- 重新执行“设置目标点 -> 路径规划 -> 运行”。
- 把一组完整 Console 日志发回来，尤其是：
  - `[预计算诊断]`
  - `[IK诊断]`
  - `[BIT*诊断]`
  - `[执行诊断]`

## 2026-06-24 - BIT* 路径规划崩溃防护

### 本次任务目标

- 根据上一次排查结论，修改路径规划崩溃的高风险点。
- 用户询问是否只需要修改 BIT*，本次选择先只修改 `Assets/BITStarPlanner.cs`，不改场景、不改真实设备控制、不改 IK 算法主体。

### 读取的关键文件

- `AGENTS.md`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`
- `Assets/BITStarPlanner.cs`
- `Assets/MujocoStaticIKSolver.cs`
- `Assets/MissionController.cs`

### 修改的文件

- `Assets/BITStarPlanner.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动

- 在 `BITStarPlanner.Plan()` 中：
  - 对 `q_start` 做限位夹紧和合法性检查。
  - 修复 IK 返回 `null` 时先 `Select()` 打日志导致空引用的隐患。
  - 对 IK 全量 `qpos` 做长度、NaN、Inf 检查。
  - 从 IK 全量 `qpos` 抽取 compact state 后，对 `q_goal` 做限位夹紧和合法性检查。
- 在 MuJoCo 临时姿态检查中：
  - `CheckCartesianLimits()` 和 `IsValidConfig()` 改为 `try/finally` 恢复 `qpos`，降低异常或提前 return 后污染 MuJoCo 状态的风险。
  - 碰撞接触 `dist` 出现 NaN/Inf 时直接判为无效姿态。
  - `IsValidConnection()` 增加起点/终点和距离合法性检查。
- 在初始化和工具函数中：
  - 检查 `ikSolver`、`endEffectorSite`、`actuators`、`Joint` 绑定。
  - 检查 site id 是否有效。
  - 新增 compact/full qpos 合法性检查、关节范围获取、限位夹紧、有限数检查等 helper。

### 为什么这样改

- 上次排查显示崩溃不是普通 C# exception，而是在 BIT* 拿到 IK 结果后继续做 MuJoCo native 碰撞/连通检查时触发 `free(): invalid pointer`。
- 先在 BIT* 层阻止坏数据进入 MuJoCo native 调用，比直接调整 IK 参数或场景 YAML 风险更小、回退更容易。
- IK 侧仍可能产生不理想姿态，但本次先保证规划器不会把明显非法状态继续送入碰撞检查。

### 验证情况

- 已运行 `git diff --check -- Assets/BITStarPlanner.cs`，无 whitespace 错误。
- 尝试 `dotnet build Assembly-CSharp.csproj --no-restore`，失败原因是 Unity 生成的 `Temp/obj/Assembly-CSharp/project.assets.json` 不存在。
- 尝试 `dotnet build Assembly-CSharp.csproj`，CLI 在 restore 阶段直接失败且没有具体编译错误输出。该 Unity 工程当前无法用 dotnet CLI 完整验证，需要在 Unity Editor 内触发脚本编译确认。

### 当前是否完成

- 代码层面的 BIT* 防护修改已完成。
- 需要用户在 Unity Editor 中实际运行同一套“设置目标点 -> 路径规划”流程确认 native 崩溃是否消失。

### 还存在的问题

- 如果仍然在 IK 求解内部或 MuJoCo native 内部崩溃，下一步需要继续收窄到 `MujocoStaticIKSolver.CheckCollision()`、`RandomizeConfiguration()`、`RunGradientDescent()` 的状态恢复和数值稳定性。
- 当前项目工作区已有大量未提交修改，本次没有回退或整理这些历史改动。

### 下次继续开发从哪里开始

- 先看 Unity Console 是否有新的 `BIT*:` 错误日志。
- 如果还崩溃，重新查看 `~/.config/unity3d/Editor.log` 末尾调用栈，确认最后托管行号是否从 `BITStarPlanner.cs` 转移到 `MujocoStaticIKSolver.cs` 或其他位置。

### 需要在 Unity Editor 检查

- `BIT*Planner` 对象的 `ikSolver`、`endEffectorSite`、`actuators` 列表是否完整绑定。
- 重新运行同样的三个目标点路径规划。
- 观察 Console 是否出现：
  - `IK 返回了非法 qpos`
  - `关节数组为空或长度不足`
  - `严重超出限位`
  - `找不到末端 Site`

## 2026-08-13 - 单点成功、多点失败只读排查

### 本次任务目标

- 只读排查“单点规划成功、多点规划失败”是否由底盘无法移动造成。
- 本次不修改业务代码、场景或参数。

### 读取的关键文件

- `Logs/Log_2026-08-13_19-31-52.log`
- `Assets/MissionController.cs`
- `Assets/ChassisController.cs`
- `Assets/ArmController.cs`
- `Assets/RobotData.cs`
- `Assets/SimulationPlatform/Scripts/Function/Simulation.cs`
- `Assets/SimulationPlatform/Scripts/Behaviour/ModelCollisionHighlighter.cs`
- `Assets/SimulationPlatform/Scripts/Manage/PathPointManager.cs`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`

### 排查结论

- 最新一次三目标预计算中，第一个目标的 IK 和 BIT* 直连成功；后两个目标是原模型与生成 Hull 的重复物理位置，均在 IK 阶段失败。
- 失败发生在真正启动底盘之前，不是底盘运动执行报错。第二目标首次 IK 检查时，MuJoCo 末端初始位置与第一目标完全相同，说明多目标预计算没有把虚拟底盘移动到第二目标附近。
- `DeepPrecomputeAll()` 调用 `NavMesh.CalculatePath()` 后没有检查返回值和 `NavMeshPath.status`。路径没有角点时，会静默缓存 `{ simPos }` 单点路径，`finalStopPoint` 保持原地，随后直接在原地对远目标执行 IK。
- 当前目标直接使用被选中模型/Hull 的 `Transform.position` 作为 NavMesh 终点。该点通常位于模型内部或离地，容易不是有效 NavMesh 点；代码没有先用 `NavMesh.SamplePosition()` 获取可导航终点。
- 同一次鼠标点击同时命中了原模型和生成的 Hull；日志显示二者都被加入 `SeletectedObjects`，因此实际目标数从用户期望的两个变成三个，并重复规划同一位置。
- 同一日志中曾有 2 点和 3 点预计算成功，但这些成功目标的位置相同或机械臂原地可达，不能证明底盘发生了平移；它能证明多点循环本身并非必然失败。

### 当前是否完成

- 只读根因排查已完成。
- 除本工作日志外未修改代码、场景和参数。

### 建议的下一步

- 下一轮若获准修改，先为每个目标输出 `simPos`、目标点、NavMesh 返回值/status/corners、`finalStopPoint` 和 `moveDelta`，验证静默原地回退。
- 再修正导航终点采样和完整路径校验；无完整路径时应停止该目标预计算，不应继续原地 IK。
- 对原模型与自动生成 Hull 做选择去重，只保留一个逻辑目标。

## 2026-08-13 - 多点底盘停靠路径与 Hull 重复选点修复

### 本次任务目标

- 按上一轮排查结论修复“单点成功、多点失败”：不再在 NavMesh 失败后让底盘原地做远目标 IK。
- 同时解决一次点击把原模型和自动生成 Hull 都加入任务列表的问题。

### 读取的关键文件

- `AGENTS.md`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`
- `Logs/Log_2026-08-13_19-31-52.log`
- `Assets/MissionController.cs`
- `Assets/ChassisController.cs`
- `Assets/RobotData.cs`
- `Assets/AutoColliderGen_Final.cs`
- `Assets/SimulationPlatform/Scripts/Behaviour/ModelCollisionHighlighter.cs`
- `Assets/SimulationPlatform/Scripts/Manage/PathPointManager.cs`
- `Assets/SimulationPlatform/Scripts/Function/Simulation.cs`

### 修改的文件

- `Assets/MissionController.cs`
- `Assets/SimulationPlatform/Scripts/Behaviour/ModelCollisionHighlighter.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`

### 具体改动

- `MissionController.TryBuildChassisPath()`：
  - 目标超出机械臂工作半径时，先把目标 XZ 投影到与底盘同高的位置。
  - 使用 `NavMesh.SamplePosition()` 分别验证底盘起点和目标附近停靠点。
  - 调用 `NavMesh.CalculatePath()` 后同时检查返回值、`PathComplete` 和角点数量。
  - 沿完整路径的所有线段按 0.05m 采样，选择首个进入机械臂工作半径的停靠点，并截短执行路径。
  - 输出 `[底盘预计算]` 日志，记录采样点、路径状态、角点、停靠点、移动量和路径点数。
- `DeepPrecomputeAll()`：
  - 底盘路径或机械臂 IK 任一失败立即终止整组预计算。
  - 失败时清空底盘缓存、诊断快照和真机任务清单，并保持 `hasPrecalculated=false`。
  - 只有所有目标全部成功才允许执行缓存路径。
- `StartMissionSequence()`：
  - 预计算失败后回到 `Idle` 并返回，不再进入 `WaitingToStartPath` 或底盘执行状态。
- `ModelCollisionHighlighter`：
  - `_MjRoot` 下的自动生成 Hull 高亮组件在 `Awake()` 中停用点击处理，但保留 Collider/Rigidbody/MuJoCo 碰撞功能。
  - 新增逻辑目标解析，将 Hull 统一映射回原模型 Transform。
  - 选择和取消选择均使用逻辑目标。
- `ControlMission()`：
  - 按逻辑 Transform 的 InstanceID 做第二层去重，并输出 `[路径点去重]` 日志。

### 为什么这样改

- 旧代码忽略 `NavMesh.CalculatePath()` 的返回值和路径状态，失败时缓存 `{simPos}`，导致底盘实际不平移而机械臂直接求解远目标。
- 目标 Transform 常位于模型内部或离地，直接作为 NavMesh 终点不稳定；先在同高地面附近采样更符合底盘导航含义。
- 原模型和生成 Hull 都挂有高亮脚本，同一次射线点击会被两个 `Update()` 同时处理；Hull 应仅作为碰撞代理。

### 验证情况

- `git diff --check -- Assets/MissionController.cs Assets/SimulationPlatform/Scripts/Behaviour/ModelCollisionHighlighter.cs` 通过。
- `dotnet build Assembly-CSharp.csproj --no-restore` 未进入编译阶段：Unity 生成的
  `Temp/obj/Assembly-CSharp/project.assets.json` 不存在，报 `NETSDK1004`。
- 当前没有运行中的 Unity Editor，因此还不能用 Editor 自动脚本编译和实际 NavMesh/MuJoCo 运行验证。

### 当前是否完成

- 代码修改和静态差异检查已完成。
- 需要在 Unity Editor 中进行多目标运行验收。

### 还存在的问题

- `NavMesh.SamplePosition()` 的 `1.15m` 目标搜索半径沿用当前 `armReachDistance`；如果某些大型模型的可停靠边缘更远，会明确报告“目标附近没有可用 NavMesh 停靠点”，不会再原地误规划。
- 本次未修改 `Simulation.cs`、碰撞生成器、场景、视觉或外部 Python 的既有未提交改动。

### 下次继续开发从哪里开始

- 先查看 Unity 是否有 C# 编译错误。
- 选取两个真实不同的位置运行规划，检查 `[底盘预计算]` 中第二目标的 `移动量` 是否非零、路径状态是否为 `PathComplete`。
- 如果仍失败，根据日志中的起点采样、终点采样和失败原因调整 NavMesh 或停靠半径，而不是先改 IK。

### 需要在 Unity Editor 检查

- 同一次点击只应新增一个路径点，列表数量不应因 `_Hull_0` 再增加一次。
- 规划两个相距超过 `armReachDistance` 的目标，第二目标应显示非零底盘移动量和至少两个执行路径点。
- Scene 视图打开 `Show NavMesh`，确认白色全局路径在目标附近停下。
- 路径不可达时任务应停在 `Idle`，Console 明确打印失败原因，底盘不应执行原地伪路径。

## 2026-08-13 - 首目标底盘先小幅转向再转回的只读排查

### 本次任务目标

- 排查多点规划成功后，第一个目标执行时底盘先旋转、短距离前进、再转向主路径的原因。
- 本次不修改业务代码。

### 读取的关键文件

- `AGENTS.md`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`
- `Logs/Log_2026-08-13_20-11-19.log`
- `Assets/MissionController.cs`
- `Assets/ChassisController.cs`
- `Assets/RobotDiagnosticUI.cs`

### 排查结论

- 第一个目标的实际底盘起点为 `(0,0,0)`，NavMesh 起点采样为
  `(-0.021,0.083,0.164)`，水平偏移约 `0.165m`。
- 当前 `TryBuildChassisPath()` 同时把实际起点和 NavMesh 起点采样加入执行路径，因而
  第一个目标缓存了3个路径点：实际起点、采样起点、最终停靠点。
- 第一小段方向约为世界航向 `-7.3°`，从采样点到最终停靠点的主路径方向约为
  `72.7°`，方向相差约 `80°`。`ChassisController` 到达每个角点后都会切回
  `Rotating`，所以表现为先旋转和短移，再转回主方向继续前进。
- 第二个目标的实际起点 `(0.218,0,0.239)` 与采样点 `(0.218,0.083,0.239)` 的 XZ
  一致，去重后只有2个执行路径点，因此没有同样的小幅折返。
- 这不是 IK、机械臂动作或底盘执行器异常，而是上一轮新增的起点 NavMesh 采样点被
  当成独立执行角点造成的路径形状问题。

### 修改的文件

- 仅更新 `.codex/PROJECT_CONTEXT.md` 和 `.codex/WORKLOG.md` 记录结论。
- 未修改业务代码、场景或参数。

### 建议的下一步

- 推荐对小偏移起点采用“只用于 NavMesh 计算，不加入执行路径”的策略：执行路径从
  真实 `simPos` 直接接到 `navPath.corners[1]` 或截短后的首个主路径点。
- 增加起点采样偏移阈值；例如偏移在约 `0.25m` 内时跳过采样角点，偏移过大时明确
  报告底盘起点不在 NavMesh 附近，避免无条件穿越不可导航区域。
- 修改后验证第一个目标的 `执行路径点数` 从3变为2，并确认只旋转一次后沿主路径移动。

### 当前是否完成

- 原因已确认，尚未修改业务代码。

### 需要在 Unity Editor 检查

- 当前可在 Scene 视图查看第一条白色路径，应能看到原点到
  `(-0.021,0,0.164)` 再折向 `(0.218,0,0.239)` 的小折线。
- 后续修复后该折线应合并为从真实起点直接指向主路径/停靠点的一段。

## 2026-08-13 - 起点采样短折线修复与当日迁移清单

### 本次任务目标

- 修复首目标底盘先转向并短移到 NavMesh 起点采样，再转回主路径的问题。
- 整理今天所有有意修改的文件及跨版本移植顺序，避免与工作区其他未提交改动混淆。

### 修改的文件

- `Assets/MissionController.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`
- `.codex/PORTING_NOTES_2026-08-13.md`（新增）

### 具体修改

- `TryBuildChassisPath()` 增加 `0.25m` 起点采样水平偏差阈值。
- 偏差不超过阈值时，`sourceHit` 仍作为 `NavMesh.CalculatePath()` 的合法计算起点，
  但不再加入执行 `route`；执行路径从真实 `simPos` 直接连接
  `navPath.corners[1]` 及后续主路径。
- 偏差超过阈值时明确返回失败，避免底盘从明显不在 NavMesh 上的位置直接穿越到路径。
- `[底盘预计算]` 日志增加起点偏移和“采样点仅用于路径计算”说明。
- 新建当天迁移清单，区分 7 个功能代码/资源文件、3 个项目记录文件，以及当前工作区
  中不属于今天这批修复的脏文件；同时记录依赖关系、迁移顺序和验收标准。

### 静态验证

- `git diff --check -- Assets/MissionController.cs` 通过。
- 对今天涉及的功能文件和三份 `.codex` 记录执行 `git diff --check`，全部通过。
- `dotnet build Assembly-CSharp.csproj --no-restore` 未进入 C# 编译：Unity 当前没有生成
  `Temp/obj/Assembly-CSharp/project.assets.json`，报 `NETSDK1004`。这是临时工程依赖缺失，
  不是本次代码的编译错误证据。
- 当前没有运行中的 Unity Editor，仍需 Editor 完成脚本编译与运行验收。

### 需要在 Unity Editor 检查

- 重现原第一目标，日志中的起点偏移应约为 `0.165m`，并显示采样点仅用于路径计算。
- 第一目标的执行路径点数应从 3 降为 2；底盘应直接沿主路径运动，不再先走短折线。
- 第二目标原有完整路径、多目标 IK/BIT* 和 Hull 选点去重行为不应退化。

## 2026-08-13 - 鼠标悬停模型持续 NullReference 的只读排查

### 本次任务目标

- 排查鼠标移动到场景模型上时持续出现、但暂时不影响功能的
  `NullReferenceException`。
- 本次只确认原因，不修改业务代码。

### 读取的关键文件和证据

- `AGENTS.md`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`
- `Logs/Log_2026-08-13_20-31-58.log`
- `Logs/Log_2026-08-13_20-11-19.log`
- `Assets/SimulationPlatform/Scripts/Behaviour/ModelCollisionHighlighter.cs`
- `Assets/AutoColliderGen_Final.cs`
- `Assets/SimulationPlatform/Scripts/Function/Simulation.cs`
- `Assets/SimulationPlatform/Scripts/Tool/ModelTool.cs`

### 排查结论

- 最新日志中的160条异常全部落在
  `ModelCollisionHighlighter.SetModelOpacity()` 第179行；入口包括
  `OnMouseEnter()`、`OnMouseExit()`，以及另一高亮对象在 `Update()` 中取消旧高亮。
- `SetModelOpacity()` 第179行会遍历 `allRenderers`，该字段和 `propBlock` 只在
  `Start()` 中初始化。
- 碰撞生成器会在每个动态 Hull 上添加 `ModelCollisionHighlighter`；上一轮为解决重复
  选点，又让这些 Hull 组件在 `Awake()` 中执行 `enabled=false`。被禁用后 `Start()`
  不运行，所以这两个运行时字段保持为空。
- Hull 仍有 `MeshCollider`，Unity 的旧式鼠标消息仍可能调用其
  `OnMouseEnter/OnMouseExit`。脚本随后进入透明度逻辑并访问未初始化字段，形成持续异常。
- 嵌套的 `Update -> HighlightModel(false)` 调用栈是静态
  `currentHighlightedObject` 已被代理 Hull 写入后，原模型尝试取消它的高亮造成的次生
  异常；不是底盘、NavMesh、MuJoCo接触或材质资源本身为空。

### 推荐修复方向

- 首选：`AutoColliderGen_Final.CreateGeom()` 和
  `Simulation.CreateColliderObject()` 都不再给生成 Hull 添加
  `ModelCollisionHighlighter`。Hull 只保留碰撞/射线代理；原模型脚本现有的
  `hit.transform.IsChildOf(transform)` 已能识别其子级 Hull，并统一完成高亮和选点。
- 同时保留防御性初始化或代理早退，兼容旧保存数据中已经带有该组件的 Hull。
- 不推荐只在 `SetModelOpacity()` 判空后返回：这样虽然不报错，代理仍会抢占
  `currentHighlightedObject`，可能留下高亮状态和鼠标交互竞争。

### 修改情况与当前状态

- 仅更新 `.codex/PROJECT_CONTEXT.md`、`.codex/WORKLOG.md` 和
  `.codex/PORTING_NOTES_2026-08-13.md` 记录结论与迁移警告。
- 未修改 `Assets` 业务代码、场景、碰撞参数或模型。
- 根因已确认，等待用户授权后再实施最小修复。

### 修复后需要在 Unity Editor 检查

- 重新生成碰撞体和重新加载 `.collider.xml` 两条入口都要测试。
- 鼠标反复进入/离开原模型及彩色 Hull 区域，不应再出现
  `ModelCollisionHighlighter.SetModelOpacity` 异常。
- 模型仍应正常变色、点击只增加一个任务点，Hull 的 PhysX/MuJoCo碰撞能力保持不变。

## 2026-08-13 - 鼠标悬停 Hull 空引用修复

### 本次任务目标

- 按上一轮定位结果，消除鼠标进入/离开生成 Hull 时持续出现的
  `ModelCollisionHighlighter.SetModelOpacity()` 空引用。
- 保留原模型高亮、单次选点以及 Hull 的 PhysX/MuJoCo碰撞能力。

### 修改的文件

- `Assets/AutoColliderGen_Final.cs`
- `Assets/SimulationPlatform/Scripts/Function/Simulation.cs`
- `Assets/SimulationPlatform/Scripts/Behaviour/ModelCollisionHighlighter.cs`
- `.codex/PROJECT_CONTEXT.md`
- `.codex/WORKLOG.md`
- `.codex/PORTING_NOTES_2026-08-13.md`

### 具体修改及原因

- `AutoColliderGen_Final.CreateGeom()` 不再给新生成 Hull 添加
  `ModelCollisionHighlighter`；Hull 继续保留 MeshCollider、Rigidbody、MjGeom 和诊断显示。
- `Simulation.CreateColliderObject()` 同样移除保存碰撞体重载时的高亮组件创建，堵住另
  一条复发入口。
- `ModelCollisionHighlighter` 把 Renderer 数组和 `MaterialPropertyBlock` 的初始化提前到
  `Awake()`，并保留 `Start()` 的幂等调用。
- 对旧保存数据/场景中已带组件的 Hull，`Awake()`、`HighlightModel()`、
  `SelectModel()`、`OnMouseEnter()` 和 `OnMouseExit()` 都会识别为碰撞代理并早退；同时
  清理它可能占用的 `currentHighlightedObject/selectedObject` 静态引用。
- 不能只在 `SetModelOpacity()` 判空：那只会隐藏异常，代理仍可能抢占全局高亮状态。
  本次从组件创建和旧数据兼容两层消除竞争。

### 验证情况

- 两条 Hull 创建路径中已不存在 `AddComponent<ModelCollisionHighlighter>()`。
- 对三个业务脚本执行 `git diff --check` 通过。
- Unity 临时工程仍缺少 `Temp/obj/Assembly-CSharp/project.assets.json`，不能在当前终端执行
  有效的 `dotnet build --no-restore`；需要 Unity Editor 完成实际脚本编译。

### 当前状态与后续检查

- 代码修复和项目内记录已完成，等待 Unity 运行验收。
- 分别测试“现场重新生成碰撞体”和“退出后从 `.collider.xml` 重载碰撞体”。
- 鼠标反复经过原模型和 Hull 区域，Console 不应再出现第179行空引用；原模型仍应正常
  高亮，单击只新增一个任务点，碰撞测试仍应正常。

## 2026-08-13 - 三点任务持续无解日志分析（只读）

### 本次任务目标

- 分析三个目标点多次规划仍找不到解的原因，不修改业务代码或场景参数。

### 日志证据

- 检查 `Logs/Log_2026-08-13_21-02-14.log`，确认三次独立尝试分别发生在
  `21:09:37`、`21:14:03` 和 `21:30:23`。
- 三次结果完全一致：目标1成功；目标2从目标1停靠点
  `(0.179, 0.000, -0.728)` 开始，模型点为 `(0.975, 1.920, -0.024)`。
- 目标2水平距离为 `1.063m`，小于 `armReachDistance=1.150m`，现有底盘逻辑因此直接
  判定“已在机械臂工作半径内”，底盘保持原位，没有搜索更合适的站位或朝向。
- 目标2随后进行了六轴/升降轴和多个末端滚转角的完整 IK 重试，但三次稳定得到相同
  最优误差：`bestPosErr=0.01492m`、`bestRotErr=0.02640rad`。
- `RunScene` 的近似解上限为位置 `0.01m`、姿态 `0.03rad`：姿态误差已达标，但位置
  误差 `14.92mm` 超出 `10mm` 上限 `4.92mm`，所以 IK 未返回候选。
- BIT* 在取得 IK 候选前即终止，并未进入随机路径搜索；整个三点预计算随目标2失败而
  清空，所以日志中不存在“目标3/3”，第三个点实际上没有被求解。
- 三次都得到同一误差，说明这是当前底盘站位、目标高度和强制观察位姿共同造成的稳定
  可达性/验收边界问题；继续增加相同随机重试次数预计没有收益。
- 本次三个选择对象互不相同，任务点数量正常增加到3，未发现重复选点复发；本轮日志也
  未出现 `NullReferenceException`。

### 根因判断与后续方向

- 主要结构性原因是底盘预计算仅用水平半径判定机械臂可达，未用实际 IK 验证当前站位。
  第二点高度为 `1.920m`，且手动观察方向固定为 `(-1,0,0)`，运行时观察距离为
  `0.25m`；这些姿态约束下，上一目标留下的底盘位置/朝向处于 IK 可达边界之外。
- 首选修复方向：当前站位 IK 失败时，在目标周围搜索多个 NavMesh 备用站位和朝向，
  选取可解且余量较好的位置；并给 `1.15m` 名义半径增加舒适工作区余量。
- 可用于确认而非正式修复的测试：将第二点单独作为首点、调整点序，或临时关闭
  `enableLookAt`。若单独首点可解，则可进一步确认是多点间底盘站位继承问题。
- 把 `maxAcceptedPositionError` 从 `0.01` 临时调到略高于 `0.01492` 会让该近似解通过，
  但会牺牲定位精度，仅适合作为诊断，不建议作为首选正式修复。

### 修改情况

- 仅更新 `.codex/PROJECT_CONTEXT.md` 与 `.codex/WORKLOG.md`。
- 未修改 `Assets` 业务代码、场景、模型或规划参数。

## 2026-08-13 - 原第二点改为单点后的复测分析（只读）

### 本次任务目标

- 核对用户把上次第二点单独设为首点后仍无法求解的新日志，修正上一轮原因判断。

### 读取的关键文件

- `Logs/Log_2026-08-13_21-02-14.log`
- `Assets/MissionController.cs`
- `Assets/ArmController.cs`
- `Assets/MujocoStaticIKSolver.cs`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`

### 新日志事实

- `21:59:04` 只选择了 `1x.001`，任务数量为1；不存在重复选点或第三点干扰。
- 模型点为 `(0.975, 1.920, -0.024)`。底盘从原点开始，水平距离 `0.975m` 小于
  `armReachDistance=1.150m`，所以代码直接输出“底盘保持原位”，没有进行 NavMesh
  站位搜索。
- 实际交给 IK 的观察位姿为 `(0.725, 1.920, -0.024)`、旋转 `(0,90,0)`；这是手动
  观察向量 `(-1,0,0)` 和运行时 `0.25m` 观察距离形成的强制末端位姿。
- `q_start` 体检为有效；求解器依次尝试原姿态和 `±45/±90/±135/180°` roll，且每种
  姿态都先尝试六轴、再释放 `0~0.5m` 的升降轴，共最多320次求解。
- 最佳无碰撞候选误差为 `bestPosErr=0.03886m`、`bestRotErr=0.08360rad`；位置和姿态
  都超过场景允许的 `0.01m/0.03rad`，因此没有候选交给 BIT*。
- 同一目标在上一轮第一点停靠位 `(0.179,0,-0.728)` 曾达到
  `0.01492m/0.02640rad`。从原点反而变差，说明问题不是目标顺序本身，而是该固定观察
  位姿对底盘站位/相对方位高度敏感。
- 本次碰撞生成后机器人位移为0、PhysX穿透为0、MuJoCo初始仅有原有1组接触；没有证据
  表明生成凸包再次把机器人推开。

### 修正后的判断

- 已排除“必须先经过第一个点才失败”；该点在当前原点站位本身也没有可接受解。
- 底盘并非驱动失效，而是 `MissionController` 只看模型点水平半径后主动决定不移动。
- 当前日志只记录通过碰撞检查后的最佳候选；更接近的候选若因碰撞被丢弃不会留下统计，
  因而还不能仅凭现有日志断言是纯运动学不可达。最可能范围已收敛为：固定LookAt姿态在
  当前站位接近关节/奇异边界，或更优姿态会与机器人/支架碰撞。
- 下一步最小隔离测试应先保持单点：临时关闭 `enableLookAt` 验证纯位置IK；随后恢复
  LookAt，仅在不执行运动的前提下临时关闭 `checkCollision` 验证是否为碰撞过滤。两项
  结果可决定先改底盘站位搜索还是先查具体碰撞对。
- 正式修复仍应取消“进入名义半径就必定原地”的假设：先验证当前站位IK，失败后在目标
  周围 NavMesh 搜索多个位置和朝向，并以实际观察位姿、IK精度和碰撞余量共同评分。

### 修改情况

- 仅更新项目内 `.codex/PROJECT_CONTEXT.md` 与 `.codex/WORKLOG.md`。
- 未修改业务代码、场景、模型或规划参数。

## 2026-08-14 - 关闭固定方向后的多次成功复核（只读）

### 本次任务目标

- 核对同一目标关闭方向约束后的多次实测，最终确认此前IK失败的决定因素。

### 读取的关键文件

- `Logs/Log_2026-08-14_09-25-24.log`
- `Assets/ArmController.cs`
- `Assets/MujocoStaticIKSolver.cs`
- `Assets/MissionController.cs`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`

### 实测结果

- 三次任务均为同一单点 `1x.001`，模型点仍为 `(0.975,1.920,-0.024)`，底盘仍因水平
  距离 `0.975m < 1.15m` 保持原点不动。
- 唯一关键变化是日志中的目标旋转从固定测试时的 `(0,90,0)` 变为 `None`。
- 三次均返回3个去重、通过碰撞检查的IK候选，并完成BIT*与整项任务；其中两次候选1
  可直接连接，另一次BIT*搜索5次后成功。
- 最佳位置误差分别约为 `0.86mm`、`0.77mm`、`0.86mm`，其余返回候选也在
  `0.84~0.99mm` 范围，均达到场景严格 `1mm` 收敛阈值。
- 所有成功候选的升降轴值均为 `0.0000m`，说明该目标不需要升降缸即可由六轴到达。
- 相同碰撞体和开启的IK碰撞检查下仍稳定成功，因此此前失败不是目标位置不可达、升降
  轴故障、底盘驱动失效或场景凸包阻挡，而是完整末端方向约束造成。

### 根因与推荐正式方案

- `CalculateObservationPose()` 在手动方向 `(-1,0,0)` 下生成固定前向，并构造完整
  Quaternion；IK同时约束末端前向轴和上向轴。目标点的位置有大量可行解，但强制
  `(0,90,0)` 后这些解会落入关节/奇异或碰撞边界。
- 当前 `rollFallback` 只是按 `±45/±90/±135/180°` 选择若干完整姿态重新求解；它没有
  真正把绕观察轴的roll变成连续自由度，也不会改变不可行的接近方向。
- 若现场任务仍需要相机/工具朝向目标，不建议永久关闭 `enableLookAt`。首选正式方案是
  新增“指向型IK”：只约束末端前向轴指向目标，放开上向轴/roll；若仍失败，再搜索邻近
  观察方向或备用底盘站位。完全位置模式只作为明确可配置的最后降级方案并输出警告。

### 修改情况与后续检查

- 本轮仅更新项目内 `.codex/PROJECT_CONTEXT.md` 与 `.codex/WORKLOG.md`。
- 未修改业务代码、场景或参数。
- 若用户授权实施，下一步应先修改IK姿态误差维度和候选评分，保留现有完整姿态模式作
  可选项，再用当前单点及原三点任务回归验证。

## 2026-08-14 - 现有“指向型IK”基础与版本历史核对（只读）

### 本次任务目标

- 核对用户记忆中已经实现过的“末端朝向目标但放开自身滚转”功能，判断现有代码距离
  正式 DirectionOnly 模式还差什么。

### 读取与对比

- `Assets/RobotData.cs`
- `Assets/ArmController.cs`
- `Assets/MujocoStaticIKSolver.cs`
- `Assets/BITStarPlanner.cs`
- `v1.2`、`v1.4`、`v1.5` 对上述文件的 Git 历史与 `git blame`

### 已经具备的部分

- `v1.2` 已有 `enableLookAt`、`faceAxis`、手动观察向量以及
  `CalculateObservationPose()`，能够生成“末端指定轴朝向目标”的观察位置和Quaternion。
- IK已有 `rotWeight`、角速度Jacobian、位置/姿态联合DLS，以及带姿态的BIT*入口。
- `v1.4` 提交 `2deef7d (SoftWare1.4)` 新增 `enableRollFallback` 和
  `rollFallbackSteps`；原始完整姿态失败后，会保持观察前向并尝试
  `±45/±90/±135/180°` 的不同roll。`v1.5`继续保留该实现。

### 为什么还不是真正的DirectionOnly

- `BuildRotationAttempts()` 只是生成8个离散的完整Quaternion目标。
- `RunDampedLeastSquares()` 对每个目标同时计算末端前向轴误差和上向轴误差，再把二者
  相加形成3维旋转误差；因此选定某个roll后，上向轴依然被锁定。
- 换句话说，现有功能是“枚举几个可能的完整姿态”，不是“只约束观察轴，roll作为连续
  自由度由求解器自行选择”。当前高位点在全部离散姿态下失败，正好暴露了该差别。

### 推荐复用方式

- 保留现有观察位置、`faceAxis`、BIT*接口、候选/碰撞检查和FullPose逻辑。
- 增加明确的姿态模式：`PositionOnly / DirectionOnly / FullPose`；默认建议
  `DirectionOnly`。
- DirectionOnly只使用末端前向轴与目标观察方向的叉积作为姿态误差，不再加入上向轴
  误差；roll fallback在该模式下无需执行。
- 验收应至少覆盖当前高位单点、原三点顺序、碰撞检查开启、升降轴与底盘保持原配置，
  并核对末端前向夹角而不是完整Quaternion误差。

### 修改情况

- 仅更新项目内 `.codex/PROJECT_CONTEXT.md` 与 `.codex/WORKLOG.md`。
- 未修改业务代码、场景、Prefab或规划参数。

## 2026-08-14 - 实现真正的 DirectionOnly 指向型 IK

### 本次任务目标

- 按用户确认的第二种方案，将“末端前向指向目标、绕前向轴 roll 连续自由”正式实现，
  同时保留纯位置和完整姿态模式。

### 代码与场景修改

- `Assets/MujocoStaticIKSolver.cs`
  - 新增 `PositionOnly / DirectionOnly / FullPose` 三种 `OrientationConstraintMode`。
  - `DirectionOnly` 使用末端 Site 的 Z 前向轴与目标前向轴之间的最短轴角误差，不再加入
    Up 轴误差；对正反向恰好相反的180度情况使用稳定垂直轴，避免叉积为零被误判成功。
  - 对角速度 Jacobian 应用 `P = I - ff^T` 投影，移除绕当前前向轴的分量，使 roll 真正
    成为求解零空间中的连续自由度，而不是仍被隐式压成固定值。
  - `FullPose` 保持原有前向+上向完整姿态约束和离散 roll fallback；`DirectionOnly` 不再
    进行无意义的离散 roll 枚举。
  - 无目标 Quaternion、`rotWeight` 为零时仍自动退化为 `PositionOnly`，保持既有无姿态
    调用接口兼容；新增 `[IK姿态]` 日志输出实际生效模式。
- `Assets/SimulationPlatform/Scenes/RunScene.unity`
  - 正式运行求解器设置 `orientationConstraintMode = 1`（DirectionOnly）。
  - 将上一轮纯位置隔离测试留下的 `enableLookAt = 0` 恢复为 `1`，让规划入口继续生成
    指向目标的 Quaternion，再由 DirectionOnly 只取其中前向方向。
  - 场景本来还包含用户其他未提交修改；本轮只新增/修改上述两个精确字段，没有清理或
    替换其他场景差异。

### 验证

- 首次 `dotnet build "My project21.5.sln" --no-restore` 因 Unity `Temp/obj` 中缺少
  `project.assets.json` 未进入源码编译；随后普通 build 重建临时依赖清单。
- 编译发现并修正一次 `[Header]` 放在枚举而非字段上的标注错误。
- 最终执行 `dotnet build "My project21.5.sln" --no-restore` 成功：0 error，17项均为
  项目原有 warning。
- 尚需用户在 Unity 中对当前高位单点和原三点任务做运行回归，日志应出现
  `[IK姿态] mode=DirectionOnly`；同时观察末端前向是否指向目标、roll 是否能选择自然
  关节姿态、碰撞检查是否继续通过。

## 2026-08-14 - DirectionOnly 首次运行仍无解分析（只读）

### 本次任务目标

- 核对 DirectionOnly 上线后的首次实测，确认新模式是否真正生效，以及失败位于哪一层。

### 读取的关键文件

- `Logs/Log_2026-08-14_09-51-47.log`
- `Assets/MujocoStaticIKSolver.cs`
- `Assets/MissionController.cs`
- `Assets/ArmController.cs`
- `Assets/RobotData.cs`
- `Assets/BITStarPlanner.cs`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`

### 日志事实

- 两次单点任务均明确输出
  `[IK姿态] mode=DirectionOnly, targetRotation=True, rotWeight=0.100, rollFallback=False`，
  说明新脚本和场景配置已经生效，不是 Unity 没有重新加载修改。
- 目标仍是模型点 `(0.975,1.920,-0.024)`；实际观察位置为
  `(0.725,1.920,-0.024)`、目标旋转 `(0,90,0)`，即末端 Z 前向轴必须沿 Unity `+X`
  水平指向模型。
- 底盘仍因模型点水平距离 `0.975m < armReachDistance 1.15m` 保持原点，没有搜索备用
  站位或朝向。
- 两次 DirectionOnly 都先运行六轴、再释放升降轴，最终得到完全相同的最佳无碰撞候选：
  `bestPosErr=0.03178m`、`bestRotErr=0.06950rad`（约3.98度）。
- 场景近似验收上限仍是位置 `0.01m`、方向 `0.03rad`（约1.72度），因此该候选同时
  超出位置和方向阈值，在 BIT* 随机路径搜索开始前被拒绝。
- 相比旧 FullPose 单点结果 `0.03886m / 0.08360rad`，释放 roll 后位置和方向误差都
  有约17~18%的改善，但不足以达到验收范围；这证明旧 Up/roll 约束确实是一部分负担，
  但固定 `+X` 接近方向本身仍是主要约束。
- 同一点 PositionOnly 已实测可达到约 `0.77~0.99mm` 且升降轴为0，因此目标位置、底盘
  驱动和升降轴本身没有故障。

### 当前判断与下一步

- 失败层位于 DirectionOnly IK/候选验收，不是 BIT* 路径搜索失败。
- 当前 `bestObserved` 只统计通过最终碰撞检查的候选；日志尚未记录碰撞拒绝数量、碰撞前
  最优误差、失败候选 qpos/关节限位和最终前向，因此还不能区分：精确 `+X` 方向确实
  不可达、DLS陷入局部极小值，或更精确候选被碰撞过滤。
- 不建议只增加相同随机重试次数，也不建议直接放大位置误差上限到31.78mm。
- 推荐下一步先补失败候选诊断；若确认是数值局部极小，采用 PositionOnly 可行解预热后
  再执行位置优先 DirectionOnly；若确认精确方向几何不可达，再由用户确认是否接受约
  5度的方向锥容差，或改为搜索备用底盘站位/接近方向。

### 修改情况

- 本轮未修改业务代码、场景或参数。
- 仅更新项目内 `.codex/WORKLOG.md` 与 `.codex/PROJECT_CONTEXT.md`。

## 2026-08-14 - 后续 IK 方案含义说明（只读）

### 本次任务目标

- 向用户详细解释“PositionOnly 可行解预热 → 位置优先 DirectionOnly 精化”、失败诊断、
  5度方向锥和备用底盘站位分别解决什么问题，以及它们是否会降低精度。

### 说明要点

- 预热不是最终取消方向，而是先用已验证可达的纯位置解作为 DirectionOnly 的初始关节
  姿态，避免从默认/随机姿态同时追位置和方向而陷入局部极小。
- 位置优先表示把末端位置作为一级硬任务，方向只在不破坏位置精度的关节零空间中继续
  优化；这与当前把位置和方向加权折中不同，不需要放大10mm位置验收阈值。
- 补充诊断用于区分局部极小、关节限位、碰撞过滤和真实几何不可达，避免盲目修改权重。
- 约5度方向锥会真实降低方向精度，只是后备方案；备用底盘站位不降低末端精度，但会
  增加底盘搜索和运动。

### 修改情况

- 未修改业务代码、场景或参数；仅补充本项目工作记录。

## 2026-08-14 - PositionOnly 预热与位置优先 DirectionOnly 实现

### 本次任务目标

- 在不放宽位置、方向和碰撞验收标准的前提下，实现
  `PositionOnly 可行解预热 → 位置优先 DirectionOnly 精化`，并补齐失败候选诊断。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/MujocoStaticIKSolver.cs`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`

### 修改的业务文件

- `Assets/MujocoStaticIKSolver.cs`

### 具体修改

- DirectionOnly每个默认/随机候选先运行一次内部 PositionOnly DLS，得到已经靠近目标位置
  的关节构型，再从该状态精化方向；中间状态只写入临时 MuJoCo 状态，候选结束后仍由
  原有快照恢复，不会在 Game 画面执行，也不会下发给真实机器人。
- 新增 `enablePositionWarmStart=true`、`enablePositionPriorityDirectionSolve=true` 和
  `positionWarmStartMaxIterations=2000` 三个可回退配置；只影响DirectionOnly。
- DirectionOnly精化改用分层加权DLS：先计算位置一级任务；构造
  `N = I - Jp#Jp` 位置零空间；方向二级任务只通过 `JdN` 使用剩余自由度，并补偿一级
  位置步对方向的瞬时影响。
- DirectionOnly阶段不再叠加原有rest pose偏置，避免未投影的舒适姿态偏置重新破坏位置
  一级任务；PositionOnly和FullPose原路径保留。
- 候选先捕获数值结果、再执行碰撞检查，分别统计碰撞前最佳候选和通过碰撞后的最佳候选；
  不会让碰撞候选进入accepted列表。
- 新增诊断：
  - `[IK预热汇总]`：预热次数、严格收敛次数、最佳位置误差、分层开关；
  - `[IK碰撞汇总]`：计算候选数、碰撞拒绝数和通过数；
  - `[IK失败诊断]`：预热状态及候选来源；
  - `[IK方向诊断]`：目标/实际前向和夹角；
  - `[IK关节限位]`：各执行关节值、范围、最近限位余量；
  - `[IK碰撞候选]`：最深穿透、Geom ID及通过托管MjGeom解析的名称。
- 失败碰撞名称仍不调用有原生字符串所有权风险的 `mj_id2name`。
- 将旧的“每个随机候选都打印初始坐标”压缩为每轮首个候选打印，避免诊断刷屏。

### 保持不变的内容

- 本轮未修改 `RunScene.unity`；正式场景仍为 DirectionOnly、`enableLookAt=true`。
- `maxAcceptedPositionError=0.01m`、`maxAcceptedRotationError=0.03rad`、
  `checkCollision=true` 均未放宽。
- 未启用5度方向锥，未修改底盘站位搜索，也未改 BIT*、MissionController 或真实机器人
  下发逻辑。

### 验证

- `dotnet build "My project21.5.sln" --no-restore` 成功：0 error；17项均为项目原有
  warning。
- `MujocoStaticIKSolver.cs` 保持原CRLF格式，并通过带 `cr-at-eol` 的 diff whitespace检查。
- 尚需 Unity 运行回归当前高位单点。先确认 `[IK预热汇总]` 中存在严格收敛的约1mm
  PositionOnly预热，再查看最终是否返回候选；若仍失败，把新的方向、限位和碰撞诊断
  作为决定备用底盘站位或方向锥的依据。

### 当前状态

- 代码实现和静态编译已完成，等待 Unity 场景运行验收。

## 2026-08-14 - 分层 DirectionOnly 三次运行复测分析（只读）

### 本次任务目标

- 核对用户在启用 PositionOnly 预热和位置优先 DirectionOnly 后的多次失败日志，判断
  新实现是否生效，以及失败是否来自位置、碰撞、关节限位或固定方向约束。

### 日志证据

- 检查 `Logs/Log_2026-08-14_10-35-19.log`，其中包含 10:35:42、10:35:52、
  10:36:26 三次独立单点规划。
- 三次均为 `mode=DirectionOnly`，预热分别严格收敛 30/40、30/40、29/40；最佳预热
  位置误差为 `0.73~0.81mm`，且 `hierarchical=True`，说明新代码和两个关键开关确实
  已生效。
- 三次最终最佳无碰撞候选完全一致：位置误差 `2.90mm`，满足现有 `10mm` 近似验收
  上限；方向误差 `0.20826rad = 11.933°`，明显超过 `0.03rad = 1.719°` 上限，故在
  BIT* 路径搜索开始前由 IK 验收拒绝。
- 每轮40个候选中分别有24、18、25个被碰撞检查拒绝，但全局最优候选本身通过碰撞检查；
  因而当前失败不是碰撞过滤掉了更优候选。
- 六个转动关节均不接近限位；只有升降缸 `joint10=0m` 位于下限。求解器已先做不允许
  升降缸参与的六轴阶段，再释放升降缸，两阶段都未满足方向，因此不能把失败简单归因于
  升降缸下限。
- 底盘因目标模型点水平距离 `0.975m < 1.15m` 保持原位，没有搜索其他站位。

### 当前结论

- 分层求解把位置从旧 DirectionOnly 的 `31.78mm` 改善到 `2.90mm`，证明“先保证位置”
  已按预期工作；代价是当前固定站位下方向稳定停在约 `11.93°` 的残差平台。
- 位置可达、碰撞过滤和转动关节限位已基本排除。剩余主要可能性是：当前底盘站位下精确
  Unity `+X` 接近方向不在该末端点的可达方向集合内，或零空间精化在该构型附近进入稳定
  局部极小/奇异位形。
- 40次候选、约30次成功位置预热仍反复得到同一最佳方向残差，继续单纯增加相同随机重试
  次数的收益很低。
- 当前残差约 `11.93°`，所以直接采用先前讨论的 `5°` 方向锥仍不足以接纳这个候选；更稳妥
  的下一步是先做固定位置的方向可行性扫描，并让底盘在少量备用站位/朝向上重算，以区分
  真正几何不可达和现有零空间算法局部极小，同时保持现有方向精度要求。

### 修改情况

- 本轮未修改业务代码、场景或求解参数。
- 仅更新项目内诊断记录和迁移说明。

## 2026-08-14 - 以相机可见性为目标的方向锥方案确认（只读）

### 本次任务目标

- 根据用户“只要相机能看到接头即可”的任务要求，评估是否可用更大的DirectionOnly方向锥
  替代备用底盘站位搜索，并给出具体建议值和修改边界。

### 检查结果与建议

- 当前真实视频链路使用 `ExternalCode/realsense_image_server.py` 获取RealSense彩色图，历史
  运行日志确认分辨率为1280x720；RunScene内名为`fixed`/`track`的Unity Camera不是这一路
  真实相机画面，不能用其FOV代替RealSense视场。
- 本轮尝试只读查询在线RealSense的真实内参/FOV，但设备访问未获授权，因此没有假定具体
  相机型号或把Unity Camera参数当成硬件参数。
- 当前最佳DirectionOnly方向残差为11.933度。建议第一档采用“半角15度”的方向锥
  （完整锥角30度，弧度约0.261799），比当前候选留约3度余量；不建议一开始直接放到20度
  以上，避免接头落在画面边缘且受安装偏差影响后离开有效识别区。
- 实现时应只放宽DirectionOnly的最终近似验收上限；保持位置10mm、碰撞检查、方向优化
  权重和严格收敛阈值不变。这样求解器仍会在候选中优先选择方向误差更小的解，只在没有
  严格方向解时接纳15度锥内的候选。
- “夹角小于相机半视场”只保证理论上可能入画，不自动保证目标未遮挡、尺寸足够或视觉模型
  能识别。Unity复测时需要打开真实现场视频，确认接头位于画面中部而非刚好贴边；真机执行
  前仍需低速/仿真验证。

### 修改情况

- 本轮未修改业务代码或场景参数，只确认推荐方案并更新项目记录。

## 2026-08-14 - DirectionOnly角度误差几何含义说明（只读）

### 本次任务目标

- 解释方向误差是“末端到达观察点后的姿态误差”，还是“末端位置可以落在锥形区域”，并
  对照当前ArmController和IK代码明确观察点、接头和相机视线的关系。

### 代码链路与结论

- `ArmController.CalculateObservationPose()` 先根据接头位置、机器人位置和
  `observationDistance` 计算观察点：`p = target + dir * observationDistance`；当前复现
  日志中接头约为 `(0.975,1.920,-0.024)`，IK观察点约为
  `(0.725,1.920,-0.024)`，两者相距约0.25m。
- 同一方法用 `Quaternion.LookRotation(target - p)` 生成从观察点精确指向接头的理想朝向；
  当前 `faceAxis=(0,0,1)`，因此DirectionOnly比较的是`tip`的Z前向轴和这条理想视线。
- IK位置误差与方向误差独立计算：位置误差是实际`tip`位置到固定观察点`p`的欧氏距离；
  方向误差通过`Vector3.Angle(actualForward,targetForward)`等价的轴角计算得到。
- 所谓“半角15度方向锥”的锥顶在实际末端/相机附近，中心轴是“观察点→接头”的理想方向；
  被放宽的是前向向量可以在锥内偏转，不是末端位置可以在锥形体积内任意移动。末端位置
  仍需满足现有10mm上限（当前候选为2.90mm）。
- 接纳15度方向误差不代表实际光轴仍精确穿过接头，而是接头相对理想光轴最多可能偏约
  15度。若相机光心/光轴与`tip`完全一致，0.25m距离下11.933度约对应画面目标相对中心线
  5.3cm，15度约对应6.7cm；真实安装偏置会改变该数值。
- 当前代码没有把RealSense外参显式纳入IK；只有在真实相机光轴与`tip` Z轴已经通过机械
  安装或标定对齐时，IK的方向角才能直接等价为接头在真实相机画面中的离轴角。上线前仍
  应用现场视频确认。

### 修改情况

- 本轮未修改业务代码或场景参数，只补充几何定义和验证边界。

## 2026-08-14 - RunScene DirectionOnly方向锥放宽至半角15度

### 本次任务目标

- 按用户确认，将正式RunScene的DirectionOnly最终方向近似验收范围改为半角15度，使当前
  11.933度方向残差、2.90mm位置误差的无碰撞候选可以进入后续BIT*规划。

### 读取的关键文件

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `Assets/MujocoStaticIKSolver.cs`
- `Assets/ArmController.cs`
- `Assets/MissionController.cs`
- `Assets/SimulationPlatform/Scenes/RunScene.unity`

### 修改的业务文件

- `Assets/SimulationPlatform/Scenes/RunScene.unity`

### 具体修改

- 仅将RunScene中`MujocoStaticIKSolver.maxAcceptedRotationError`从`0.03rad`
  （约1.719度）改为`0.2617994rad`（15度）。
- 未修改`stopRotThreshold=0.005rad`、`rotWeight=0.1`或DirectionOnly分层求解过程，因此
  求解器仍继续优化方向并按现有评分选择误差更小的候选；15度只作为严格收敛失败后的最终
  近似验收上限。
- 未修改`maxAcceptedPositionError=0.01m`、`checkCollision=true`、接头观察距离、底盘
  搜索、BIT*路径规划或真实机器人下发逻辑。
- 本次只修改场景YAML中的一个现有标量，未覆盖RunScene内其他未提交修改。

### 验证与待测

- 文本检查确认RunScene现在保存`maxAcceptedRotationError: 0.2617994`，换算为15度。
- 本次没有修改C#，无需新增编译依赖；仍需用户在Unity中重新运行此前单点，确认IK返回
  候选并开始BIT*规划，然后打开真实现场视频检查接头是否位于可稳定识别区域。
- 真机执行前应先在仿真/低速条件验证；如果日志方向误差超过15度仍会按预期拒绝。

### 当前状态

- 场景参数修改完成，等待Unity运行回归。

## 2026-08-19 - SoftWare1.7 发布及 GitHub Release 流程固化

### 本次任务目标

- 将 `My project21.5` 中除已忽略大型资源外的当前改动发布为 `SoftWare1.7 / v1.7`。
- 在 GitHub 上为 `v1.7` 创建包含更新内容和验证结果的正式 Release。
- 将本次操作整理为后续版本可重复使用的发布流程。

### 读取和检查的关键内容

- `AGENTS.md`
- `.codex/WORKLOG.md`
- `.codex/PROJECT_CONTEXT.md`
- `.gitignore`
- `ProjectSettings/ProjectSettings.asset`
- Git 暂存区、分支、标签和远程跟踪状态

### 发布范围与大文件处理

- 用户确认本次上传整个非忽略工作区，共24个文件，提交统计为6687行新增、469行删除。
- 已确认以下大型资源未被Git跟踪，并继续由`.gitignore`排除：
  - `Assets/dipan2.fbx`（约186MB）；
  - `Assets/微软雅黑 SDF.asset`（约135MB）；
  - `Assets/机舱.fbx`（约102MB）。
- 暂存区中最大的文件为 `Assets/SimulationPlatform/Scenes/RunScene.unity`，约3.56MB，
  其余待提交文件均低于GitHub单文件限制。

### 版本和编译验证

- 将 `ProjectSettings/ProjectSettings.asset` 中 `bundleVersion` 从 `1.6.0` 更新为
  `1.7.0`；旧值来自2026-07-24的 `SoftWare1.6` 提交 `bae44a7`。
- 执行 `dotnet build "My project21.5.sln" --no-restore` 成功：0错误、26个既有警告。
- 编译警告主要来自旧API、隐藏继承成员、未使用字段、未等待异步调用和序列化状态字段，
  未阻止本次发布。

### Git 发布结果

- 发布分支：`release/software-v1.0`。
- 发布提交：`dad2be7521a875e0b9c6cdd6f1058dc70ba9b9c3`，提交说明 `SoftWare1.7`。
- 分支已从远程提交 `bae44a7` 推进到 `dad2be7` 并成功推送到
  `origin/release/software-v1.0`。
- 创建并推送带注释标签 `v1.7`。
- 最终 `HEAD`、`release/software-v1.0`、`origin/release/software-v1.0` 和 `v1.7`
  均指向 `dad2be7`，发布后的工作区为干净状态。

### GitHub Release

- 用户已在 GitHub `Releases` 中选择已有标签 `v1.7`，发布 `SoftWare1.7` Release。
- Release 内容按“新增功能、功能优化、工程调整、编译验证、注意事项”分节，包含内部
  版本号 `1.7.0` 和本次0错误、26警告的编译结果。
- GitHub Release 是面向使用者的版本说明；Git标签用于固定提交，二者不是同一个对象。

### 后续标准流程

1. 保存Unity场景并更新 `bundleVersion`。
2. `git fetch origin` 后用 `git status -sb` 检查本地与远程关系。
3. 确认提交范围和大文件排除规则；仅在整个非忽略工作区都属于本次发布时使用
   `git add -A`。
4. 用 `git --no-pager diff --cached --stat` 检查暂存内容，并完成编译验证。
5. `git commit` 后先推送发布分支，再创建并单独推送带注释版本标签。
6. 用 `git status -sb`、`git log -1 --decorate` 确认本地、远程和标签一致。
7. 在GitHub上基于该标签创建Release并填写更新说明。
8. 从下一个版本起，建议在打标签前同步更新仓库根目录 `CHANGELOG.md`，长期保留版本历史。

### 修改情况与当前状态

- 本轮仅更新 `.codex/WORKLOG.md` 和 `.codex/PROJECT_CONTEXT.md`，没有修改业务代码、
  Unity场景、Prefab或运行参数。
- `SoftWare1.7 / v1.7` 分支、标签及GitHub Release均已完成；本次新增的记录尚需另行提交
  才会同步到GitHub。

## 2026-08-19 - 伍老师21.4改动深度对比与第一批集成

### 本次任务目标

- 以已发布的21.5/v1.7为基线，深度对比`My project21.4-wulaoshi`，处理7月23日反馈的
  三类问题：视角和替换接头保存、替换后旧目标点残留、场景模型界面缺少网格切割。
- 不整目录覆盖、不回退21.5现有的IK、NavMesh、碰撞体诊断、视觉和真机控制改动。

### 对比结论

- 伍老师目录与21.5从较早历史独立演进，不能用普通快进合并；其工作区显示的243个修改
  文件经忽略行尾差异后均为0行真实修改，属于CRLF/LF噪声，真实功能改动都在提交历史中。
- 与本次反馈直接相关的提交为：`fae2e2e`（视角保存）、`dc4bcd5`（替换时清理旧选择）、
  `b820a07`（替换模型命名回退）、`4c26960`（替换记录回填和恢复）、`03c9c77`
  （MainScene网格切割入口）。
- 未整包移植`46a6269`的场景管理界面重排、`872ba48`的面板生命周期改动、`8f36012`的
  调试立方体/材质，以及`fae2e2e`中把项目记录上限从50改成1的无关变更。
- `9d35a04`的目标点持久化没有进入本批：原实现不能可靠恢复红色高亮，保存的点位语义和
  路径标记不完全一致，同名/替换兄弟节点也可能匹配错误。本批只修复反馈明确要求的
  “替换后旧接头仍作为隐藏目标参与规划”。

### 修改的业务文件

- `Assets/SimulationPlatform/Scripts/Behaviour/CameraController.cs`
- `Assets/SimulationPlatform/Scripts/Behaviour/ModelCollisionHighlighter.cs`
- `Assets/SimulationPlatform/Scripts/Function/ModelImport.cs`
- `Assets/SimulationPlatform/Scripts/Function/Simulation.cs`
- `Assets/SimulationPlatform/Scripts/Model/ProjectRecord.cs`
- `Assets/SimulationPlatform/Scripts/Model/SimulationParam.cs`
- `Assets/SimulationPlatform/Scenes/MainScene.unity`

### 具体集成内容

- `CameraController`新增受控视角状态读写，保存水平角、垂直角、缩放距离和平移偏移；
  项目保存时同时写入`ProjectRecord`兼容字段和`SimulationParam`统一字段，加载模型和
  自动取景完成后在帧末恢复视角，兼容伍老师版本已生成的XML。
- 项目记录加载时真正回填`Replaces`，模型加载后按层级索引定位原接头、按JointId加载
  对应GLB并逐条重放替换；全部完成后刷新替换记录列表、恢复视角并重建运行时NavMesh。
- 替换接头前通过21.5现有的“逻辑选择目标”解析清除高亮、静态目标列表和
  `PathPointManager`标记，保留21.5对自动生成`_MjRoot/_Hull_`碰撞代理的去重逻辑；
  替换模型缺少名称时使用“替换接头”回退名。
- `ModelImport`等待派生类`OnModelLoaded()`异步初始化完成，并在故障时终止后续初始化，
  避免恢复任务与模型基础组件创建相互抢跑。
- 仅在`MainScene`补充并绑定`ColliderBtn`，按钮文字为“网格切割”，放在保存按钮下方；
  继续复用21.5现有`SceneEdit.OnColliderBtnClick()`和`AutoColliderGen_Final`，未覆盖整场景。

### 验证

- `dotnet build "My project21.5.sln" --no-restore -v:minimal`成功：0错误、25个既有警告。
- `git -c core.whitespace=cr-at-eol diff --check`通过。
- MainScene新增的9个Unity YAML fileID均唯一，按钮、文字、父子RectTransform和
  `SceneEdit.ColliderBtn`引用已静态核对。
- 当前无法用命令行替代Unity运行态交互测试；仍需在Unity中依次验证：保存后改变视角并
  重新进入、保存替换接头后重新进入、替换已选目标后立即规划、MainScene点击网格切割。

### 分支与当前状态

- 集成在本地分支`integration/wulaoshi-21.4`进行，基点为`90e425b`；未提交、未推送，
  不会改变已发布的`v1.7`标签。

## 2026-08-27 - 切割碰撞网格持久化与自动恢复

### 本次任务目标

- 让场景模型切割得到的碰撞网格在切割完成后立即保存，重新进入场景编辑或仿真时自动
  恢复，不再要求每次启动后重新执行耗时切割。
- 保持21.5/v1.8现有场景结构和生成器参数，不覆盖Unity场景YAML。

### 根因分析

- 项目原本已经有`.collider.xml` sidecar格式和部分读写代码，但链路没有真正闭合。
- `AutoColliderGen_Final`在默认`visualizeColliders=false`时不会给Hull创建`MeshFilter`；旧
  `SceneEdit`却只从`MeshFilter`提取，可能把原始显示网格当成切割结果保存。真正生成的
  Hull位于`MeshCollider.sharedMesh`。
- 切割按钮只更新内存缓存，必须再点一次“保存场景”才写盘，用户退出时容易丢失结果。
- 场景编辑重新打开后只读取XML到缓存，没有把网格重建进模型；仿真恢复代码还会给Hull
  设置项目中不存在的`VHACD` Tag，Unity会抛出异常并中断恢复。

### 实现内容

- 在`feature/collider-persistence`分支修改：
  - `Assets/SimulationPlatform/Scripts/Function/SceneEdit.cs`
  - `Assets/SimulationPlatform/Scripts/Function/Simulation.cs`
  - `Assets/SimulationPlatform/Scripts/Manage/ColliderManager.cs`
- `SceneEdit`现在从每个`_MjRoot`下的`MeshCollider.sharedMesh`提取真实切割结果，切割成功
  后立即写入GLB同目录、同基础文件名的`.collider.xml`。
- 场景编辑模型实例化完成后会自动读取并重建保存的`MjBody/MjGeom/MeshCollider`；仿真页
  也改为调用同一套`ColliderManager.ApplyColliderData()`，避免两份恢复逻辑继续分叉。
- 恢复前会清理模型下已有`_MjRoot`，找不到已保存的父层级路径时跳过并记录警告，不凭空
  创建错误层级；所有恢复节点先在禁用状态创建，完成后同一帧启用。
- 不再设置不存在的`VHACD` Tag；凸包身份继续由XML中的`IsVHACD`和`_Hull_`命名保存。
- 新导入/替换模型如果还未保存到当前Scene目录，切割按钮会要求先保存，防止把新模型的
  碰撞数据误写到旧GLB旁。复制成功后同步`modelFilePath`，也避免同一模型被重复复制。
- 浮点网格数据统一使用InvariantCulture往返序列化，并支持超过65535顶点的UInt32索引。
- 保存采用同目录临时文件加原子替换；序列化过程中即使退出，也不会先截断旧的可用XML。

### 验证

- `git -c core.whitespace=cr-at-eol diff --check`通过。
- 使用Unity 2022.3.62f2c1批处理模式实际导入并编译项目两次，最终退出码0，无C#编译
  错误。日志仍有项目既有的过时API、隐藏基类`Start()`和未使用字段等警告。
- 普通`dotnet build --no-restore`最初因Unity生成的`Temp/obj/*/project.assets.json`缺失
  无法执行；启动Unity重新导入后已由Unity自身编译器完成更贴近运行环境的验证。
- 尚需在Unity交互界面完成运行回归：保存场景后切割，确认XML生成；退出再进入场景编辑
  确认无需切割即可出现同数量`_MjRoot/_Hull_`；进入仿真确认碰撞和路径规划正常；再次
  切割确认旧根节点被替换而非重复叠加。

### 当前状态

- 功能代码与项目记录均保存在本地`feature/collider-persistence`分支，尚未提交、未合并、
  未推送；`release/software-v1.0`和`v1.8`未被改变。

### 运行日志复查后的根因修正与第二阶段实现

- 复查`Logs/Log_2026-08-27_17-49-57.log`和实际sidecar后确认，旧日志中的“恢复31个Root、
  80个Mesh”只是Unity对象创建数量，并不能证明碰撞可用。GLB的31个网格节点只有11条
  唯一名称路径，同一名称路径最多出现7次；旧`Transform.Find(ParentPath)`会把多组Hull
  错挂到第一个同名节点，因此会出现数量正确但位置错误、机械臂仍穿透的假成功。
- 项目页17:52:05重新切割得到的76个最终装配Hull没有调用提取和保存，XML时间仍停在
  17:51:13；再次进入项目只能加载替换接头之前的80个基础Hull。
- 原加载顺序是在接头替换前恢复基础碰撞，随后旧接头被禁用，其子级碰撞也随之失效；
  新导入接头没有对应的`MjGeom`。这就是项目内当次切割有效、退出重进失效的直接原因。
- `ColliderModel`格式升级为v2，每个Root同时保存可读的`ParentPath`和从模型根开始的
  `ParentIndexPath`（逐级SiblingIndex）。恢复以索引路径唯一定位，再用名称路径校验；
  旧v1文件只有名称路径时仅允许唯一匹配，发现歧义会拒绝错误挂载并提示重新切割。
- 场景基础缓存仍为`<model>.collider.xml`；项目最终装配新增
  `<model>.project-<Project.Id>.collider.xml`。项目进入时先完成全部接头替换，再优先恢复
  项目级缓存；不存在时才回退场景基础缓存。
- 项目页“网格切割”现在会对替换后的最终装配执行生成、提取和原子保存；模型管理页与
  项目页均开启碰撞网格可视化，保存恢复后可以直接看到绿色代理网格。
- 恢复入口升级为`ColliderManager.ApplyColliderDataAndWaitAsync()`：先统计Unity创建数，
  再等待`MjScene.postInitEvent`，逐个核对`MjGeom.MujocoName/MujocoId`，最终输出
  `[碰撞持久化/定位成功]`、`[碰撞持久化/Unity重建]`、`[碰撞持久化/MuJoCo验证]`等日志。
  只有请求数、创建数、MuJoCo绑定数全部一致且重建未超时，报告才是PASS。
- `AutoColliderGen_Final`和恢复代码都直接把`MjGeom.ShapeType`设为Mesh，不再依赖
  `UNITY_EDITOR`下的`SerializedObject`；因此打包后的Player不会把碰撞网格保留为默认球体。
- 第二阶段新增修改文件：
  - `Assets/AutoColliderGen_Final.cs`
  - `Assets/SimulationPlatform/Scripts/Model/ColliderModel.cs`

### 第二阶段验证

- Unity 2022.3.62f2c1批处理编译：第一次准确检出`MjScene.Model`指针需要unsafe上下文；
  改为独立unsafe查询函数后再次编译退出码0，无C#错误。
- `dotnet build --no-restore`在Unity批处理启动前因`Temp/obj/*/project.assets.json`缺失失败，
  属于Unity临时工程依赖未生成；最终以Unity自身编译结果为准。
- 旧`.collider.xml`需要在模型管理页重新切割一次才能生成v2稳定索引；包含接头替换的每个
  项目还需要在项目页重新切割一次，以生成各自的项目级最终装配缓存。
- 仍需用户运行态回归：重新切割基础模型、退出重进模型管理页、进入含替换接头项目切割、
  退出重进该项目，并在Scene视图Ctrl拖动机械臂确认不穿透；同时确认日志最终为
  `[碰撞持久化/MuJoCo验证] ... Result=PASS`。

### 运行复测通过、颜色统一与仿真显示开关

- 复查 `Logs/Log_2026-08-27_19-01-40.log`、`Log_2026-08-27_19-02-24.log` 及实际
  project sidecar：项目页在19:02:51首次保存最终装配缓存，数量为31个Root、76个Mesh；
  19:03:11退出重进后按项目ID加载同一文件，索引路径全部定位成功，Unity重建31/76，
  MuJoCo绑定76/76并输出`Result=PASS`。19:03:56再次切割后仍原子覆盖同一项目缓存。
- 保存恢复后的颜色与刚切割颜色不一致不是网格数据问题，只是两处调试材质参数不同。
  `ColliderManager`恢复材质现已精确统一为`RGBA=(0, 1, 0, 0.4)`，修改成本很小。
- `Assets/RuntimeConsole.cs`在仿真底部工具栏中、日志按钮左侧120像素动态创建碰撞显示
  开关。碰撞可见时按钮为绿色并显示“隐藏碰撞”，隐藏后为灰色并显示“显示碰撞”。
- 开关只控制`_MjRoot`层级中`MeshRenderer.enabled`，不会停用GameObject，也不会改变
  `MeshCollider`、`Rigidbody`或`MjGeom`，因此隐藏五颜六色/绿色调试网格后碰撞仍然生效。
  隐藏期间每0.5秒低频补扫，确保之后重新切割产生的新Renderer也遵守隐藏状态。
- 复测日志还发现模型管理页恢复后，基础`ModelTool`再次扫描碰撞代理，尝试重复添加
  `Rigidbody`并触发NullReferenceException。`ModelTool`现跳过`_MjRoot`层级，并对普通模型
  的`MeshCollider`、`Rigidbody`和`ModelCollisionHighlighter`改为存在则复用，避免重复组件。
- Unity 2022.3.62f2c1批处理重新导入编译退出码0，没有C#错误；`git diff --check`通过。
  当前仍需在Unity界面手动确认按钮位置、隐藏/显示效果，并确认隐藏后Ctrl拖动机械臂仍
  会发生碰撞，以及重新进入模型管理页不再出现重复Rigidbody异常。

## 2026-09-03 - 全流程离线验证原型

### 目标与边界

- 老师要求验证“路径粗定位 -> 视觉精调 -> 末端拧紧 -> 机械臂复位 ->
  下一目标”的整体时序，但当前没有实物机器人，视觉同学的最终数据协议也未定。
- 本轮实现的是默认关闭的“全流程验证（模拟）”：只回放MuJoCo执行器控制量，
  不调用`SendArmRoutine`/`SendLiftRoutine`/`SendChassisSegmentedRoutine`，不解锁真实
  电批运动，因此不会向真机下发运动指令。
- 不再对视觉精调施加“最大50mm”或“末端方向不变”硬限制，因为真实对接可能需要
  较大幅度并包含姿态变化的连续轨迹。当前入口只做7维、有限数值、时间数量一致等
  数据有效性检查；真视觉接入后还需在提供器层增加坐标系/单位校验和真机安全仲裁。

### 实现内容

- `TrajectoryTask`新增`targetIndex`和`TrajectoryStage`，任务不再只依赖中文名称前缀分组。
  原真机调度也优先按目标编号精确分组，避免“目标1”误匹配“目标10”；旧任务仍保留
  名称前缀兼容。
- `MissionController.DeepPrecomputeAll()`在创建导航、升降、粗定位和复位任务时，
  同步写入目标编号和阶段。
- `ConnectCommander`新增`IVisionFineTuneTrajectoryProvider`适配层。当前
  `MockVisionFineTuneTrajectoryProvider`返回`List<double[]>`形式的三点轨迹：前6项
  是CR10关节角（内部统一为弧度），第7项是升降轴（米）。偏移以每个目标粗定位
  结束状态为基准；未来笛卡尔视觉轨迹只需新增适配器转换到这一统一格式。
- 离线编排会按目标自动执行底盘、升降和粗定位动画，接收模拟视觉轨迹，
  启动/复用本机V26 bridge，在真实电批锁定状态下输出`Result=SIMULATED_OK`，
  再复位并继续下一目标。最后一个目标也会补一个离线复位任务。
- 离线回放完成后会将原任务的`isDispatched`恢复为false，避免模拟验证被误认为
  真机已下发。重置、取消勾选、退出场景都会请求中止流程，并关闭由本次验证
  启动的V26进程。
- `Simulation` 不修改RunScene YAML，而是克隆“实时同步”行的样式，在其下方动态创建
  “全流程验证（模拟）”勾选框。开启时会临时禁用单步运行和真机实时同步，
  关闭时恢复原先的单步设置；该安全开关不保存到项目参数，每次进入都默认关闭。

### 验证与待手动回归

- `dotnet build "My project21.5.sln" --no-restore`最终通过：0错误、16个项目既有警告。
- `git diff --check`通过。Unity批处理编译因当前项目正被另一个Unity Editor实例打开而
  被项目锁拒绝，不是代码错误；需在当前Editor退出Play Mode后等待脚本自动编译。
- 手动回归步骤：在仿真页选好多个目标并点“开始仿真”生成任务；切到真实运行页，
  勾选“全流程验证（模拟）”再点“开始运行”；确认日志按目标连续出现
  `Navigation/Lift/CoarseArm -> 视觉精调 -> Result=SIMULATED_OK -> ReturnArm`，
  且整个过程真机实时同步不可勾选。
- 当前分支为`feature/full-process-validation`。代码、文档和用户尚未提交的
  `ProjectSettings/ProjectSettings.asset` 1.9.0版本号仍在工作区，本轮未提交、未推送。

## 2026-09-10：机械臂统一通信与同学 0910 接触装配流程适配

- 目标：按用户要求，Python 力控/后续视觉通过 Unity 获取机器人数据及申请运动，
  不切断 Unity 连接、不让 Python 另连机器人；提供具体改造说明。
- 读取：各级 AGENTS、本日志/PROJECT_CONTEXT、DobotController、ConnectCommander、
  ServoTighteningController、正式 V26 与 0910 原始脚本、用户补齐的 cr10af_hybrid_x.py。
- 开始时本地为 release/software-v1.0，v1.10/57f96bc；仅 cr10af_hybrid_x.py 未跟踪。
  本轮在该分支工作，未提交、推送、打标签或改版本号；早期记录的 feature 分支不是当前分支。
- 新增 DobotController.Gateway.cs（partial）及 meta：回环网关19120、阶段占用、
  串行 Dashboard 应答、模拟模式、默认关闭真实运动、反馈/位移/速度/停止检查。
  DobotController.cs 取消原独立应答循环，避免共享连接抢读，并补充反馈缓存。
- 新增 unity_robot_client.py、servo_contact_cycle.py；改造 cr10af_hybrid_x.py，
  移除机器人直连，保留 X 轴进退与 Y/Z 搜索主体。将0910时序移入正式V26服务，
  保留已有曲线和桥接；原始0910资料不作为正式启动入口、不修改。
- ServoTighteningController 等待完整流程终态、传递端口；ConnectCommander 离线流程
  改为调用 auto_cycle_sim，而非仅等待两秒。失败/NG不进入下一目标。
- 修补检查发现的细节：停止锁存、待发命令代际检查、释放令牌检查、正转发送失败
  不报启动成功、自动阶段拦截手动启动、运动中取消不更新模拟终点。
- 新增 tests 的 .NET 网关宿主与 Python 集成测试；6项通过，真实机器人连接未建立。
  四个 Python 文件 AST 检查通过。Assembly-CSharp.csproj 使用临时targets纳入新文件，
  编译0错误、28警告；git diff --check通过。Unity批处理因项目被打开而无法运行。
- 详细改造、接口、坐标/单位、测试和使用步骤见
  `.codex/ROBOT_COMMUNICATION_ADAPTATION_2026-09-10.md`。
- 当前代码与离线通信测试完成，实机验收未完成：模拟接触只更新内存位姿/零力，
  不做MuJoCo接触动画；真实协议、反馈布局、方向/工具配置、每步停止的力控效果待现场确认。
- 下次从当前Editor退出Play后自动编译、全流程模拟多目标与取消回归开始；同时检查
  普通运动命令和实时曲线。真实运动许可保持关闭，不能据离线PASS直接进行插接。

## 2026-09-10：增加汇报用双端通信参数日志

- 用户要求直接显示Python与Unity通信参数对照，暂不增加开关。
- 读取各级AGENTS、WORKLOG/PROJECT_CONTEXT、unity_robot_client、Gateway、
  ServoTighteningController、RuntimeConsole及网关测试；保留全部此前未提交改动。
- 修改Python适配器输出TX/RX/FAIL（白名单字段、不含token、不刷status心跳）；
  Gateway输出同id接收/返回参数和处理耗时。运动、位姿、六维力都可对照。
- 修改启动器重定向stdout，将RobotTrace/ContactCycle通过有界队列在主线程输出，
  供现有RuntimeConsole显示；其他stdout保留Console输出，stderr不改变。
- tests新增编号一致、参数/结果、token隐藏与心跳不输出断言，并持续排空测试宿主stdout。
  7项离线测试通过；Assembly-CSharp编译0错误27警告；git diff --check通过。
- 补充改造说明第8节与长期上下文。未修改场景、运动逻辑、版本号、超时、开关。
- 当前完成日志实现；仍需Editor重启Python后打开“展开日志”验证四类记录。
  已知完整模拟8mm/30秒超时尚未修复，不能据日志功能宣称全流程已通过。
  下次按相同id对照handling_ms和roundtrip_ms定位耗时；未提交或推送。

## 2026-09-16：工控机完整联调改造第一阶段（未完成交付）

- 用户已提交并上传v1.11/4b8f839；本轮起始工作区干净，仍在release/software-v1.0。
- 读取规则/记录、DobotController/Gateway、ConnectCommander、RealRobotFollower、
  ServoTighteningController、RobokitController、LiftCylinderController、打包后处理及测试。
- Editor-prev.log证据：wrench往返约2010ms，而Unity处理仅约18ms；运动往返约5003ms，
  Unity处理约1712ms。旧网关逐字节ReadAsync捕获Unity上下文，存在逐字节帧等待开销。
- Gateway改为每连接有缓冲的分块JSON行读取，保留粘包余量/8192字节上限/半包断线检测。
  纯字节IO使用ConfigureAwait(false)，完整请求仍回Unity线程进行状态处理。
  Dashboard纯IO同样取消逐字节上下文捕获。未扩大30秒预算。
- 新增拆包/粘包、超长行、完整20mm进退与5+2+5秒等待测试；RUN_FULL_CYCLE=1运行
  10项测试全部通过，总46.586秒，无真实设备连接。Unity实际帧环境仍需复测，不能以
  .NET宿主通过断言现场超时已经彻底解决。
- Dobot与Robokit开发键盘快捷键默认关闭，避免数字3/导航快捷键在实机联调误触。
- 新增ExternalCode/commissioning_preflight.py：检查Python、numpy、matplotlib、脚本语法、
  字体和Agg绘图；不导入实际驱动服务、不连设备，开发机检查通过。现有打包后处理
  会复制此顶层py脚本，现场可用选定Python运行。尚未接入软件内配置面板。
- Assembly-CSharp编译0错误36警告；git diff --check通过。没有启动或控制设备、未提交推送。
- 发现阻碍完整真机自动流程的既有问题：底盘SendChassisSegmentedRoutine仅估时到位；
  1020导航状态与3055/3056相对运动完成/停止的关系未核实。升降缸MoveToPosition为
  async void且延迟后触发，旧流程超时仍标完成；真实机械臂旧路径也只按估时完成。
- 已向用户询问本次是否含自动底盘/升降，若包含需底盘型号及3055/3056完成状态协议。
  不猜测枚举或将估时包装成成功。下一步依回复接真实执行器完成/取消接口，再做
  实物流程编排、配置面板、日志导出及单/多目标入口。上述完整功能当前尚未实现。

## 2026-09-16：依据底盘PDF接入真实完成确认

- 用户提供状态/平动/报文等API资料，授权加入底盘完成确认，明确升降缸超时暂不改。
- 读取用户PDF及同目录转动协议、RobokitController/Protocol、ConnectCommander，保留
  上轮未提交的网关读取/环境检查等修改。协议确认1020的task_type=7用于平动转动，
  task_status是数字枚举，原string字段已纠正。
- 新增RobokitController.ConfirmedMotion.cs及meta：相同流水号/应答API匹配、串行请求、
  3055/3056应答后轮询完整1020；观察RUNNING后COMPLETED才完成。未知/缺失/暂停/
  失败/取消/断线/超时中止并尝试既有3003停止，不把停止应答当作实物停止保证。
- 修复TCP一次Read当完整包问题，按长度循环读头和体，空应答合法、超大包拒绝。
- ConnectCommander分段协程等完成结果，失败退出上层，不再无限等待isDispatched；
  防重复下发、段间取消后不继续；JSON数字统一小数点。升降缸实现未修改。
- 新增tests/ChassisHarness真实源码+本机假底盘测试，13项通过；C#编译0错误，
  git diff --check通过。tests/.gitignore允许手写csproj，避免测试工程遗漏。
- 协议与实现、参数、短动作可能错过RUNNING、单控制源假设和验收边界见
  `.codex/CHASSIS_COMPLETION_2026-09-16.md`。完成的是底盘完成确认子任务，
  不代表完整实物联调版已交付；仍需Editor/现场验证，无真实运动、未提交推送。

## 2026-09-16：继续完成现场联调配置、实物编排与验收工具

- 用户要求“剩下的功能都做出来/继续刚刚的修改”。保留前面所有未提交工作；仍为
  release/software-v1.0，v1.11基线，没有提交、推送、打标签或改软件版本号。
- 读取各级AGENTS、WORKLOG/PROJECT_CONTEXT、通信改造说明、Dobot/Gateway、Robokit、
  LiftCylinder、ConnectCommander/MissionController、Simulation、Servo、Python接触与正式V26、
  RealRobotFollower、Linux构建后处理和现有测试。没有连接或驱动任何实物。
- 新增FieldCommissioningPanel/Settings：运行时JSON参数面板、原子保存、会话确认、环境检查、
  连接/反馈入口、精调与接触单测、单目标与多目标、每次运行配置/日志/结果报告。
  不需要场景YAML改动；Simulation动态挂载。六轴/升降限位未配置时拒绝对应真实运动。
- 新增DobotController.Commissioning：真实J1/J2偏移读当前实测角，控制走统一串行通道；
  cp=0、实际到位且空闲稳定0.3秒、反馈/力/限位/步长/超时检查。校验真实socket端点，
  不只信任可编辑IP文本。停止未确认/接触未释放保留锁。监控故障取消后续阶段。
- ConnectCommander.FieldWorkflow深复制/校验计划，FieldWorkflowSequence独立编排每目标
  粗定位→精调→接触→复位。已有ReturnArm沿用；缺失则逆序粗定位路径回起点。
  跨目标复位与下个起点不匹配提前拒绝；普通单步补任务占用跟踪，防止并行入口混发。
- Python接触配置API v2（configure_contact、configuration_id），真实启动必须先配置；
  Unity核对版本/端点/回执，收到ok=false确实判失败。参数传递卡入/退出/等待/超时/阈值。
  正式服务入口不变，没有把原始0910资料作为启动入口。曲线接口未改。
- 实物运行中允许只读反馈同步；原离线验证仍独立。普通手动下发/服务启停/离开页面互斥。
  停止先取消流程并尝试停止各设备，不自动复位或推进；未确认时只允许重试停止解除锁。
- 按用户要求未改变升降超时后继续的规则；只加入Stop/Disconnect代际，防止旧async延迟
  在停止后再触发启动。这条超时规则仍是现场风险，文档和确认界面明确披露。
- 新增操作说明FIELD_COMMISSIONING_2026-09-16.md，并由Linux后处理拷贝到构建目录。
  更新原通信改造说明和PROJECT_CONTEXT；无关场景/模型/版本号未修改。
- 验证：Python配置6项；FieldWorkflowHarness配置/计划/顺序/NG/取消15项；
  FieldRobotHarness实际接口+假反馈12项（ACK不等于到位、过期拒绝、停止失败保持锁）；
  网关含完整20mm进退10项(46.512s)；假底盘13项。合计56项，无真实网络设备。
  Python环境检查通过。全解决方案首次no-restore因缺少7个assets文件失败，正常restore后
  build通过0错误42警告。新源文件通过临时/tmp/field-check.targets纳入检查，未手改生成csproj。
  后续增量复查为0错误33警告；启动占用后增加串行Stop/空闲确认，避免交接前残留指令。
  git diff --check通过；没有做新的Unity GUI回归、Linux打包或实机测试。
- 当前：实现/无设备测试完成，现场验收未完成。下一步Editor退出Play等待导入，检查新面板
  字体位置、参数保存重进、离线流程和曲线；打包后工控机先环境/反馈，再小偏移、单独接触、
  单目标、多目标，逐阶段停止/断线/NG。实际关节/工具/底盘坐标方向与反馈协议仍须现场核实。

## 2026-09-16：按用户TCP V4.6.0 PDF审查（未修代码）

- 用户现场SpeedFactor(1.000000)返回-30001后提供2024.12.26中文版PDF，要求核对其他协议。
- 读取各级规则/记录、用户PDF相关原型/参数/错误码/1440字节反馈表、Dobot三文件、
  现场配置、Python接触与HybridExit、RunScene按钮绑定、FieldRobotHarness。
- 新增DOBOT_TCP_AUDIT_2026-09-16.md，逐项列证据/页码/优先级；仅写报告与记录，
  保留所有未提交代码、用户UI/字体改动；没有连接设备、修改运行代码、打包或提交。
- 确认SpeedFactor应为int而现场接口F6输出错误；发现Tool队列ACK被当生效、未关联
  命令ID/命令后新反馈、Stop可采信旧空闲反馈、缺少SixForceOnline检查、0.2mm到位容差
  大于0.1mm搜索步长。30005周期200ms与250ms阈值余量偏小，解析时刻不能证明无积压。
- ServoP文档明确不受全局速率影响；当前分段调用不是33Hz跟踪，尚待实机设计验证。
  aheadtime/gain的整数文本建议规范为float，但没有宣称已确认会被拒绝。
- 已用反馈字段偏移与文档逐项核对，现有偏移正确；旧MovJ缺InvariantCulture；
  RunScene仍绑定StartFollowDemo/StopFollowDemo非标准命令；连接成功不等于TCP控制模式成功。
- 测试替身Number与生产格式不同、假Dashboard不校验协议类型，是此次漏测原因之一。
  下一步需用户授权修复，并补真实构造器/严格协议替身测试。当前实物自动接触不应继续放行；
  需先处理报告阻断项，再现场小角度、无接触、接触分级验收。

## 2026-09-16：用户授权后的TCP审查修复

- 目标：修复SpeedFactor现场-30001及TCP审查发现的协议/执行完成判据，不连接实物。
  阅读各级AGENTS、历史上下文/记录、审查报告与PDF提取文本、Dobot三文件、现场配置、
  Python网关/接触算法及测试。保留现有未提交功能、用户面板位置和字体修改。
- 修改DobotController.cs/Gateway/Commissioning、FieldCommissioningSettings、
  unity_robot_client.py、cr10af_hybrid_x.py；重建FieldRobotHarness以链接真实Gateway和
  Commissioning，不再用格式不一致的Number替身遮蔽SpeedFactor错误。
- SpeedFactor独立整数构造、配置拒绝小数；旧MovJ统一InvariantCulture并拒绝无效六轴输入。
  应答以分号结束，校验完整结构/回显；队列ID按ulong解析，拒绝缺失ID；回显错关闭连接。
- RequestControl成功后才报告连接成功/开放现场运动；使能串行等待应答。模拟专用命令须
  显式开启且实际连接回环地址，实物停止走Stop。不修改现有场景OnClick绑定或UI位置。
- 接触新增User编号，等待User/Tool本次ID+新反馈+实际编号；GetPose显式双方；持续检查
  坐标系及SixForceOnline=1。Python状态也检查传感器；横向负载改用明确工具系GetForce。
- MovJ、ServoP关联ID和应答后的新帧；0.1mm搜索容差≤0.025mm，姿态≤0.1°；停止须3次
  新鲜空闲且关节速度≤0.01°/s的反馈，旧缓存不能解锁；工具切换失败也停止，失败保留占用。
- 后台接收只IO/锁内数据，Unity事件主线程每帧派发（不受鼠标悬停UI阻断）；丢弃积压完整包，
  拒绝重复/倒退时间戳，检查相对最快到达基线延迟。首包绝对网络延迟仍无法证明。
- 新配置默认30004；旧JSON保留，现场接触明确拒绝30005，需人工改配置后重新连接。
  关节单测不额外强制六维力传感器在线；实物接触无传感器反馈不放行。
- 验证：生产Gateway+Commissioning的严格回环假控制器21项通过（整数格式/区域性/uint64/
  无到位/错误ID/错误回显/过期/取消/旧停止帧/传感器/端口/UserTool/未移动微步）；
  FieldWorkflowHarness15项、Python配置6项、含完整时长离线网关10项(46.530s)通过，共52项。
  回环测试获准越过沙箱socket限制，仅127.0.0.1，无真实机械臂/电批网络访问。
- 解决方案临时targets纳入新增现场文件编译：0错误38警告；本轮文件diff --check通过。
  既有字体资源尾部空格未处理。未做Unity界面回归、实际1440字节设备流验收、Linux打包、
  实物运动或Git提交/推送。FieldRobotHarness反馈是数值替身，不能证明实际设备字节流兼容。
- 同步PROJECT_CONTEXT、审查状态和现场操作说明。当前协议修复与无设备回归完成；
  ServoP仍分段到位，不是33Hz连续伺服/硬实时力控，平均请求速度不代表瞬时速度/加速度。
  下一步退出Play等待Editor导入，核对反馈/曲线/UI、重新打包并更新ExternalCode，改feedbackPort，
  核实User/Tool标定及关节限位，先无接触J1/J2与工具小步，再监护下单目标与停止/掉线验收。

## 2026-09-17：开始前Stop失败诊断（不放宽保护）

- 用户授权补Stop诊断；已读各级AGENTS、上下文/记录、Gateway/Commissioning、面板日志收集和
  FieldRobotHarness。现场截图显示反馈持续但开始前停止确认失败，不能据此断言断线或角度错误。
- 修改DobotController.Gateway.cs：每次停止编号；记录请求、UTC/经过时间、成功应答、命令失败；
  同锁快照记录seq/机器人时间戳/年龄/mode/error/collision/command_id/六轴角度及QDActual原值。
  输出逐项失败原因、观察新样本/不合格/连续合格计数；采样日志约250ms限频；超时异常含快照。
- 修改DobotController.Commissioning.cs：区分PRE_MOTION_STOP、PRE_MOTION_STOP_FAILED、
  END_STOP、MOVJ_REQUEST，明确请求与接受/到位不同；本次开始前失败尚未发送MovJ。
- 未放宽0.01/250ms/3次/50次轮询阈值，未改运动/端口配置。状态与速度统一快照以免跨帧混合。
  原有未提交现场功能、用户UI位置、字体、场景均保留；无连接实物、打包、提交或推送。
- FieldRobotHarness新增7类诊断原因、开始前拒绝无MovJ、ACK/超时内容/阶段日志断言；
  实际Gateway+Commissioning回环假控制器33项通过，仅127.0.0.1网络。全解决方案临时targets
  编译0错误38警告；本次文件diff --check通过。未做Unity GUI和真实设备字节流/运动验证。
- 更新PROJECT_CONTEXT及FIELD_COMMISSIONING说明，说明原阈值为软件策略而非API完成标准；
  observed是轮询新样本数而非全部包数；运行后重试日志不会追加到已归档的run.log。
- 状态：诊断实现完成，现场根因未确认。下一步Editor等待导入/检查日志，重新构建替换Linux包，
  保留现场安全措施下复测并提供新run.log、result.json、configuration.json；按实际失败字段修正，
  不通过增大角度/放宽限位或强制解锁排错。

## 2026-09-23：继续完成停止诊断v2与操作说明

- 读取各级AGENTS、WORKLOG/PROJECT_CONTEXT、Dobot主文件/Gateway/Commissioning、
  FieldCommissioningPanel、现场说明和现有测试；保留已有未提交功能、UI位置、字体资源。
- 新增DobotController.Feedback.cs及meta：原1440字节解析与完整读取逻辑独立为partial，
  生产接收新增完整块/接受/坏头/旧时间戳/相对延迟/积压过滤累计计数、连接代次、端点、接收异常。
  没有改变既有反馈过滤、停止阈值或运动报文。
- Gateway补停止新样本失败原因汇总、无新帧轮询数、最大连续合格数、速度峰值/非有限计数；
  为Stop关联串行锁等待与真正流写入/完整应答时刻，后台只取.NET时间、不调用Unity API。
- 新增CommissioningJournal及meta；面板启动即保存配置/构建指纹/未完成结果，关键日志
  增量刷新、按100万字符轮转保留两份，普通日志保留最近200万字符；IO异常不打断停止。
  Recovery重试独立报告并关联上一目录；结束原子更新result，销毁时关闭日志。
- FieldRobotHarness链接生产解析，假控制器反馈改为合成1440字节数据；新增分段流/截断EOF、
  符号/速度偏移/uint64、重复倒退时间戳、坏头、延迟、NaN、增量日志/轮转/IO失败测试。
  RobotGatewayHarness同步链接生产反馈partial，新增共用纯存储/显示替身。
- 验证：FieldRobotHarness47项、FieldWorkflowHarness15项、Python配置6项、完整时长模拟网关
  10项(46.580s)通过，共78项。网络测试仅本机回环、获准越过沙箱socket限制。
  解决方案临时targets纳入新增文件编译0错误；首轮42警告，最终单进程增量33警告。
  中间一次默认并行构建退出1且0诊断，使用-m:1重跑成功。未修改生成的csproj。
- 更新FIELD_COMMISSIONING操作说明（构建标识、部署、日志判读、Recovery取证、限额），
  同步PROJECT_CONTEXT。没有连接实物、部署工控机、提交/推送或打标签。
- 当前：诊断增强和无设备验证完成，现场根因仍未知。合成字节包不等于固件实测；
  未验证Unity GUI、崩溃/断电持久化、实机停止。下一步Editor确认无错误，重新打包，
  现场监护下复测并收集整份报告；同时检查Recovery生成独立目录、面板布局保持不变。

## 2026-09-23：检查用户提供的两份新现场日志（仅诊断）

- 读取下载/log下074944 Recovery和075407 Contact报告、构建指纹/配置/两类日志，
  对照Gateway停止判据、Commissioning接触端口校验和Panel执行顺序；未修改运行代码。
- 两份均stop-v2，同一程序集。三次Stop均reply=0,{},Stop();，检查各观察12个新样本，
  bad分别12/11/12，max_stable分别0/1/0。速度峰值0.067851/0.067851/0.135701。
  mode=5,error=0,collision=0；最大反馈年龄0.162/0.195/0.160秒，过滤计数全0。
- 确定直接阻断项为软件abs(QDActual)<=0.01且连续3样本判据，不是本次收不到反馈或Stop拒绝。
  实测关节位置在日志快照中近乎不变，速度正负离散小值疑似静止抖动/估计量化，物理来源尚未证实。
  Contact在PRE_MOTION_STOP失败，尚未进入Python接触执行；Recovery的原父报告未提供。
- 当前仍连接30005；即使修复停止判据，真实接触还会被既有30004要求阻断。
  底盘端口未连接错误发生在中止后的停止清理，不是前面的机械臂停止判据失败原因。
- 下一步建议核实静止速度基线/单位，设计速度与位置稳定窗口联合判断并回归，不凭单次峰值
  随意放宽/删除保护。现场核实端口及真实限位；当前不建议直接继续接触测试。
  本轮仅更新此记录，保留已有未提交改动，无设备操作、编译、打包或Git提交。

## 2026-09-23：原算法适配测试版准备——缺少未改造的接触算法

- 用户要求依照同学原算法制作测试版。读取规则/上下文/日志，检查0910主脚本、适配说明、
  Git全部分支的cr10af文件历史、现有四份测试目录、项目21.5压缩包目录及下载目录。
- 找到原始0910主脚本，其run_robot_stage调用外部cr10af_hybrid_x.py；但找到的该算法
  当前文件、首次Git提交4b8f839和测试目录副本均已是Unity网关适配版，压缩包未找到原文件。
- 因此无法从现有原件核实原始Servo发送周期、结束语义和stop_at_end实现，不能把
  推测恢复的运动逻辑当作“只改通信的同学原算法”交给用户实测。
- 本次未修改运行代码、未打包、未连接设备；仅记录检查结果。下一步请用户提供同学未经
  改造且测试过的cr10af_hybrid_x.py及其本地依赖，再制作独立测试入口、通信适配与回归。

## 2026-09-23：original原算法分步节奏测试版完成

- 用户补齐ExternalCode/original两个文件；读取原HybridExit全文、原主程序调用链、
  网关/现场配置/面板/Python桥接及已有测试。原件SHA256未改变，已有场景/字体等改动保留。
- 核实原算法每步一次ServoP并等待t，5ms目标周期检查反馈，非33Hz持续发送；轴向不步末Stop，
  横向搜索Stop后等20ms，整段finally停止。纠正此前泛称“连续发送”的不精确描述。
- FieldCommissioningSettings新增originalContactTiming默认false；Commissioning提供显式许可。
  Gateway新增original_timing/stop_at_end及finish_stage，按原分步语义返回interval_elapsed，
  不虚称实测到位。Unity继续统一通信和异常监控；旧模式不变，真实模式未经授权拒绝。
- Python client/HybridExit/ContactCycle传递节奏与步末标志、段末确认停止、配置回执；
  ServoTighteningController校验新能力与模式回执，旧服务不能假装支持新模式。
  finish_stage失败传播，禁止进入电批；新增相关失败路径测试。
- 本试验模式的交接停止改为新鲜mode5无错误/碰撞+六轴位置跨度≤0.001°，持续≥0.5s、
  至少3个新样本；QDActual仅诊断，不用0.01阈值拒绝。旧模式策略保留。
  此策略非厂家安全标准、未经实机验收；不能替代硬件急停，也不能证明采样间完全静止。
- 面板新模式仅开放①②，明确拒绝③④，粗定位/返回逐点等待本轮未改；构建报告标识
  original-timing-test-2026-09-23。说明列明网络/Unity调度、工具系力检查和段末保护差异，
  不宣称透明通信或硬实时等价。后续同学算法更新仍需对照，不自动执行original直连代码。
- 验证：FieldRobotHarness54项，FieldWorkflow15项，Python配置6项，原算法适配6项，
  模拟网关11项(49.012s，含旧完整20mm周期与新模式短行程周期)通过，共92项。
  最终普通解决方案编译0错误36警告；不再需临时targets，新增源已被Unity生成项目纳入。
  初次缺project.assets经常规restore解决，未手改生成项目。相关已跟踪文件diff --check通过。
- 更新现场操作说明及通信适配说明，保留original原件；没有连接实物、修改现有构建目录、
  修改版本号、提交或推送。当前完成的是源码测试模式，非新的Linux可执行包。
- 下一步：Unity检查导入/面板，重新完整构建至新目录；现场保存originalContactTiming=true、
  feedbackPort=30004并重新连接，核对实际限位/User/Tool，先无接触①再监护下②，提供整份报告。

## 2026-09-23：接好末端网线后的092545 Contact日志诊断

### 094306-770acf04后续日志（只诊断）

- User/Tool均FRAME_CONFIRMED，进入INSERTING，10次-2mm原节奏请求均interval_elapsed，随后段末停止通过、等待5秒并进入TIGHTENING。反馈J1从55.039314到56.701607、J6从14.413927到15.892478度，证实存在机械臂运动，但没有完整TCP起终点证据证明实际走满20mm。
- 拧紧约4.33秒后Python先发stop，随后Unity监控检测锁存并取消。未进入BEFORE_EXIT/EXITING。当前报告未包含Python最初异常或电批终态，不能断言力超限/电批NG/超时；配置拧紧超时60秒，与此次时长不符。
- 上次根因保留只针对acquire异常，本次属于后续周期异常，仍被任务取消遮盖。下一步取Python终端/电批记录，或在周期异常清理前持久化异常和状态；补段起终点位置诊断。未修改运行代码、未操作设备，不建议为肉眼可见而增大行程/速度。

### 后续修复（用户授权修改）

- 修改Gateway坐标系选择：仅User/Tool允许空ID应答，错误码/回显仍由ExchangeDashboard校验；应答后连续3个新鲜空闲且实际编号正确的样本确认，有ID仍要求匹配。不放宽MovJ/ServoP。
- acquire异常在停止前存入ContactAcquisitionError并输出ACQUIRE_FAILED；Commissioning开始清空，Panel最终结果优先使用此根因，防止监控取消覆盖。
- FieldRobotHarness新增空ID成功、Tool未应用拒绝、拒绝不发ServoP、根因保留检查；58项通过。首次沙箱禁止socket，获准仅本机模拟服务后通过；未连接设备。解决方案编译0错误36警告。
- 更新现场操作说明及PROJECT_CONTEXT。全局diff检查发现已有字体asset尾随空格，未动该无关资源。运行代码检查通过与否见本轮最终结果。
- 未修改Python算法、场景、版本号或现有构建；未提交/推送。需重新完整构建，人工检查①②及FRAME_ACK/FRAME_CONFIRMED，实物未验收。

- 阅读092545-9d2b3302报告及Gateway的acquire、SelectContactFrameAsync、ParseCommandId链路；保留已有未提交修改，本轮不改运行代码。
- 开始前Stop通过、Python配置成功，已越过电批就绪检查并进入acquire。实际返回User(0)为0,{},User(0);，ParseCommandId强制要求大括号内数字，因而异常；随后AbortOwner锁存停止，监控取消现场任务，最终只显示A task was canceled。
- 本次停止确认均PASS；没有进入ServoP接触运动。不能归因为缺反馈、力超限或同学算法失败。实际空ResultID与适配假设不兼容是本次直接原因，不能简单删除所有完成检查。
- 下一步核对User/Tool应答兼容策略：保留错误码检查，并依据命令后的新反馈确认实际坐标系及空闲状态；日志保留首个异常，避免后续取消覆盖。需补充空ID真实应答回归后再修改/打包。本轮未连接设备、未编译或部署，现场暂不重复触发同一测试。

## 2026-10-08：核对同学原程序机械臂速度（只读代码检查）

- 读取规则、近期WORKLOG/PROJECT_CONTEXT和Git状态，核对ExternalCode/original的V26主程序、HybridExit以及当前现场配置/周期调用；保留全部已有未提交修改，仅更新本记录。
- 原主程序ROBOT_SPEED_MM_S默认1.2，支持CR10AF_SPEED_MM_S环境变量覆盖；run_robot_stage通过--speed-mm-s显式传给HybridExit。因此原自动插入/退出默认是1.2mm/s。
- 独立运行原cr10af_hybrid_x.py且未传速度时，命令行默认2.0mm/s；主程序显式参数会覆盖它。原每步默认2mm，duration=max(0.20,step/speed)，默认自动流程每步约1.667秒。横向搜索默认0.1mm/0.25秒，名义比值0.4mm/s。
- 当前接触配置1.2mm/s与原主程序默认一致，不能据此推断实测速度相同；原算法也按时间和请求步长累计moved，并未证明实际到位。无需本轮编译/设备操作，实际位移和速度仍待末端位置取证；没有修改运行代码或部署。

## 2026-10-08：下一轮末端测试修改方案（尚未实施）

- 对照Gateway的ReadPose/MoveRelative、Feedback的实际TCP位置、Python ContactCycle异常清理、ServoTightening状态轮询/输出接收、Panel报告及用户提供的V4.6.0 TCP PDF。仅提出方案并更新本记录，运行代码不变。
- 原算法每步从实际GetPose生成相对目标，再按请求步长累计moved；如果未实测走足，计划累计20mm不等于净位移20mm。建议记录每步原始ServoP/应答、GetPose起点/目标、30004实际轨迹及整段GetPose终点，分别统计目标误差、位移、时长。以序列/时间戳和User/Tool标记过滤跨坐标系或旧样本，先交叉核对反馈位置与显式GetPose，避免猜旋转角约定。
- 运动中优先读已有反馈作限频记录，段起终点显式GetPose复核；计算沿生成目标方向投影与横向偏离，区分每步平均速度、整段平均速度和采样窗口速度，后者不标成精确瞬时速度。不新增逐点Stop或自动补偿。
- 补充机械臂单独插入/退出诊断入口，电批保持不启动，以定位运动本身；机械臂测量确认后再执行现有②完整接触。维持原节奏/速度/限位与异常停止保护。
- ContactCycle在清理前保存首个异常、阶段、工具状态/力及反馈年龄，输出结构化失败记录；Unity汇入当前报告并保留首因，后续stop/release错误独立追加，不覆盖。报告加入motion.csv及新构建标识，现场查看数值与固定机位录像交叉验证。
- 厂家文档建议ServoP循环33Hz且不受全局速率影响，当前同学实现为每步一次ServoP+t等待。该差异只作为后续解释依据，本轮方案不擅自改为高频流。下一步需在用户确定实施时补测未移动/少移动/旧反馈/首因被取消等回归，再完整构建部署；当前无需Editor检查。

## 2026-10-08：实际末端测量、机械臂单测和周期首因保留已实现

- 用户批准方案。读取项目规则、记录/上下文、Gateway/Feedback/Commissioning、Panel/Settings、ServoTightening、原算法和现有Python/回归测试、TCP PDF；保留所有已有改动，未触碰场景/字体/原件。
- 新增Assets/DobotController.MotionDiagnostics.cs及meta；Gateway接入begin_stage/end_stage、请求/回执/每步端点与约10Hz已有反馈采样，提供原始时间戳和六轴状态。段端点用同一User/Tool显式GetPose，方向由RelPointTool纯计算获得，不猜欧拉角旋转、不增加逐点停止/补偿。
- motion.csv区分请求距离、实际轴向/横向位移、每步/整段目标误差、步骤平均/整段平均/采样窗口速度。旧样本/过期/错误坐标系/未核对的反馈留空推导值；中止缺端点写stage_incomplete。CSV缓冲限频刷新、普通采样上限100000，IO失败不拦截停止并在结果中报告。结束时仍不能把interval_elapsed当到位证明。
- Panel增加InsertOnly/WithdrawOnly按钮与实时测量读数，外层滚动及JSON按文本高度调整以访问底部；原节奏③④限制保留。纯机械臂入口复用同学算法，关闭电批运动许可，无电批正反转/拧紧回调。配置旧值不覆盖。
- 修改ExternalCode/unity_robot_client.py、servo_contact_cycle.py及V26服务命令分发：共享阶段测量及机械臂单测，新增能力回执；Unity ServoTightening校验能力，按cycle_id取首因和清理信息。Python先冻结阶段/异常/最后机器人观察/工具状态再停止，清理错误独立追加；Gateway/Panel保留根因，最终cycle-failure.json与result不只显示取消。
- 同步两套Harness链接新partial，新增tests/test_motion_diagnostics.py，更新配置/网关测试。验证FieldRobot70项（含完全未移动、半位移、旋转工具方向/原始报文/无效反馈），Python诊断7项、配置6项、原节奏6项、Python-C#集成11项通过，总100；集成另有1项默认长时测试跳过。本机socket测试经审批仅回环模拟，无设备连接。
- 首次编译以临时targets纳入新文件；Unity随后自行生成csproj纳入新partial，临时targets导致重复源警告后改用普通构建。最终dotnet build解决方案-m:1 --no-restore为0错误44警告；相关diff --check通过。没有手改Unity生成csproj。
- 更新FIELD_COMMISSIONING操作说明、通信改造说明和PROJECT_CONTEXT；original两原件SHA256未改变。未修改版本号、已有TEST构建目录或设备，未提交/推送/打包。
- 下一步Unity确认Console及面板文本/滚动/按钮位置，完整构建新Linux目录并关闭旧Python服务。现场按操作说明先机械臂插入单测，核对端点实测与固定机位录像，再独立退出，最后②拧紧；提供包含motion.csv和cycle-failure的整份报告。实机位移、速度、GUI及崩溃持久化未验收。

## 2026-10-08：相机/机械臂通信延迟小测试方案（未实施）

- 用户要求先讨论。读取规则/近期上下文、Git状态、VisionImageReceiver、realsense_image_server、unity_robot_client及Gateway。未修改运行代码或进行设备测试，仅记录方案。
- 当前相机由Python采集并在同一视觉服务推理，Unity本机HTTP拉JPEG显示；没有原图Unity再转回算法的现成链路。接收协程每次请求完至少再等50ms；不能用纯TCP回显替代实际图像/显示链路测量，也不能把50ms等待直接称为每帧固定延迟。
- 推荐两层A/B：本机同负载直达与经Unity转发（小JSON及实际图像字节，保持原有线程/队列路径）；现场机械臂分时做同一只读查询，另记录收到反馈帧到算法可用的年龄。不要比较直连硬件查询与软件缓存读取，不使用ServoP/Stop确认或运动时间代替通信RTT。
- 相机只有一个采集者，同一帧ID分支/回放比较直达测试接收器与经Unity转发；原始数据/压缩预览/推理结果区分，图像大小与编码相同，避免重复开相机。真实桥接尚未实现，第一轮桥接结果必须标测试链路，不能宣称正式视觉闭环性能。
- 单进程单调时钟测完整往返；跨进程逐段计时各用本地持续时间，单向/跨设备时间须明确校准时钟或握手误差。30~60秒、预热、500~1000样本、轻载与正常软件负载，输出均值/中位/P95/P99/最大、超时及帧丢弃，基线差值与帧率一起汇报，不先假定微秒级或等价。
- 下一步若实施，提供独立延迟测试入口和CSV/摘要，按一致端到端边界测试。当前完成方案检查，未编译/打包/联网/修改算法。

## 2026-10-08：实现相机Python基线与机械臂通信A/B小测试

- 用户提出直接测相机→Python、机械臂继续A/B，按此制作独立工具。读取规则/上下文/当前状态、相机采集及Unity预览代码、Gateway/打包脚本/原测试、用户TCP PDF只读查询定义，并查官方RealSense SDK的帧时间戳域说明。保留已有运动测量/通信改动。
- 新增ExternalCode/communication_latency_test.py，无导入时设备访问；camera模式测SDK等帧、对齐、数组拷贝和主机时间戳帧年龄估算。hardware_clock不能直接相减，负值/明显异常/墙钟跳变标无效，不把帧率等待或不可用统计当通信延迟0。默认匹配现有1280x720@15的RGB-D设置，不自动降级；可传实际模式，global-time可选临时启用并尝试恢复。
- Gateway新增latency_echo/query且拒绝任务占用；只允许GetPose/GetAngle/GetForce，不收任意命令、不acquire/Stop/切坐标系。生产Dashboard读写计时提供串行锁等待、传输及总处理持续时间；测试查询关闭逐条日志，原StopTrace逻辑保留。
- robot子命令先核对Gateway能力和实际设备地址，在同一Python单调时钟测RTT，采用直连/转发/转发/直连分段，各500样本预热；CSV与JSON给mean/median/P95/P99/max/超时及统计差值。差值为分段统计对比，不假装每请求配对或单向延迟；设备多连接权限不支持时报告失败，不发送RequestControl。
- 新增tests/test_communication_latency.py，FieldRobotHarness补只读端点/拒绝任意命令/不干扰任务，生产网关集成补echo/未连接查询/现有会话不被夺取。6项工具、74项FieldRobot、13项Python-C#集成通过，共93项；集成另跳过默认长时1项。socket只连接本机假服务，经审批；相机使用fake SDK数据，没有打开真实设备。
- SDK及numpy本机可导入，但没有据此宣称硬件测试通过。解决方案编译0错误；最后增量构建0警告不代表原有警告已消失。相关diff --check通过。
- 新增COMMUNICATION_LATENCY_2026-10-08.md并更新PROJECT_CONTEXT；Editor构建后处理复制COMMUNICATION_LATENCY.md，既有顶层Python复制逻辑自动包含新工具。未改场景/算法/版本号/已有构建目录，未打包或提交推送。
- 下一步完整构建Linux并确认新端点；现场关闭视觉服务释放相机、用既有视觉环境执行camera，再打开软件连接静止机械臂执行robot，在轻载/通常负载下比较完整报告。若需要完整曝光/光学响应，应另做同步事件测试，当前帧年龄仅估算。

## 2026-10-14：审查伍老师21.5.wlj新版（仅分析）

- 定位新版于../My project21.5.wlj/My project21.5。读取双方AGENTS、上下文/记录、Git状态/历史；新包HEAD acd0380/wlj，起点5c2ae4f为用户21.5快照，后有10个提交（9月19日至23日）。没有切换分支、编译/打开Unity或修改双方业务代码。
- 以新包开发起点隔离增量，检查操作日志、运行记录/详情新类、Simulation/Mission/ConnectCommander接入点、MainScene/prefab绑定、项目数据与外部程序。增量72个Assets文件/32个C#，新增10个C#。与21.4的全部差异不可全部归为伍老师新增。
- 主要新增：模型/项目字段前后值和文件信息日志；仿真目标/替换/位置参数及真实设备按钮日志；RunRecorder在Data/Runs/RunRecords.db持久化项目运行历史；项目记录按钮/模式筛选/列表/步骤详情及资源配套。修正接头/项目新增被记成编辑的判断。
- 边界：真机全部下发就记成功；步骤Torque/Angle无实测赋值且显示默认0；碰撞/原因接口未接调用；离线流程标为REALTIME；记录详情无运动重放；SelectedObjects仅数据结构。另指出成功ResultReason可能null导致入库后日志报错、pending参数日志不是真正拖动结束合并。
- 关键算法/ExternalCode未有这次提交增量；与当前目录确认碰撞生成/恢复、IK、相机Python一致。新包缺当前统一网关、现场联调、末端实测、实际到位确认与延迟测试等，不能覆盖当前工程。
- 新增详细报告WULAOSHI_21_5_WLJ_REVIEW_2026-10-14.md，仅在我们.codex记录结论，保留新包自带未提交材质/meta/包文件。没有Git提交/推送/代码集成。下一步若用户要移植，应选日志/历史UI并把结果接到当前执行确认，Unity检查列表/详情及旧数据兼容；当前只是静态分析。

### 追问：新版历史是否保存设备实际下发指令

- 复查RunStepRecord/DispatchTask、Dobot发送接收、底盘SendCommand/路径调度、电缸Modbus与LogToFile。新版历史只任务摘要；原有调试日志能保留机械臂发送文本/回复、部分底盘路径JSON，不能泛称“完全没存”。底盘无统一发送报文记录，电缸无逐寄存器/应答记录，不具备全设备完整追踪。
- LogToFile记录路径为PathTool.GetExecutableDirPath()/Logs/Log_日期.log，独立于Data/Runs/RunRecords.db与Data/Operations/OperationLog.db。只补分析文档/本记录，未修改运行代码、未启动设备。

## 2026-10-14：集成前测试版GitHub阶段备份

- 用户授权先上传当前测试版并打标签，再集成伍老师新功能。检查发布分支、远端heads/tags、工作区及忽略规则，远端release/software-v1.0与本地同为4b8f839/v1.11，无远端新提交；当前代码/测试/文档及用户已有字体修改一起保留备份，大模型/运行数据/缓存沿用忽略规则。
- 计划提交当前源码到release/software-v1.0，附注标签v1.12-test.20261014；包含统一通信、现场联调、底盘确认、末端实测和时延测试，不改既有bundleVersion，不虚称实机发布。发布说明见RELEASE_NOTES_v1.12-test.20261014.md。
- 推送确认后新建integration/wulaoshi-21.5-wlj集成分支，测试标签固定在集成前提交。具体推送结果/提交ID将在后续集成记录中补充。
- 上传前核验：恢复dotnet依赖后，CLI因已卸载的VS Code Unity分析器路径而未完成编译（CS0006），未手改生成csproj。改由Unity 2022.3.62f2c1批处理导入/编译，退出码0，无C#错误；motion诊断7项单测通过。GitHub连接在沙盒外重试fetch成功，后续推送按实际远端SHA核验。
- 本地已提交4f849ed（59文件）并创建附注标签v1.12-test.20261014；待上传文件最大约242KB，无新增大模型或运行数据。实际push失败：could not read Username for https://github.com。当前Git无credential helper、无gh登录，SSH代理也无身份；fetch成功仅证明能读取仓库，不代表有写入认证。远端上传尚未完成，标签尚未推送。
- 遵循用户“先上传，再集成”的顺序，尚未创建集成分支或改业务代码。需要用户在原可认证终端推送release/software-v1.0和该标签，或先恢复GitHub认证；确认远端SHA后继续移植操作日志/运行历史。当前仅本记录的阻塞说明尚未提交，不改变已固定的测试标签。

### 用户完成推送，远端备份已确认

- 用户在原终端成功推送release/software-v1.0和v1.12-test.20261014。本轮只读ls-remote核验远端分支及标签解引用均为4f849ed8513d408352e9e95f2171d0fbd567ce8c，上传阻塞已解除。未移动标签或再次提交/推送。

## 2026-10-14：分析testdata四组现场报告（未修改运行代码）

- 用户要求分析../testdata。读取各级AGENTS、近期WORKLOG/PROJECT_CONTEXT、时延/联调说明、四组配置/构建/结果/日志/原始CSV，核对MotionDiagnostics、Gateway、ContactCycle、HybridExit和communication_latency_test源码。保留已有WORKLOG修改；未连接设备、修改原数据或启动新测试。
- Python标准库只读重算：InsertOnly/WithdrawOnly均有10步2mm、193/197个非模拟有效轨迹采样，最后反馈轴向19.997643/19.998346mm；GetPose端点净位移20.000108mm，退出回到初始报告位置。耗时21.062/21.514s、平均轴向0.949565/0.929636mm/s；本轮配置1.2mm/s，不是2mm/s。J1/J6总变化约1.24°，其他≤0.53°，不能用机械臂主体肉眼不明显否认位移。
- 两组每步间隙约0.277/0.291s，加查询/停等使整段均速下降；并非每小步Stop。均4次Stop且PASS，但使用original-timing位置稳定策略，不能据此称旧速度阈值已解决。末端自报微米级误差不作外部精度证明；过程最大横偏约0.17mm，不只看端点0.001mm。机械臂单测未启动电批，不是全流程验收。
- 相机500帧/帧号32～531连续，14.9928fps；时间戳年龄估算平均79.89ms/P95=82.62ms，对齐12.47ms、拷贝0.63ms、等待53.53ms。不能当USB纯延迟、视觉闭环或经Unity新增时延。
- 机械臂延迟正式两路线均0样本：首条direct预热约1001ms读到EOF（Robot disconnected），不是5s超时或有效慢响应；根因仍需控制器/Unity同期连接日志。只有本机echo100次平均15.08ms/P95=18.19ms，不足以算转发增量。建议先核对并发连接/只读会话，必要时分时基线；不自动夺控制权。
- 新增详细TESTDATA_ANALYSIS_2026-10-14.md，仅修改分析文档及本记录，无控制/场景/配置/版本号改动，未编译/打包。当前现场分析完成，伍老师集成仍待后续继续；Unity本轮无需验收新增代码。下一步优先补机械臂A/B有效数据，并以末端固定机位刻度确认现场运动；按已有批准方案继续选择性集成日志/历史，不整包覆盖。

### 追问：如何判断主要沿Y移动20mm

- 复核插入motion.csv的stage_begin/stage_end及末段实际反馈、MotionDiagnostics与Gateway坐标链路。依据同一User=0、Tool=1的GetPose返回TCP位置作差：ΔXYZ=[-0.048,+20.000,+0.045]mm，而非根据关节角变化猜测、Unity画面或请求步长推算。严格表述为净位移主要沿User=0坐标系Y正向约20mm，不是路径完全无横偏。
- 下发本意是工具局部-X插入，RelPointTool按当前工具姿态换算成User坐标目标；当前姿态该方向近似User+Y，不是硬编码始终沿Y，也不是工具Y/UnityY。TCP为Tool=1所定义参考点，物理刀尖位置取决于工具标定。仅补解释记录，未改运行代码、连接设备或重跑测试，暂无新增Editor验收项。

## 2026-10-14：选择性迁入伍老师21.5.wlj日志和运行历史

- 用户批准迁移。重新读取规则、记录/上下文及对比报告、来源增量和相关CRUD/UI/控制入口；当前仅分析文档已有修改，一起保留。由已上传4f849ed创建integration/wulaoshi-21.5-wlj，没有移动测试标签或改发布分支指针；来源工程保持原样。
- 迁入模型/项目编辑字段前后值、文件信息、网格数量、目标/接头替换、运行/设备按钮及参数变更操作日志；新增/编辑判定修正。PendingParamLog改为显式加载基线+空闲0.6秒/关键操作Flush，观测方向退出也收尾。新增日志类别保持旧枚举数值。
- 新增RunRecord/RunStepRecord、RunRecorder、RunHistoryCapture和各入口History partial。运行/步骤/收尾按项目持久化，深拷贝参数、同项目/来源续跑、runId隔离迟到回调、首因保留、未确认状态及IO失败进程内重试。LiteDB实际单测发现空字符串可读回null，查询层兼容，避免原成功原因空引用。
- 复用wlj TaskList/RunTypeChose/RunRecordItem/StepDetailPanel/StepCellItem及两种prefab/图标，RunHistoryPanel按需绑定项目记录按钮。MainScene/RunScene不改，50条分页、模式筛选、中文字体、垂直/横向滚动、长摘要详情和返回；力矩/角度缺实测显示未采集，详情不运动重放。只移植实际有闭环的功能，不加入SelectedObjects/SceneModel.Time空结构或无关材质。
- 仿真在预计算失败/IK失败/目标结束/复位时记录；离线全流程标SIMULATION/离线模拟并记录各阶段和收尾；原下发只记Dispatched非验收到位；现场记录模拟视觉、真实阶段及最终停止结果并链接报告。新Dobot.History只读新鲜collision标志分类。FieldWorkflow执行器保持原样，记录在面板包装层；原升降超时策略不变。
- 日志目录初始化纳入异常保护，不因写盘失败阻断控制调用；原停止请求优先于额外日志IO。核心Gateway/Commissioning/Feedback/MotionDiagnostics、FieldWorkflow/Sequence、底盘确认、碰撞/IK、场景、ProjectSettings和Python等17文件与测试标签逐字节相同。没有新增运动命令、放宽许可或修改同学算法。
- 验证：RunHistory真实LiteDB25项、OperationLog7项、FieldRobot77项、FieldWorkflow15项、Chassis13项、Python38项通过，合计175通过、另1项长时测试默认跳过。底盘Harness补无IO日志替身，现有执行器测试未引入历史库耦合。Unity批处理编译及预览UI绑定/中文/窄屏滚动/结果/详情/返回检查通过；未使用实际项目数据库或设备。新增Editor菜单Tools/Validation/Wulaoshi 21.5 migration可重复只读预览验证。
- 修复中间验证问题：项目已有同名MenuItem类，Editor验证属性改全限定UnityEditor.MenuItem；预览场景父节点不激活时测试查询改includeInactive，非运行时控制错误。diff --check通过，保留Unity自动生成meta；没有手改生成csproj/缓存。
- 新增迁移说明WULAOSHI_21_5_WLJ_MIGRATION_2026-10-14.md，更新PROJECT_CONTEXT和FIELD_COMMISSIONING操作。源码迁移与无硬件验证完成，尚未commit/push/打包/现场验收。
- 下一步用户Editor进入测试项目执行仿真/离线，退出后从项目“记录”验收筛选/分页/长错误/详情返回/重启保留，确认原碰撞显示和实时同步未变；再完整Linux构建并按原指南实物验收。未测力矩实测接入、真实视觉、全指令归档和机械臂直连延迟故障不在本轮完成范围。
- 最终核对MainScene层级ListPanel→ProjectTabPanel→ProjectManage，历史UI改为挂在原ProjectTabPanel内，菜单切换自动跟随父面板隐藏，不残留覆盖模型/权限页。项目删除确认明确同时删除运行历史。所有新增资源meta齐全、GUID无冲突，两个prefab依赖引用齐全；最终Unity预览验证退出码0，未产生生产历史数据库或修改场景。

## 2026-10-14：审查真实运行接入拧紧流程和按钮职责（仅方案）

- 用户报告通信中转测试已成功，要求先审查正式集成想法，不实施。读取各级AGENTS、上下文/近期记录及Git状态，核对Simulation.StartRun、ServoTighteningController、FieldCommissioningPanel、FieldWorkflowSequence、ConnectCommander.FieldWorkflow/旧SendArmRoutine、Python ContactCycle和服务启动。保留当前integration/wulaoshi-21.5-wlj的全部迁移改动。
- 当前启动程序为Python服务启动/连接/关闭；开始拧紧与反转回位分别发forward/reverse，仅电批手动动作，不是完整卡入/退出或机械臂复位。服务启动会尝试连接并复位电批，不能泛称完全无设备交互。完整auto_cycle已在现场入口，正式StartRun仍是旧轨迹下发/离线模拟分流，尚未串接真实接触周期。
- 建议正式开始运行统一编排设备粗定位、实际到位交接、模拟视觉、卡入—拧紧—退出、机械臂返程和下一目标，自动准备/复用Python服务；沿用同学算法及Unity唯一机械臂通信入口，不复制第二套控制器。若原启动程序按钮要触发动作，应明确改名为单次拧紧流程，与仅启动服务分开，且要求已完成对位/安全许可。
- 保留手动拧紧/电批反转供调试恢复，自动流程期间互斥禁用；停止始终可用并路由到当前执行者，取消后续任务并停止相关设备，停止未确认不解锁、不自动复位/续跑。现有停止仅在FieldWorkflowOwned时转现场总停止，旧正式下发不能假定已被覆盖。
- 集成前须处理originalContactTiming当前禁用③④的粗定位/交接兼容问题，核对精调及退出后到原返程轨迹的连续性；不能仅连接一个按钮或解除限制。结果按本次cycle_id/目标绑定，命令入队不算成功；NG策略保留算法约定（现有部分NG会先退出再返回失败），不推进下一目标。
- 本轮只补本记录，未修改运行代码/场景/配置/版本号，未编译、连接设备、提交或推送。方案审查完成，等待用户确定单次按钮语义及批准实施；下次从可复用执行服务和正式入口接线开始。当前无新增Editor验收项，实施后需验收按钮互斥、阶段显示、完整周期/返程及停止首因记录。

### 续：粗定位到位后人工继续的半自动方案（尚未实施）

- 用户要求先认真审查，不修改实现：开始运行只推进到当前目标粗定位确认，等待按钮后跳过未完成的视觉、执行完整接触周期、返程、下一目标再等待。读取规则/上下文/记录和Git状态，核对Commissioning的MoveFieldJointsAsync、Gateway健康检查、FieldWorkflowSequence及旧SendArmRoutine/底盘确认。保留全部未提交迁移内容，本轮只补记录。
- 区分现状：正式旧机械臂下发仍估时等待；现场到位条件为反馈年龄0～0.25秒、无报警/碰撞、mode=5、应答后反馈sequence、匹配本次motionId、六轴实际关节与目标误差均≤jointToleranceDeg（默认0.2°），条件持续0.3秒，超时失败（默认90秒）。不把ACK/估时/Unity显示/interval_elapsed当到位，亦非旧QDActual阈值判断。关节到位不证明工具尖端对准实物接头，需标定和人工对位确认。
- 建议同一任务会话增加等待人工继续状态，保留执行占用与反馈监控，不把等待实现为结束任务/调用故障Stop。当前点成功、返程完成后可自动粗定位下一点，但每点均重新等待；按钮明确为确认对位并继续拧紧，不能调用仅forward的手动电批按钮。该模式不执行模拟J1/J2偏移、不伪记视觉成功。
- 继续前重检反馈/空闲、暂停姿态、坐标系与工具服务/接触许可；双击只推进一次，绑定runId和targetId。暂停期间故障/停止使该许可失效，不能把Stop当继续；若人为改变位姿须重新验证对位及返程连续性，不能沿用旧许可。观察确认应在安全区域进行，暂停不是人员进入工作区的安全许可。
- 仅完整卡入—拧紧—退出周期成功后才进入经核对的返程和下一点；失败/超时/通信异常不推进。原节奏多目标限制、粗定位执行节奏与接触后返程衔接仍须处理，不能直接移除限制或逐点新增Stop。底盘有状态完成确认；升降沿用原超时可继续策略，不将整机包装为严格全部到位已验证。
- 本轮未改运行代码、场景、配置或版本号，未编译/打包/连接设备；当前无新增Editor检查。下次获准实现后先做等待/重复点击/姿态改变/停止失效/周期失败不推进的无硬件回归，再验收GUI与单目标实物流程。该阶段仅验证人工确认的半自动编排，非真实视觉或无人值守装配验收。

### 续：澄清逐点等待与整段末端到位确认

- 用户担心实际反馈确认会破坏原连续轨迹。只读核对规则/上下文/记录/Git状态、ConnectCommander.SendArmRoutine、DobotController.MoveJoints、FieldWorkflow.ExecuteFieldTaskAsync、Commissioning.MoveFieldJointsAsync，并重新阅读用户V4.6.0 TCP PDF的平滑过渡、MovJ、GetCurrentCommandID章节。未覆盖已有迁移改动。
- 确认具体差异：普通MoveJoints使用MovJ cp=50配合估算发送间隔；现场执行foreach逐点await MoveFieldJointsAsync，而该方法发送cp=0并等待本点空闲/角度误差合格持续0.3秒。因此直接搬用现场逐点实现确实会形成停等，前一轮不能仅描述到位判据而忽略这一执行差异。读反馈本身不是停顿原因。
- 修正拟议半自动方案：区分控制器接受应答和物理到位，段内保持有序连续下发/受控队列与在线健康监测，不把每个过渡点作为静止关卡；仅粗定位/返程等阶段交接末点严格核对本段最后命令ID、新鲜反馈、空闲及最终关节误差。进入人工等待前不得预排后续运动，不靠人为缩短间隔推断队列/运动完成。
- 厂家文档说明cp影响当前与下一运动的过渡，返回ResultID表示已接受排队而非完成；速度/加速度会影响平滑曲线。原cp=50不是误差50毫米或已认证路径保证，不能盲目增大cp/无限堆队列；保留已有经验证节奏并核对平滑后的碰撞余量。末点停止交接不等于逐点发Stop，接触Python算法不在本次讨论中改写。
- 仅更新本记录，未改运行代码、编译、操作设备或提交推送。当前完成解释和方案修正，无新增Editor验收项；后续实施需回归段内不逐点停等、应答拒绝/队列失败、末点未到位不放行、停止取消与返程衔接，再现场核对连续性。

### 续：cp=50是否只插值而不改变路径

- 只读核对规则/上下文/记录、Git状态、普通MoveJoints与用户TCP文档印刷页77～78/MovJ说明。文档明确平滑过渡会不经过中间点，cp曲线还受速度/加速度影响；因此发送点表不变不等于实际路径不变，不能把cp=50解释为严格经过各点的补点插值、50毫米半径或固定误差界限。
- 当前普通轨迹本来使用关节MovJ cp=50，不是本次方案新增；段末反馈确认本身不重算轨迹，但供点节奏/队列及运动参数变化可能影响实际过渡，不能未经验证承诺前后路径逐点一致。MovJ是关节运动，不保证工具TCP沿两点笛卡尔直线；平滑后需关注整臂碰撞余量和关键点准确到位。
- 本轮只补解释记录，保留全部迁移修改，未改运行代码、编译或操作设备，当前无新增Editor检查。后续实施应保持/核对原运动设置与供点条件，阶段末不跨阶段混合；不以cp数值直接推断偏差或擅自增大平滑。

### 续：现有发送间隔盘点与段末确认的关系

- 用户询问cp/段末确认是否取代原间隔，以及原来有哪些等待。读取规则/上下文/记录/Git状态、ConnectCommander定义/下发/子任务切换、FieldWorkflow/Commissioning/Settings、RunScene等场景序列化值及Python ContactCycle/HybridExit。保留所有已有迁移修改，只补本记录。
- RunScene实际保存armJointSpeedDeg=5、armCommandBufferTime=0、armFirstPointWaitTime=10、armMinWaitTime=0.2、armMaxWaitTime=0；与脚本声明默认3/0.5/20不同。旧协程每次调用MoveJoints后等待max(0.2,最大六轴角差/5+0)，max=0表示不设上限；只有缺少previousJoints时使用10秒兜底再限幅。估算5°/s不等于真实SpeedFactor/实际关节速度，Unity调度与串行通信也使其不是硬实时发送周期。
- 原正式组内子任务之间硬编码0.8秒；升降启动0.5秒、轮询0.2秒、超时10秒、末尾0.5秒。RunScene还保存底盘commandBufferTime=0.5/rotTimeBuffer=5/moveTimeBuffer=5，但当前SendChassisConfirmedCore已使用完成状态，不引用这些旧估时字段；底盘状态轮询默认0.2秒。离线动画时间不能当实物发点间隔。
- 现场到位检查50ms轮询、满足条件0.3秒/超时默认90秒，均不是段内发点频率。接触默认2mm步长/1.2mm/s对应每步名义1.667秒（最低0.2秒）及额外查询开销；拧紧前/退出前默认各5秒。现场JSON可覆盖接触/超时值，不与RunScene粗定位等待混为一谈。
- cp负责运动过渡，实际终点反馈负责阶段完成，均不自动替代供点节奏控制。第一轮建议保留经验证的段内节奏并加强应答/有界队列，末尾以实测确认替代估时放行；以后验证可靠队列流控后可替换角差估时/人工调间隔，而不是直接删所有等待或一次塞全部点。
- 未改运行代码、场景/参数、版本号或现有构建，未编译/操作设备/提交推送；本轮盘点完成，无新增Editor检查。提供的数值是当前工程场景保存值/源码默认值，不能宣称等于工控机旧包或运行中临时改过的参数。

## 2026-10-14：实现正式真实运行的连续粗定位与逐目标人工继续

- 用户批准按讨论实施，并询问底盘/电缸完成检测的实测依据。读取项目规则、上下文/历史/Git状态、Simulation/ServoTightening/FieldPanel/FieldWorkflow/Commissioning/Gateway、RunScene发送参数、底盘确认说明及testdata、升降反馈/超时逻辑和现有Harness。保留integration/wulaoshi-21.5-wlj已有全部日志/历史迁移，未创建分支、改标签或覆盖来源工程。
- 新增ArmTrajectoryTiming、ManualTargetGate、DobotController.Trajectory及meta。冻结原角差/估速/缓冲发送节奏，逐条校验ACK，中间MovJ cp50、末点cp0；ACK耗时计入发送间隔，最多16个未确认执行完指令（软件限额，不是API容量声明），停滞失败。段内监控健康/限位/取消，不逐点等空闲或发Stop；仅整段末检查最后ID、ACK后新反馈、空闲、六轴容差持续0.3秒。轨迹全部预检，真实起点不匹配不发运动；新ID不能复用交接前ID。
- ConnectCommander.FieldWorkflow增加半自动计划与执行入口，深复制/明确返程起点，返程末点须回粗定位起点；执行前实际关节须匹配起点。接触退出后不一致即停止，不擅自插入大步补偿或改算法。旧现场逐点执行/原节奏③④限制保留，正式半自动单独走新执行器，Python及Gateway/Commissioning协议不改。
- FieldCommissioningPanel复用原占用、停止、首因和导出管线，新增SemiSingle/SemiMultiple：粗定位→ManualTargetGate→完整ContactAsync→返程→下一目标重新确认。未执行视觉或J1/J2模拟偏移；人工确认仅针对当前任务代次/目标，重复/旧点击/停止/暂停位姿改变不放行，位姿改变会永久失效本关卡。继续前重查末点/坐标系/新鲜反馈及电批就绪，跨会话迟到回调不影响新任务。报告增加trajectory-timing.json及semi-automatic-trajectory-v1-2026-10-14标识，历史明确人工跳过视觉/电缸规则，关键轨迹日志进入原增量诊断。
- Simulation真实StartRun转半自动，原离线分流保留；真实页单步标签改单目标，勾选执行一目标、不勾选逐目标。没有现场显式确认时只打开参数提示。Servo原启停按钮在会话等待期间显示确认并拧紧，其余阶段禁用；人工正反转互斥，停止在服务未就绪时也可用。速度/IP/单目标/模拟选项本次冻结并锁定，未确认停止保持锁，恢复仅解锁不续跑。真实速度用现场JSON，原角差估速不是SpeedFactor。未动场景YAML，删除不再使用的私有runIndex。
- 核实底盘：3055/3056接受应答后观察1020 RUNNING(type7)→COMPLETED(type7)，失败不推进；重跑13项本机假底盘通过。现有记录/testdata/下载日志没有找到此状态完成链路的实机验收证据，不能把旧底盘运动成功说成新完成检测已实测。电缸已有位置比较，但读取失败返回0和超时后继续按用户原要求保留，未改为严格可靠到位；操作说明明确不能宣称整机无人值守完成验收。
- 验证：FieldWorkflow34、FieldRobot96（含新轨迹不中间停等、队列16上限、真实Stop阻止后续下发、ID/起点/反馈异常拒绝、接触占用释放后连续返程）、Chassis13、Python38、RunHistory25、OperationLog7通过，共213项；Python另1项长时默认跳过。所有socket测试经审批仅本机假服务，未连接相机或任何实物。
- Unity批处理因用户已有实例占用而退出，未关闭编辑器/删除锁/强制导入。新增Editor菜单SemiAutomaticValidation提供无硬件预览按钮检查，但本轮未执行；当前GUI待人工验收。独立dotnet恢复使用-m:1成功，通过临时/tmp targets纳入新源并跳过不存在的旧扩展分析器，未手改生成csproj或永久IDE设置；最后main+Editor编译0错误、46警告。新增meta齐全且GUID无冲突，git diff --check通过。
- 更新FIELD_COMMISSIONING操作说明与PROJECT_CONTEXT。源码和无硬件回归完成，未打包、提交、推送或实机验收，旧TEST目录/内部版本号不变。
- 下一步：用户Unity退出Play刷新，确认Console，非Play运行Tools/Validation/Semi automatic toolbar；生成任务、核对真实起点/限位/速度/工具方向和急停，先单目标监护验收粗定位末点等待、停止不推进、一次人工继续完整接触与返程，再逐目标模式。底盘需单独采集运动应答→RUNNING→COMPLETED及取消/失败的现场日志，不忽略短动作或未知状态；电缸可靠失败处理仍为已知边界。

### 2026-10-14：截图定位单目标选项与程序按钮（仅检查/解释）

- 用户询问单目标测试在哪及启动程序是否还有作用，随后要求继续。重新读取规则、近期上下文/记录、Git状态，核对Simulation.StartRun/UpdateModeUI、RunScene序列化Toggle/Text和SetStepRun事件、Servo.ToggleProgram/UpdateButtonState及FieldPanel服务准备。保留全部已有改动。
- 确定上轮改名存在遗漏：Text组件1617142249挂在父StepRun，Toggle1996715701在子ToggleTarget，UpdateModeUI只GetComponentsInChildren导致父文字未改；截图仍显示单步运行并非独立单目标按钮。当前新源码中该选项勾选→SemiSingle、不勾选→SemiMultiple，事件绑定正确。没有据截图断言用户已运行新版包。
- 启动程序在空闲时仍启动/连接后台服务（可能连接/复位电批），不是完整装配；半自动开始会自动准备服务，不需预先点击。只有会话到位等待时原按钮才切为确认并拧紧，其余执行阶段禁用；结束恢复服务启停。未连接设备的截图属于空闲显示，不能期待此时出现继续按钮。
- 本轮只更新检查记录及PROJECT_CONTEXT已知显示问题，未改运行代码/场景、编译、打包或操作设备。下一步若修复，应只向已绑定Toggle的StepRun父节点取标签并补真实层级预览测试，不扫描整个面板误改其他标签；用户当前可定位右侧速度滑条下“单步运行”右边勾选框，但旧TEST包须重新构建，不能用截图标签判断新旧执行逻辑。

### 续：点击开始运行自动打开现场面板的原因

- 用户新截图显示半自动前置提示及真实开始运行说明，核对规则/上下文/记录/Git状态、StartSemiAutomaticAsync、确认框、ReadSettings及限位校验。直接原因是confirmed=false：只将visible设true、提示核对后return，本次点击未进入RunAsync/下发运动；该特定提示能确认当前已走新版半自动入口，不再仅凭旧标签推断。
- 图中设备未连接、六轴jointMin/Max均0是后续启动尚不具备条件的独立证据，不是本次弹窗的直接触发原因。正式入口复用了现场参数及本次许可；这增加了一步配置确认，界面说明需明确，无需改点旧现场①②③④。
- 仅补解释记录，未改运行代码/配置、未连接设备或编译。需先用已核对现场参数及真实限位、连接/准备设备、人工安全确认，再使用右下开始运行；无实物时保留离线模式，不虚构限位或勾选绕过。本轮无新增Editor修改验收项，父节点标签显示修复仍待实施。

### 续：全流程模拟仍执行旧自动路线的检查

- 用户反馈勾选全流程仿真后不像约定的人工继续流程。读取规则/上下文/记录、Git状态，核对Simulation.StartRun提前离线分流、ConnectCommander.DispatchFullProcessValidation/ExecuteFullProcessValidationRoutine及FieldPanel人工等待；保留全部已有改动。
- 确认原因：本轮实施只修改真实入口，旧离线仍自动回放粗定位、七执行器模拟视觉、auto_cycle_sim、返程及下一目标，不进入ManualTargetGate，程序按钮也不切人工继续。不是用户漏勾确认，也不能据此判断真实入口回归失败；上一条建议无硬件用模拟没有明确该功能范围，需纠正解释。
- 如用户希望在电脑演示新流程，应另将离线编排同步为粗定位动画结束→人工关卡→模拟周期→返程→下一目标重新等待，并复用一次性确认/取消保护；不依赖真实连接或放宽限位，模拟结果不作实物到位/接触验收。当前只诊断和记录，未改运行代码、编译、打包或连接设备；该离线同步及父节点标签修复仍待后续实施和GUI验收。

## 2026-10-14：离线模拟同步人工继续，并保留小幅模拟视觉

- 用户明确批准同步，要求模拟视觉有小幅运动。读取各层AGENTS、PROJECT_CONTEXT/近期WORKLOG、Git状态，核对ConnectCommander离线协程/模拟提供器、Servo程序生命周期/按钮/协议、FieldPanel、Simulation标签/切换、V26启动线程与ContactCycle取消及现有测试。保留integration/wulaoshi-21.5-wlj上已有迁移/真实半自动未提交内容；未操作发布分支/标签或来源工程。
- 新增OfflineTargetSession及meta：复用ManualTargetGate、目标/代次绑定一次继续，增加第七轴控制量检查。ConnectCommander离线副本冻结规划与模拟点，逐目标粗定位动画→关卡→小幅精调→auto_cycle_sim→沿精调点反向撤回→原返程→下一点新关卡；七执行器默认原小幅偏移保留，不重写视觉/拧紧算法。动画控制量不是实物反馈，结果/历史显式标模拟。
- 统一嵌套离线协程驱动以捕捉异常并收尾；取消贯穿人工等待与Python周期，启动中取消须等启动结果再清理，场景销毁也处理迟到的本次模拟进程。冻结/锁定本次输入与跟随选项；ClearAllTasks在模拟占用中先取消，不改执行中的缓存副本。运行失败不返程、不进入下一目标。
- Servo新增OfflineWorkflowOwner、StartSimulationProgramAsync及模式回执核对；等待时原按钮为继续（模拟），其他阶段禁用，正反转互斥，停止在Python尚未就绪时也可用并只取消模拟。FieldPanel显示轻量状态/继续/停止，不混入实物许可大面板。Simulation修复StepRun父文字漏改，并补对应Editor预览断言；不改场景YAML/ProjectSettings。
- 检查发现旧StartProgramAsync会启动tcp_receive并连接/复位电批，旧ContactCycle模拟stop还会发无主Gateway Stop，故同步增加隔离保护而非只改动画：V26设置SERVO_SIMULATION_ONLY、返回simulation_only，不启动实物接收/命令/终端键盘线程，底层发送函数同样拒绝、命令白名单只准模拟；真实默认不变，C#拒绝混用服务模式。模拟取消仅设置cancel并清理带token的模拟会话，不发无主实物停止；真实停止仍中断Gateway并停止电批。
- 修改文件：ConnectCommander.cs、ServoTighteningController.cs、FieldCommissioningPanel.cs、Simulation.cs、Editor/SemiAutomaticValidation.cs、V26脚本、servo_contact_cycle.py；新增OfflineTargetSession、tests/OfflineWorkflowHarness、test_offline_isolation.py、smoke_offline_service.py；扩展FieldWorkflowHarness与test_motion_diagnostics测试桩。更新本记录、PROJECT_CONTEXT和FIELD_COMMISSIONING操作说明。
- 无设备验证：FieldWorkflow42、OfflineWorkflow12（编译原生产协程提取段，Unity/服务依赖替身；两目标等待/小幅动画/深副本/双击/失败/姿态改变/点击时首因不被取消覆盖/取消/迟到启动）、FieldRobot96、Chassis13、Python46、RunHistory25、OperationLog7通过，共241项；另1项长时默认跳过。首轮Python网络测试被沙盒拒绝，获准仅127.0.0.1后复跑通过；期间修正AST测试桩缺失新标志和Python3.8无ast.unparse兼容。真实V26隔离子进程+实际C#假Gateway在临时目录完成SIMULATED_OK、取消、6类实物命令拒绝，假电批监听器确认零连接；结束仅清理本次子进程/临时测试目录。未连接任何实物或相机。
- 独立main+Editor C#编译0错误47警告（主要反序列化字段未赋值等已有告警，新标志同类），通过/tmp临时targets纳入新文件，未手改生成csproj/永久IDE设置。git diff --check通过。Unity已有实例占用，未强制关闭/批处理/修改锁；预览菜单与真实Play界面未执行，源码及无硬件回归完成，不宣称GUI/实机验收。
- 未打包、提交或推送，旧TEST目录与版本号未变。下一步用户退出Play等待导入，非Play可跑Semi automatic toolbar菜单；生成任务、勾选全流程验证（模拟）、开始运行，核对每点等待与底部继续（模拟）、小幅精调、返程后再次等待、取消/失败不推进及模式服务不混用。真实流程仍是人工跳过视觉不模拟偏移，不能把离线成功当实机到位/视觉/拧紧验收。

## 2026-10-14：新增底盘新/旧模式兼容开关

- 用户担心现场新状态确认不兼容而无法测试，要求手动切换新旧模式。读取各层AGENTS、PROJECT_CONTEXT/近期WORKLOG与Git状态，核对当前底盘/FieldWorkflow/Settings/FieldPanel/Servo/历史/测试、git show v1.10的旧路径公式、RunScene实际0.5/5/5/0.2/0等待参数和底盘完成/操作说明。保留integration/wulaoshi-21.5-wlj上所有迁移、真实半自动及离线同步未提交内容；无分支/标签/远程写入。
- 新增ChassisLegacyTiming及meta，原弧度或距离除速度+通用/阶段缓冲、最小等待公式，默认取当前RunScene旧节奏；旧最大等待原先可截短耗时，本次安全处理为拒绝截短、单段600秒硬边界。FieldCommissioningSettings新增默认false的useLegacyChassisTiming和嵌套legacyChassisTiming；缺字段旧JSON保持新模式，缺嵌套配置补默认，Copy保留模式并深复制等待参数。
- FieldPanel在现场参数中提供旧模式勾选框，切换撤销本次许可，须保存参数/重新安全确认；执行或停止锁定中拒绝切换。会话冻结模式/等待，ConnectCommander共用原几何/平动3055/旋转3056与方向，按模式分发；当前段复制速度/路径和时间，不随Inspector/规划缓存改动。新模式失败不自动降级，不自动重发运动。旧模式保留发送匹配应答和取消/拒绝/断线/超时保护，不回退fire-and-forget。
- RobokitController.ConfirmedMotion增加ExecuteRelativeLegacyTimedAsync，不查询1020，ACK耗时包含在总估时中，等待可取消，失败尝试3003。两模式共用占用和epoch/停止版本保护；FieldConnectedTo新增requireStatus参数，旧模式只要求导航端点，新模式仍要求状态与导航端点，规范化IPv4-mapped IPv6避免端点误判。未新增未知硬件API或改包结构。
- 旧模式底盘整段估时后，FieldPanel以独立ManualTargetGate等待人工核对位置/朝向与停稳，未确认不进入升降/机械臂；实际关节快照仅保护机械臂姿态，不伪作底盘反馈。Servo原程序按钮在此阶段为“确认底盘”，不同于后续粗定位的“确认并拧紧”；双击、停止、旧代次、反馈/连接异常不放行。原离线流程不走此分支。首次安全确认补充底盘已停稳/无其他任务要求。
- TrajectoryTask新增非序列化dispatchEvidence，FieldPanel/ConnectCommander.History日志与历史区分状态确认、旧估时和人工确认，旧模式不记“设备自动执行完成已确认”；底盘关键日志追加到原增量报告，configuration.json/历史参数保存选择和时间。
- 修改：FieldCommissioningSettings、RobokitController.ConfirmedMotion、ConnectCommander、ConnectCommander.FieldWorkflow、ConnectCommander.History、FieldCommissioningPanel、ServoTighteningController、Editor/SemiAutomaticValidation、FieldWorkflow/FieldRobot/Chassis/OfflineWorkflow测试及提取脚本；新增ChassisLegacyTiming。更新CHASSIS_COMPLETION、FIELD_COMMISSIONING、PROJECT_CONTEXT和本记录。不修改场景YAML、ProjectSettings或Python算法。
- 验证：假底盘21项（原13+旧模式8：零1020请求、平动/旋转/原等待、并发拒绝、停止、拒绝、错误流水号、断线/无应答），FieldWorkflow50、原离线/实际路径提取Harness19（新增选路、模式/时间/速度/路径冻结、证据、新模式失败不降级及段间取消），FieldRobot96、Python46、RunHistory25、OperationLog7通过，共264项；另1项Python长时跳过。socket仅获准127.0.0.1假服务，未连接任何实物。测试中发现mapped地址核对误判并修复，补入新源依赖。
- 独立main+Editor编译0错误47警告，临时/tmp targets纳入新类，未手改生成项目/永久IDE设置；git diff --check通过。尝试Unity批处理执行无硬件预览仍被项目已占用拒绝，未关闭用户编辑器/删除锁/强制Play，不能声称GUI验收完成。Editor预览已补“确认底盘”标签/互斥/重复点击/选择写回JSON并撤销许可断言，待人工执行。
- 已完成源码及无硬件回归；未打包、提交、推送或实物测试。下一步：Unity退出Play等待导入，现场参数切换/保存/重新启动验证模式记忆与运行中禁用；先监护单目标，旧模式估时后确认底盘位置/朝向与停稳，再检查升降/机械臂粗定位及后续拧紧人工关卡。新状态完成链路仍需实机RUNNING→COMPLETED日志；原协议包/流水号/ACK不匹配不会被此开关绕过，升降既有超时策略仍未改变。

## 2026-10-15：诊断±360范围仍触发相邻关节差超限（未改运行代码）

- 用户提供现场截图：提示“规划路径相邻关节差超限”，JSON中maxJointStepDeg=5，并说明各轴上下限±360。读取规则、上下文/近期记录和Git状态，核对FieldCommissioningSettings、ConnectCommander.FieldWorkflow的计划预检、ExtractArmJoints及FieldPanel启动顺序；保留所有已有未提交修改。
- 确认报错来自应用SnapshotFieldPlan对同轴相邻规划值的绝对差检查，不是CheckJoints的绝对范围检查，也不是厂家返回的限位报警。±360约束目标角度范围，5°约束每对规划点差值；起点到首点、粗定位/返程均可能触发，本次选中计划会在运动与BeginReport前检查。ExtractArmJoints将缓存弧度转为度后比较，不涉及底盘模式。
- 截图/现有泛化提示未包含目标、阶段、点号、轴号和前后角度，因此不能判定具体超限点，也不能断言轨迹错误或现场角度读取错误。需下一步经用户批准补精确诊断，再区分点过疏、路径拼接或角度表示跳变，不能盲目放宽5°或把所有真实软限位假设为±360。
- 本轮仅记录和解释，未修改代码/参数/场景、编译、打包、提交推送或操作设备。当前完成报错类别定位；具体触发点仍待轨迹数据/诊断。Unity现场无需因本轮重新打包；后续获准加日志后需重新部署并复测精确提示。

### 续：参数改10/100仍失败，与本机相同目标点位的说明

- 用户新截图报错已变为“相邻关节目标最大差值必须在[0.01,10]内且为有限数值”，并确认现场目标点位与本机模拟一致。重新读取规则/上下文/记录/Git状态，核对Settings.Validate、Simulation.StartRun分流、FieldWorkflow及Trajectory二次检查；保留既有未提交修改。
- 存在两层软件保护：参数本身硬上限10；通过参数校验后才按maxJointStepDeg检查规划相邻角差。100必然先触发前者；当前源码精确有限值10应通过参数范围校验，若现场10仍报这条，需核对实际读入值/现场构建，不能断言轨迹差必然大于10。上一条解释遗漏了参数硬上限，应明确纠正，不能继续让用户盲改。
- 同一目标点位也可能模拟通过而真实入口拦截：离线DispatchFullProcessValidation直接回放，没有调用真实SnapshotFieldPlan/ExecuteFieldTrajectoryAsync的同一小步长预检。不能据此认定用户选点错误，也不能把“同一目标”当作已经核对过起点、采样点表及角度映射完全一致。
- 5°默认及10°参数上限是应用加入的通用防异常跳变策略，不是厂家API运动上限；正常大角度MovJ不能仅据这项认定为错误。后续应经批准调整预规划轨迹的步长策略并提供具体读入值/目标/阶段/点/轴/角度诊断，真实软限位、起点一致性、反馈/故障/取消/终点到位保护不随之取消。当前仍无触发点数据，未执行放宽/移除代码、编译或硬件测试；无新增Unity验收操作。

## 2026-10-15：快速分析testdata/1的新现场日志（只诊断）

- 用户称新数据在testdata/1，且换上次成功版本仍失败。读取规则/上下文/记录/Git状态，定位实际路径wulaoshi/testdata/1（不在项目根且被默认忽略）；核对两份result/config/build/run/stop/cycle-failure/motion及10月8日成功报告、Gateway坐标切换、Servo服务生命周期和用户Dobot TCP V4.6.0 PDF工具坐标章节。保留未提交代码，本轮仅更新记录/上下文。
- 15:45:45（UTC报告074545-60ea0caa）为InsertOnly，maxJointStepDeg=10合法，失败是Python本机服务配置请求Connection refused：46.786服务ready，46.867已安全关闭，46.901配置请求失败。存在服务就绪后被提前关闭的生命周期问题；源码UpdateButtonVisibility在真实UI隐藏时自动StopProgramAsync且不排除FieldWorkflowOwned，属于可疑触发路径，但日志没有调用来源，不能断言必由它或其他实例触发。
- 15:46:11（074611-6a34bde2）为InsertOnly，Python配置成功，User(0)返回0并确认，随后Tool(1)返回-1导致获取阶段权限失败；cycle-failure首因及result均一致。用户PDF印刷第21页明确Tool返回-1表示工具坐标索引不存在，不应将通用错误码猜成速度/运动/刚才步长阈值。Tool(1)指机器人工具坐标系，不是电批的TCP连接编号。未进入插入ServoP阶段，motion.csv仅表头；后续Stop/停止锁存是清理，不是首因。
- 对比10月8日105135-3155dc3e、105240-f2a927cf：同样toolNumber=1，Tool(1)均返回0并FRAME_CONFIRMED，实测单阶段成功。当前控制器对1号坐标系的认可状态已与上次不同；具体是否工程切换、标定删除/未保存/载入不同配置尚需示教器只读截图，不能直接改0或新建零偏移工具冒充已标定工具。旧软件不会恢复控制器坐标系或共用配置。
- 两份新报告build-info完全相同（assemblyId=67c0a3eb-3d83-4f61-a5d1-cfe7d275f5ca），目前拿到的是同一构建数据，不能据此审查用户所述旧包复测。另有Tool拒绝之后的OperationLog LiteDB ReadFull PAGE_SIZE错误，属于独立日志存储问题，非本次首因；未删除/修复任何数据库。
- 已完成这两份日志的首因与上次对比，未改运行代码/参数、编译、重跑设备、提交/推送。下一步先只读核对示教器工具坐标系列表与1号标定是否存在/已保存，必要时补旧包失败报告与服务关闭来源诊断；现场确认前不绕过Tool错误、不默认切0、不继续发送接触运动。后续若批准修服务生命周期，需测试现场流程占用时不因UI隐藏误关服务，并保留真实停止路径。

## 2026-10-15：核对本机仿真规划关节坐标为什么触发步长限制（只诊断）

- 用户表示末端TCP问题已解决，要求检查仿真输出机械臂坐标与限制的关系。读取各层AGENTS、PROJECT_CONTEXT/近期WORKLOG、Git状态，核对MissionController.DeepPrecomputeAll、BITStarPlanner.Plan/IsValidConnection、ConnectCommander.AddArmTask/ExtractArmJoints/离线逐帧动画、FieldWorkflow计划预检、Settings.Validate、DobotController.Trajectory、RunScene的轴索引/初始姿态，以及本机Editor.log。保留全部既有未提交代码；未再次展开工具坐标故障或操作控制器。
- Editor.log对应当前My project21.5工程，最近目标1起始compact为a0～a5 joint1～6约[0,45,-90,-90,-90,0]°，a6 joint10为升降0米；目标六关节约[48.7931,-32.9966,34.6410,-1.7361,-254.3646,-41.5681]°。原日志只留四位弧度小数，所有换算角度均为近似。六轴相邻差依次约48.7931、77.9967、124.6412、88.2641、164.3644、41.5681度；无整圈边界跳变也足以触发，不能继续泛猜角度读错。
- 日志明确“直线是否无碰撞: True”“IK候选1可直连”；Plan直接返回起终两个compact点。AddArmTask仅对单点解插值，两个及更多点原样复制；当前粗定位点1→2会首在J1触发>5/>10，最大变化为J5约164.36度。起点至首点基本相同，此次不是从真实反馈起点接入导致。真实预检检查的是关节度数，不是末端XYZ/TCP，也不是升降轴。
- 离线全流程ExecuteActuatorPlanRoutine在两个缓存点之间SmoothStep逐帧改Control，原仿真ArmController也逐步StepTowards/Lerp，画面的平滑中间帧并未写回taskPlaylist。真实预检只看缓存点，所以同一目标可模拟运动但被新检查拦住。另发现single-IK/显式复位采用固定10点，也未根据总角差自适应保证5/10度步长；本轮未改这些分支。
- 在/tmp/trajectory-step-diagnosis-20261015-O259sI创建临时Probe（非项目运行代码），链接当前生产FieldWorkflow/Settings与现有FieldWorkflowHarness的Unity/设备替身，解析日志端点重放SnapshotSemiAutomaticPlan：5和10参数校验及±360绝对范围均通过，随后精确复现“规划路径相邻关节差超限”；100精确复现参数[0.01,10]范围错误。只在临时内存将同一关节线段均分33段后通过5度预检，粗定位34点/逆向返回35点；没有调用任何设备/网络方法。此比较不作实物安全验收或实际路径/速度等同证明。
- 结论：本机该计划的稀疏端点表示与新加微步阈值不匹配，不是用户选错目标，也不是±360不起作用。后续经批准应在规划→执行适配层按线段采样，或拆分已规划粗定位与微调的步长策略，并让模拟/真实共用诊断、记录目标/阶段/点/轴/角差；保留实际软限位、起点核对、反馈/故障/停止/段末到位保护。改变点密度需同时评估原发送节奏与cp，不承诺真实路径精确不变。
- 本轮只更新WORKLOG和PROJECT_CONTEXT，项目运行代码/场景/配置、实时任务缓存、限位、旧TEST包均未修改；未打包、提交推送、连接硬件或触发Unity Play。临时诊断编译与执行成功，git diff --check检查记录；无需用户本轮重打包。下一步若实施修复需另获授权，并在Unity验证轨迹/返程的精确预检和离线演示；现场具体轨迹与本机是否逐点相同仍需导出，不能把本机日志数值冒充现场采集。

## 2026-10-15：实施规划机械臂路径自适应采样，解决稀疏端点被小步长拦截

- 用户明确批准修改。重新读取各层AGENTS、PROJECT_CONTEXT/近期WORKLOG和Git状态，检查规划输出/任务副本/真实执行器/发送节奏/离线动画、现场报告与现有测试；保留integration/wulaoshi-21.5-wlj上全部既有迁移/半自动/底盘开关未提交内容。本次只改采样适配与对应诊断/测试/说明，不改同学拧紧算法、工具标定或底盘通信。
- 新增Assets/ArmTrajectorySampling.cs及新meta：compact数组按六机械臂转动轴rad→deg计算最大角差，ceil(delta/配置步长)逐条原线段自适应细分；保留所有原拐点、端点和轴顺序，对额外控制量保持原单位线性插值，不当关节角决定点密度，不做±360折返/IK重求。深拷贝原点与采样点并保存来源/份额；非有限数值/维度/索引/步长错误拒绝，含float 0.01边界处理及每任务100000点上限。
- ConnectCommander.FieldWorkflow在真实计划副本适配粗定位与两类返程，执行前仍逐采样点检查绝对限位/相邻步长。先验证返程声明与粗定位终点，既有容差内统一起点后采样，缺声明且首点不匹配拒绝自动补接；自动逆向返程显式声明起点，跨目标起点与原复位终点核对不变。空点在逆向克隆前给出源点诊断。ExtractArmJoints改双精度180/Math.PI，避免float换算边界误差；不改映射符号/偏置。
- 原角差÷估速＋缓冲及最小/最大等待在每条原规划段上算一次，新增采样点按份额分摊，避免补点倍增固定缓冲/最小间隔。DobotController.Trajectory接收并复制对应间隔，核对点数/非负有限数值，执行器仍拒绝未经采样的大步跳变，精确记录目标/阶段/点/轴/前后角/差值/发送间隔。保留逐条ACK、中间cp50、末点cp0、16条待确认窗口与停止/反馈保护；段内不逐点等待停稳或Stop，仍只在末条确认本次ID/新反馈/空闲/六轴误差稳定0.3秒。
- 全流程离线在各机械臂段执行前复用采样检查（默认5度，不依赖实物许可/限位），动画保持沿原线段逐帧插值，不给每个补点重复播放原0.25秒；保留人工继续/模拟精调/周期/返程/取消收尾。FieldCommissioningSettings注释及FieldPanel界面明确maxJointStepDeg是规划采样密度，通常保留5，不需改100；单步微调限制未放宽。
- 正式半自动新增trajectory-plan.json：起点、原始与采样六轴角度、点号、来源点/份额、原最大角差/轴、发送节流；末点节流0明确不是跳过实际到位。trajectory-timing.json补分摊说明，build-info标识升级sampled-trajectory-v2-2026-10-15。Editor/SemiAutomaticValidation补Unity JSON往返断言，不访问设备/生产DB；本轮未操作用户Unity实例/Play，预览菜单与实际GUI仍待人工运行。
- 修改文件：新增ArmTrajectorySampling及meta；ConnectCommander.cs、ConnectCommander.FieldWorkflow.cs、DobotController.Trajectory.cs、FieldCommissioningSettings.cs、FieldCommissioningPanel.cs、Editor/SemiAutomaticValidation.cs；新增tests/FieldWorkflowHarness/ArmSamplingTests.cs并扩展FieldWorkflow/FieldRobot/OfflineWorkflow的csproj/测试；更新FIELD_COMMISSIONING操作文档、本记录与PROJECT_CONTEXT。不修改场景YAML、ProjectSettings、持久JSON、Python、真实硬件或wlj来源工程。
- 无硬件验证：FieldWorkflow101（原50＋采样51；含本机实际日志角度两点→34点/10度→18点、自动/十点显式返程、拐点/端点保持、来源冻结、七轴/偏移、角度不折返、缓冲/最小最大值不倍增、缺/错起点/末点拒绝、非有限/维度/爆量及精确诊断）、FieldRobot105（原96＋适配9；假反馈中间点不动仍能连续下发12点，仅末点确认；无新增Stop；坏间隔零运动、末点不到失败）、OfflineWorkflow22（原19＋稀疏路径动画时长不倍增/人工继续保留/坏输入清理3）、Chassis21、Python46通过另1长时跳过、RunHistory25、OperationLog7，共327通过＋1跳过。socket初次被沙盒禁止后，仅获准127.0.0.1假设备复跑；未连接机械臂/底盘/电批/相机。
- 独立main+Editor编译0错误47既有警告，先restore补缺失缓存，再通过/tmp/arm-sampling-compile-20261015.targets临时纳入新文件/忽略不存在分析器，未手改生成csproj或永久IDE设置；首轮发现ConnectCommander缺Math命名空间，已改System.Math并复编通过。新增meta GUID唯一，git diff --check通过。未启动Unity批处理、关闭编辑器、删除锁或修改自动生成源。
- 完成源码、诊断和无设备回归，未打包、提交/推送或实物验收，旧v1.12.7等TEST目录不自动更新。下一步用户退出Play等导入、Console无错误后重新生成任务，可运行非Play预览菜单，再完整构建到新目录；JSON通常保留maxJointStepDeg=5，按实际型号核对软限位/起点/User/Tool。先监护单目标粗定位连续性、末点等待、人工继续接触、返程及停止，再多目标。采样保留规划关节线段，不承诺控制器CP平滑后的TCP几何或实际速度/总耗时与旧包完全一致；升降既有超时策略和底盘完成链实机验收边界仍保留。

## 2026-10-28：准备本版GitHub上传、Linux打包教学与Release说明

- 用户要求先把当前版本打包上传GitHub并教具体做法、附说明。本轮先说明仅检查并提供操作教学，不代用户提交/切分支/推送/打包。读取各层AGENTS、PROJECT_CONTEXT及近期WORKLOG、迁移/现场文档，核对Git状态/分支/日志/标签/忽略规则、ProjectVersion/PlayerSettings/BuildSettings及ExternalRuntimeBuildPostprocessor；保留全部原工作区改动。
- 当前分支integration/wulaoshi-21.5-wlj，HEAD及本地发布分支4f849ed；原有37个跟踪修改、77个未跟踪文件均未提交。git ls-remote只读确认GitHub release/software-v1.0与v1.12-test.20261014解引用均为4f849ed8513d408352e9e95f2171d0fbd567ce8c；新标签尚不存在。未fetch修改引用或访问任何设备。
- 新增.codex/PUBLISH_2026-10-28.md：按保存/暂存复核/commit integration、fetch及ff-only更新原发布分支、附注标签、完整Linux构建、推送/解引用核对、Release附件教学；建议标签v1.12-test.20261028与新输出TEST1028-v1.12-test，不新增远端分支或覆盖旧包/旧标签。明确各阶段失败停止、不force、不add -f、构建与标签代码保持一致。
- 新增.codex/RELEASE_v1.12-test.20261028.md：列伍老师操作日志/运行历史迁移、半自动人工关卡、模拟精调隔离、粗定位/返程自适应采样、连续CP发送、底盘模式开关及trajectory-plan诊断。明确327通过/1跳过为10月15日历史验证，本轮未复跑；最新GUI/实物待验收、原电缸策略、Python服务提前关闭/LiteDB异常仍待核对，不虚称全设备完成闭环或全量报文存档。
- 构建后处理确认会带顶层Python、可选模型、字体、两份现场说明，但不包含系统Python依赖；Player bundleVersion仍1.9.0，本轮不擅自改ProjectSettings。教程区分源码push/tag与Linux tar.gz/Release，完整目录上传附件，排除私人Data/现场配置并保留工控机历史备份。tests/.gitignore的csproj反向规则已核对，不会遗漏新测试工程。
- 仅修改上述两份新文档、PROJECT_CONTEXT和本记录；git diff --check作为文档/现有工作区空白检查。未改运行代码/场景/配置、未连接设备、未复编/复跑测试、未实际构建压缩包或改变Git索引/分支/标签/远端。
- 本轮教学及说明准备完成，实际发布尚未完成。下一步用户依教程保存、检查暂存内容、提交并打标签，Unity Console无编译错误后完整打包；如出现命令/构建错误，先提供输出再处理。现场仍需重新生成任务、核对真实软限位/起点/User/Tool，并监护单目标验收。

## 2026-10-28：审查全部自有通信入口的连接、断开与生命周期（只报告）

- 用户明确要求先检查并报告，不实施修复。读取各层AGENTS、PROJECT_CONTEXT/近期WORKLOG，Git核对当前已为e906217、release/software-v1.0/v1.12-test.20261028，本地远端跟踪同提交且工作区干净，保留用户已完成的提交/标签，不再沿用上一轮未提交状态。
- 检查自有链路：Dobot主类/Feedback/Gateway/Commissioning及相关执行保护，Robokit主类/ConfirmedMotion，LiftCylinder，ServoTightening，VisionImageReceiver，FieldPanel/Simulation/ConnectCommander清理与RunScene连接/断开UnityEvent绑定，Python V26/unity_robot_client/ContactCycle/cr10af/RealSense服务及测试覆盖。旧original/0910/独立工具不误认成当前默认服务；不重核厂家SDK内部或发送未知API，不连接设备。
- 新增.codex/CONNECTION_LIFECYCLE_AUDIT_2026-10-28.md，按C01～C11分级记录触发条件、精确源码位置、影响和建议。高优先：统一断开按钮使底盘在停止排队/确认前关闭通道；电缸重复连接/失败/销毁资源不对称和旧动作跨重连；软件退出不等待异步停止/反馈、Servo退出不等cycle_active；Python启动失败不回滚、设备线程在本机控制口bind成功前启动；电批无限IO和sock_lock阻塞停止/状态路径。
- 后续项：Dobot场景退出缺socket释放、Feedback坏但Dashboard仍好时Connect直接return导致无法单独恢复、UI反馈分支为空/底盘端口灯最后事件覆盖、UI隐藏停服务漏FieldWorkflowOwned、相机掉线后缓存图片仍可200、适配reader关闭异常跳过socket关闭、销毁时Dispose门与在途命令及Gateway非owner会话清理，以及主线程同步TCP连接/电缸Modbus轮询阻塞交互。指出正常安全机制应保留，不宣称所有通信失效或某一现场事故已获证明；用户原电缸超时策略不变。
- /tmp/connection-audit-20261028-NcOfG3创建临时诊断：生产Lift类链接纯假TCP/Modbus/Unity，dotnet复现5条路径；AST提取生产Python函数和小适配类、假Socket/Reader复现3条路径，全程零真实网络/设备/服务进程。临时C#首轮缺Modbus.Message命名空间测试桩，补桩后通过，并非生产编译失败。未复跑327项回归、未做Unity Play/GUI或现场拔线/退出验收。
- 仅新增审查报告，更新PROJECT_CONTEXT和本记录，不改任何运行代码/场景/JSON/版本号，不构建软件或提交/推送。git diff --check作记录检查。已完成本轮审查与报告；下一步待用户批准修复优先项并补假服务连接生命周期回归，Unity人工验证按钮/界面与退出，再监护现场验收。

## 2026-10-28：解释连接卡顿/机械臂双端口断开，并实现日志反馈过滤

- 用户描述任一设备连接失败都会卡很久，询问机械臂是否仅断控制口，并要求在日志上方增加勾选过滤反馈。读取各层AGENTS、PROJECT_CONTEXT/近期WORKLOG及Git状态，保留上一轮审查报告与未提交记录；核对RuntimeConsole完整脚本、Canvas日志Prefab只读布局、Simulation反馈打印、RunScene统一连接/断开绑定及Dobot/底盘/电缸连接入口。
- 已明确解释：统一连接按钮会依次触发三种设备，Dobot构造TcpClient及ConnectFeedback、底盘三端口Connect、电缸Connect都在主线程同步执行，设备不可达/超时可叠加阻塞UI；本轮未擅自实施整套异步通信改造。正常Dobot.Disconnect关闭Dashboard流/client并调用CloseFeedbackConnection关闭反馈流/client、停止循环且清空新鲜度；流程占用先请求停止保留连接。旧角度未清空不代表仍收新反馈，退出场景清理缺口与手动断开不同。
- 修改Assets/RuntimeConsole.cs，在展开日志上方动态创建260×30的Toggle“过滤机械臂反馈（仅日志）”，不改场景/Prefab YAML；默认关闭，收起随之隐藏，标签继承中文字体，组件销毁移除监听/清理新控件。SetRobotFeedbackLogFilter即时重建可见内容，只匹配普通Log类型的反馈更新: Mode=周期消息（兼容中文冒号），不误滤警告/错误、连接/断线、人工检查和StopTrace。
- 新增Assets/RuntimeConsoleLogBuffer.cs与唯一meta：普通/反馈两类各限maxLines、总计最多2倍，输出按原顺序仍最多maxLines；反馈洪流不再挤掉普通日志，隐藏期间只缓存不重建TMP文本，取消恢复仍保留的反馈。只改RuntimeConsole显示，不停止实际反馈/Dobot事件、实时同步、到位/停止判断，也不改变Unity Console、文件/现场报告记录路径；不引入持久配置或未经请求的清除日志操作。
- 新增tests/RuntimeConsoleHarness，直接链接生产Buffer，22项通过：真实消息分类、中文冒号、警告/错误保留、断线/StopTrace/人工检查/其他反馈不误滤、空值、即时隐藏/恢复、千条反馈和普通洪流的缓存上限/重要消息保留、顺序/可见上限、动态缩小及0/负maxLines边界。无Unity/网络依赖；未连接任何设备。
- 独立main+Editor编译0错误，最终47既有警告；/tmp/runtime-console-compile-20261028.targets临时纳入新Buffer并跳过缺失分析器，未手改生成csproj/IDE设置，日志/tmp/runtime-console-compile-final-20261028.log。git diff --check通过、meta GUID唯一。未操作Unity Play/预览，不宣称GUI验收；未修改通信脚本/Python/ProjectSettings、安全策略或已发布标签，不打包/提交/推送。
- 更新FIELD_COMMISSIONING操作文档及PROJECT_CONTEXT、本记录。源码功能与无设备验证完成；下一步用户Unity退出Play等待导入，展开日志确认复选框位置/字体/点击、隐藏/恢复、收起/展开状态和告警保留，机械臂正常反馈/同步继续；工控机旧包需完整重构建。连接卡顿及上一轮生命周期问题仍未修复，后续需单独实施异步/有界连接与统一清理，不把本次日志过滤当通信修复。

## 2026-10-28：按简单有界方案实施通信连接、断开与异常清理改进

- 用户批准开始修改，要求仔细检查但避免复杂框架、保留必要检查并参考主流做法。读取各层AGENTS、PROJECT_CONTEXT/WORKLOG、上轮通信审查、现场说明、Dobot主类/Feedback/Gateway/Commissioning、Robokit主类/ConfirmedMotion、Lift、Servo、FieldPanel、Simulation、相机与Python适配代码、测试及RunScene按钮只读绑定。保留此前RuntimeConsole过滤和全部未提交文档/测试，不覆盖用户其他改动；继续release/software-v1.0/e906217，不动已发布标签。
- 查阅官方Microsoft ConnectAsync、Python socket、Unity2022 .NET及wantsToQuit说明；采用兼容Unity2022的两参数ConnectAsync+WhenAny/取消后关资源，不用新.NET专用重载、自动运动重试或完整状态机。新增DeviceTcpConnection及唯一meta，集中小型建连期限/取消/端点/迟到失败清理；公开原UI方法名保留并提供Task入口。
- Dobot改异步TCP默认3秒、连接去重/同端点复用，反馈失效时空闲下单独修复；正常断开、场景销毁、应用退出对称关闭Dashboard/反馈并取消待连接。RequestControl迟到应答不能复活已断连接。反馈失败/过期和控制流关闭均派发健康变化，Simulation按控制+新鲜反馈汇总状态；断开文案明确不等于停稳。Gateway关闭全部已接入会话，监听代次隔离，保留权限/token/反馈/停止逻辑。
- 底盘三个TCP端口并行尝试、各默认3秒，部分失败不丢失成功资源，按三端口汇总显示并在接收失败时撤销对应状态。连接取消/销毁统一清理。DisConnect遇正式占用/受控运动/停止在途先请求停止保留通道，停止应答失败不假断开；提供StopMovementAsync供总停止等待3003匹配应答，但未把它当物理停稳。请求写改有界异步，超时关失效流并观察迟到任务异常，保留流水号/应答/API/新旧完成判断。
- 电缸Connect异步/健康复用；替换前motionEpoch失效、停止旧监控、释放master/client，失败/销毁同样收口，旧异步动作不跨新连接写目标/触发。TCP及NModbus读写默认1000ms、Retries=0，读取失败关闭连接/撤销新鲜度，仍返回原兼容0且不改变原到位超时继续策略。复查补MonitorRoutine失败后不刷新旧数值、首轮读失败不遗留协程句柄。Modbus仍同步在主线程，可能短顿，未承诺全IO后台化/绝对零卡顿。
- FieldPanel总停止等待底盘Task，wantsToQuit在正式流程锁中暂缓Player普通退出并请求停止，停后人工再次退出；不在回调内同步阻塞主循环。Editor停止Play/强杀/断电/强制卸载不受此保护，不能说软件关闭等于整机安全停止。保持原机械臂停止确认/所有权与硬件急停要求。
- Servo可见性包含FieldWorkflowOwned，隐藏状态UI不误关正式占用服务；持有仍活但无响应的本次Python进程时不重复启动/不覆盖引用，启动轮询约15秒，提前退出Dispose；超时保留实例供安全停止，不盲Kill。退出发现cycle_active仍为真则不按已结束杀进程；OnDestroy不Dispose仍在途需Release的managed门。未做通用实例认证/服务管理器，未升级原电批STOP软件状态为设备停止证据。
- Python当前V26先绑定本机控制监听再启动电批线程，绑定失败显式关listener并退出；电批socket保持1秒有界IO，正常空闲recv超时继续、不因此自动重连/复位，错误关闭本次局部socket并清旧半包。UnityRobotClient.reader.close异常也在finally关闭sock/清字段。相机get_image拒绝超过2秒采集旧帧，保留原HTTP503错误路径；未重做处理结果自身年龄/实例握手/优雅退出。原算法、运动节奏、工具协议/标定不变。
- 新增tests/ConnectionLifecycleHarness，链接完整生产Dobot主类/反馈解析及Lift，TCP仅自建127.0.0.1假服务、Dashboard握手/Modbus/Unity替身：23通过，含重复连接、反馈单独恢复、控制流失效状态变化、占用断开、双口/销毁释放、迟到ACK、旧电缸动作隔离、IO失败与监控UI不盖回旧值。新增tests/test_connection_lifecycle.py的7项AST/替身测试，不导入启动硬件线程的模块；ChassisHarness补生产连接工具引用、假生命周期收尾与3项状态/断开回归，原21+3=24通过。
- 本轮完整无设备回归：FieldRobot105、FieldWorkflow101、OfflineWorkflow22、Chassis24、ConnectionLifecycle23、Python53（54运行/1长时跳过）、RunHistory25、OperationLog7、RuntimeConsole22，合计382通过+1跳过。socket初次受沙盒禁止后，仅获准自有loopback复跑，不连接任何物理IP、不运行原件/硬件服务；本机测试不当作真实黑洞网络、Unity按钮/退出时序或物理停止验收。
- 最终主工程+Editor独立编译0错误47既有警告，临时/tmp/communication-compile-20261028.targets纳入新helper/前轮buffer并跳过缺失分析器，不手改生成csproj/IDE配置。编译日志/tmp/communication-compile-final-20261028.log；回归日志/tmp/communication-*-20261028.log。git diff --check通过，两新helper meta GUID项目内唯一，测试bin/obj被忽略未加入源码。
- 新增COMMUNICATION_IMPROVEMENTS_2026-10-28.md解释具体修改、官方依据、参数/恢复/边界及C01～C11处理范围；FIELD_COMMISSIONING操作文档与PROJECT_CONTEXT更新，明确覆盖同日旧审查状态、保留历史证据。本次源码和无硬件验证完成；未改Scene/Prefab、ProjectSettings、持久JSON、旧TEST包，未Unity Play/实机连接、打包、暂存/提交/推送。
- 下一步：用户退出Play等待导入、确认Console，先空闲测试重复连接/连接中取消/双端口断开/反馈恢复/部分连接灯/日志过滤/返回重进；检查Inspector新增期限字段默认值，无需新增场景绑定。完整Linux构建到新目录后监护单目标验收原粗定位→人工确认→接触→返程与停止，保留硬件急停；不先做运动中拔线。底盘完成链实机证据、电批物理停止、原电缸超时继续和强制退出仍是明确边界，不将软件回归当整机安全保证。

## 2026-10-28：讨论下发指令与设备反馈的数据存储方案（未实施）

- 用户要求先讨论：保存机械臂/电缸/底盘实际下发数据及机械臂/电缸反馈，考虑在项目运行记录关联独立文本，担心数据量。本轮重新读取各层AGENTS、PROJECT_CONTEXT/近期WORKLOG及Git状态，保留上轮全部通信/日志未提交改动；只读核对RunRecord/RunRecorder、RunHistoryPanel、FieldPanel报告、CommissioningJournal、Dobot MotionDiagnostics/Trajectory/Gateway/Feedback及Lift/Robokit下发/读取位置。
- 现状：RunRecord已有ReportDirectory，FieldPanel已关联CommissioningReports；trajectory-plan.json为冻结计划，不等于逐条实际发送。motion.csv仅接触INSERTING/EXITING测量、有约10Hz采样和上限，不覆盖全流程三设备；现有运行历史未实现统一原始通信档案入口，不能宣称已全量存储。
- 建议而非已实施：数据库保留项目/runId/概要/文件索引，详细数据复用每次报告目录；commands.jsonl保存实际通信边界的尝试/写入/应答/失败、原报文和明确单位参数，robot-feedback.csv/lift-feedback.csv保存有序采样，元数据记录版本/配置/频率/完整性。共用runId/目标/阶段、UTC+单调相对时间/连接代次/序号，实物与模拟分开，底盘记录m/rad而非笼统角度；电缸失败不填0冒充有效反馈。
- 初版建议机械臂10Hz、电缸沿用约5Hz，控制指令逐条记录不抽样、不为保存新增设备查询；有界后台批量写入/定期刷盘/文件分卷，磁盘失败或队列丢失明确标不完整且不阻塞停止。运行详情增加打开数据目录/导出，不把全部采样加载UI；正式运行与现场/手动调试会话区分，不改同学算法或在按钮/普通Debug.Log层抓取以免漏指令。
- 本轮仅更新WORKLOG记录讨论，没有实施数据保存、修改运行代码/场景/配置、编译/测试/打包/提交或访问设备。方案讨论完成，待用户确认再实现；当前无需Unity人工检查。后续应先定义最小文件字段/采样策略、统一会话生命周期与实际下发钩子，再补模拟/异常断线/写失败/批量性能回归及历史入口人工验收。

## 2026-10-28：实施项目运行关联的控制指令/机械臂及电缸反馈文本档案

- 用户批准按上一轮方案实现。重新读取各层AGENTS（内容相同）、PROJECT_CONTEXT/WORKLOG与Git状态，保留上轮通信连接/日志过滤/文档/测试全部未提交改动；读取RunRecord/RunRecorder/RunHistoryCapture、RunHistoryPanel/StepDetailPanel/RunRecordItem、FieldPanel报告/阶段、ConnectCommander.History、Dobot Gateway/反馈/测量/轨迹、Lift/Robokit实际读写及Linux构建后处理和现有Harness。未改场景绑定或重写通信/运动逻辑。
- 新增Assets/RunDataSession.cs及meta：纯C#后台队列写入commands.jsonl、robot-feedback.csv、lift-feedback.csv、metadata.json；RunDataCapture共用会话/阶段，小命令句柄捕获所属旧会话，不依赖Debug.Log抓取。UTF8/Invariant数值/CSV转义，UTC+单调时间、runId/项目/目标/阶段/端点/连接代次/本地及控制器编号；元数据含版本/buildId、配置快照、行数/丢失/结束时在途和完整性，不将接受应答当物理完成。
- 每秒后台刷新、20MiB目标大小按完整行分卷且CSV各卷有表头；4096行及2Mi字符队列双重上限，TryAdd不等待磁盘/队列空间。写失败/超限或关闭时仍有在途则明确失败/不完整，迟到事件不进新runId；参数描述复制冻结，已有文件CreateNew保护。无每行fsync/零丢失承诺，文件单行可超过分卷目标；不自动清理用户旧数据，原摘要数据库保存方式保留。
- RunRecord仅增加DataDirectory/DataError；RunRecorder/RunHistoryCapture创建/结束对应档案，旧记录兼容。正式FieldPanel先创建原报告目录，再作为可选参数传入历史，复用CommissioningReports；其他为persistentDataPath/RunData/<runId>。完整配置用独立configurationSnapshot参数只入metadata，不把整段JSON塞入列表/数据库概要。SimulationParam使用属性，改用既有LiteDB映射生成快照，避免Unity JsonUtility悄悄变成{}，参数不可随后修改漂移。
- Runtime初始化注册手动捕获/普通退出清理。已选项目无正式会话时首次普通通信建立“手动调试/通信记录”，主动断开任一设备/销毁/新正式任务/项目切换结束，只标Dispatched不假成功；已有正式运行不被替换。无会话孤立Stop/底盘3003/电缸105不先初始化DB，以保停止优先；未选项目不创建项目记录。模拟会话明确simulated，拒绝附加实物命令/反馈，本版仅参数/阶段，不伪造MuJoCo采样。
- DobotController.Gateway在唯一实际交换点记录attempt/write/reply/accepted/failed、原命令/响应与排队编号，查询单个返回值不当命令ID；网络写入时刻在原异步流上观测，端点取实际socket。Dobot主类复用反馈快照上限10Hz，保存真实六轴/速度/末端/User/Tool/模式/序号/设备时间/年龄/new_sample/active_command_id，不发新查询、不用模型姿态。MotionDiagnostics只加接触INSERTING/EXITING阶段标记，原几何测量和文件不变。
- Robokit唯一请求点记录实际API/JSON、真实流水号/打包hex、应答和失败，保持旧/新完成判断、停止和发送间隔；Lift全部实际写调用通过小日志包装，原功能码/寄存器/顺序/延时/异常不变，记录CDAB原寄存器及已知目标mm/速度。NModbus仅能得到库调用校验返回，使用library_call_returned，明确不能伪造OS写入时刻/原始响应。Lift已有各字段成功读时刻/序号，Update只采样现值上限5Hz，不新增读取；独立有效/年龄，无效字段留空不冒充0，转矩保留raw单位。
- FieldPanel.SetMessage/执行阶段、RecordStep与旧任务包装关联目标/阶段。新增RunDataFiles.cs/meta白名单ZIP，只包含本功能数据/分卷，排除非数字分卷名/其他文件/符号链接，失败删除本次.partial，成功原子公布唯一ZIP。RunHistoryPanel动态创建打开目录/导出/状态，StepDetailPanel只后台读≤128KiB索引，校验schema/runId、活动/未刷盘/异常未收尾不假完整导出，旧记录/缺目录提示；读取允许Replace共享以免Windows状态查看干扰后台原子替换。GUI仍待人工。
- 构建后处理附带RUN_DATA_STORAGE.md，新说明详述数据格式/位置/单位/关联/频率/边界与操作；更新FIELD_COMMISSIONING和PROJECT_CONTEXT、本记录。原motion.csv/trajectory-plan/run.log及停止报告保留，新ZIP不替代原完整报告；原历史“力矩/角度”仍指电批结果，不拿机械臂关节角混填。未改Python算法/命令协议、限位/CP/间隔、电缸原超时继续或项目版本/持久JSON。
- 新tests/RunDataHarness直接链接生产记录器/导出器，37通过：阶段/编号/时间、JSON/CSV转义/中文、快照冻结/刷盘前运行状态、采样/旧序号/无效及有效0、模拟隔离、旧回调、JSONL/CSV分卷、队列行数/字数上限、IO失败/同路径不覆盖、一次告警、ZIP白名单/重复/中文空格路径与区域设置。RunHistory32（原25+7）验证会话/独立目录/属性快照/复用报告/概要不膨胀/手动来源和结束；FieldRobot108（+3）证明实际MovJ/ServoP/Stop及失败采集；Chassis26（+2）证明实际包/流水号/接受失败；Lifecycle25（+2）证明原主类反馈及Modbus实际寄存器/解码值。更新对应csproj链接生产core及必要Unity替身，未用假记录器冒充钩子验证。
- 完整无实物回归：Data37、History32、Robot108、Chassis26、Lifecycle25、FieldWorkflow101、Offline22、OperationLog7、Console22、Python53通过（54运行/1长时跳过），合计433通过+1跳过。网络仅自建127.0.0.1假服务、Modbus/Unity替身；未连接机械臂/底盘/电缸/电批/相机，不导入原件硬件线程、不启动Unity Play。日志/tmp/run-data-*-tests.log及core/history日志，临时输出只在/tmp。
- 独立主工程+Editor检查0错误，完整复编时55项现有组件/序列化等警告，最后增量复核46警告（非零警告构建）；临时/tmp/run-data-compile-20261028.targets纳入新文件、按FullPath去重并跳过本机缺失分析器，不手改Unity生成csproj/IDE设置。编译/tmp/run-data-main-build.log。git diff --check通过，新两meta GUID唯一，tests bin/obj被忽略，未改Git索引/分支/标签或提交推送，未生成Linux包/改旧TEST目录。
- 本轮源码/无设备验证完成；下一步用户退出Play等导入，先模拟一次返回项目记录验收新按钮/状态/旧记录/中文路径/ZIP并核对simulated不混实物，再完整Linux新目录构建与监护单目标对照实际指令、机械臂/电缸反馈和原报告。Linux文件管理器打开效果/GUI布局、真实磁盘故障体验和运动时序尚未现场验收；强杀/断电可丢尾部，accepted/metadata.completed都不是到位/停稳证据，停止/硬件急停优先于保存。

## 2026-10-28：讨论底盘手动挪车入口与现有API复用（未实施）

- 用户询问软件内前后左右及旋转手动控制方案、是否需重发SDK。读取项目规则、PROJECT_CONTEXT/近期WORKLOG与Git状态，保留全部未提交通信及数据档案修改；核对RobokitController/ConfirmedMotion、ConnectCommander底盘下发与CHASSIS_COMPLETION说明，并直接读取下载目录仍在的《平动.pdf》《转动.pdf》，没有连接设备。
- 已核实3055为固定速度/距离平移，dist取正值m，车体坐标vx正前负后、vy正左负右；3056为固定角速度/角度旋转，angle取正值rad，vw正逆时针负顺时针。文档明确新任务会取消未完成任务，不能靠反复覆盖相对运动实现可靠连续遥控；已有规划路径vx负号涉及原模型方向，手动界面不能直接照抄为“前进”。接口存在vy不等于实车一定支持横移。
- 建议第一版用独立小面板定距/定角点动、低速参数、单动作不排队与独立停止，复用现有底盘连接/应答匹配/数据档案，不另起SDK控制源；与正式流程互斥，挪车后核对实际起点再执行旧规划。开始前需核对机械臂/工具已处于允许底盘移动的状态。既有1020闭环对过短动作可能漏RUNNING，实施时须明确完成/忙状态处理，不宣称短点动已实物验证或以估时冒充完成。
- 原平动/转动资料无需重发；待用户确认底盘能否直接横移，以及希望定距点动还是按住连续走。若要后者，需另核对对应速度控制、设备侧超时停车/停止语义，不能把TCP断线或软件松手事件当可靠停车保证。
- 本阶段只完成检查和方案讨论，仅更新本记录，未修改运行代码/场景/配置、未编译/打包/提交推送，当前无需Unity人工检查。下一步确认操作方式及横移能力后再最小实现并补无设备协议/互斥/取消测试，最后由用户现场核对车体方向与停止行为。

## 2026-10-28：确认横移能力及定距点动，讨论手动面板位置

- 用户确认底盘可横移、第一版采用定距点动，随后询问界面位置。本轮先答复布局，不实施运动功能；重新读取各层同内容AGENTS、近期PROJECT_CONTEXT/WORKLOG、Git状态，以及FieldCommissioningPanel.OnGUI和RuntimeConsole动态按钮布局。现有通信/数据记录等未提交改动均保留。
- 建议在真实运行页左上角“现场联调 / 参数”旁增加“底盘手动”入口，默认收起，两个面板互斥展开；展开后在左侧用紧凑面板显示连接/动作状态、单次距离/速度、转角/角速度、前后左右及两旋转和明显停止按钮，不继续挤底部工具栏。方向按实车车头而非镜头，显示mm/deg并在协议层转换m/rad。实施时需重新安排已有x=170处流程状态条，避免入口重叠，并核对不同分辨率。
- 打开面板本身不触发运动；自动流程占用禁用手动运动，单次动作不累计点击，停止入口保留。位置方案待用户核对；仅追加本记录，未修改运行脚本/场景或进行编译、Unity GUI/硬件操作。下一步按确认布局实施最小点动控制与回归，用户再验收入口、遮挡、字体及实车方向。

## 2026-10-28：实施底盘手动挪车面板与定距/定角点动

- 用户批准实施上一轮布局/定距方案。读取三层同内容AGENTS、PROJECT_CONTEXT/WORKLOG、Git状态、Robokit主类/ConfirmedMotion、FieldPanel、Commander任务/历史/底盘下发、Simulation页面/输入锁及现有测试；重新提取本地《平动.pdf》《转动.pdf》核对单位、符号和新任务覆盖规则。保留之前通信、日志过滤、数据档案全部未提交修改，不改索引/分支/标签。
- 新增Assets/ChassisJogCommand.cs及唯一meta：不可变命令、六方向、有限数值/范围校验和Invariant JSON，界面mm/deg转API m/rad；vx正前负后、vy正左负右、vw正逆时针，dist/angle绝对值，mode=0。默认50mm/50mm-s、5°/5°-s；软件点动范围1～500mm、10～100mm-s、0.1～45°、1～15°-s，是软件限制而非厂家额定或安全认证，原自动路径映射未改。
- 新增RobokitController.ManualJog.cs及meta：复用当前IP的状态/导航连接和唯一请求/匹配入口，不开另一套SDK。第一次await前占用，复用原1020 RUNNING→COMPLETED，不估时放行、运动重发或自动切旧模式；新任务拒绝、断线、漏RUNNING/超时等保持人工核对锁。手动停止先取消本机续动作，再调用原3003，应答成功仍保持锁；明确人工观察停稳后再次停止+查询无活动状态才可恢复，期间新停止使旧核对失效，不续跑旧动作。无运动/停止在途时允许人工恢复连接，不因重连清锁。
- 原Robokit主类/ConfirmedMotion的发送、重连、断开及新旧受控入口纳入必要手动锁检查；不修改正式任务的原完成语义、发送间隔或底盘旧模式开关。Commander增加NonManualTaskRunning保留原条件，AnyTaskRunning叠加手动锁；FieldPanel.MotionLocked同样叠加，原停止/页面离开/Player正常退出守卫可转发手动停止，避免自动与手动同时启动。没有重写现有通信框架、机器人/电缸控制或停止认证。
- FieldPanel改partial，新增FieldCommissioningPanel.ChassisJog.cs及meta：真实运行左上角x170/y115“底盘手动”，与现场参数面板互斥展开/默认收起，现场流程状态条移到x330避让；Simulation只增加IsRealRunPage只读属性。不改场景/Prefab，也不用Inspector新绑定。面板复用当前IP、仅连接底盘，四数值输入/安全许可/六方向/红色停止；长提示及许可自动换行，参数区可滚动而停止始终在滚动区外。活动/待核对禁止直接关闭小面板，输入与动作不排队，切页/重开/编辑/错误恢复撤销许可。
- 手动动作/停止撤销原现场confirmed，活动/待核对锁住IP/模式等原输入，成功/明确恢复才归还；挪车后要求人工重新核对实际底盘及规划起点，不自动移动仿真模型或篡改旧规划。已选项目的实际API/流水号/应答/错误沿用数据档案入口，阶段“底盘手动/动作说明”；日志创建失败不应挡软件停止。没有相机/机械臂/电缸的新指令，也不改变电缸超时继续策略。
- ChassisHarness直接链接生产ManualJog/Command，新增ManualJogTests：57项覆盖六方向符号/单位/区域设置、NaN/范围、无许可/占用/端点/断线拒绝、第一次await前锁定、点击不排队、实际报文、短动作/拒绝/中止锁、停止应答非物理完成、人工恢复不续跑、停止失败及恢复中再停止竞态。原26项底盘协议/旧模式/记录回归仍通过。测试只用随机127.0.0.1假服务，不连接实车；测试本身绕过实车固定端口建连，不能当实车能力验收。
- 新tests/ChassisJogUiHarness直接链接生产UI partial/Command，28项处理器检查：真实页入口、面板互斥/收起、打开不运动、停止位于滚动区外、许可/任务/服务占用、坏输入、默认请求、点击去重、失败输入锁、恢复、仅底盘连接、停止路由、缺绑定保护。Unity GUI与设备对象为替身，不宣称真实布局/字体/缩放验收。
- 全部无设备回归：Manual57/UI28/原Chassis26/FieldRobot108/Lifecycle25/FieldWorkflow101/Offline22/RunData37/History32/Console22/Operation7/Python53，合计518通过+1长时跳过。受限环境首次socket测试因权限失败，改为审批后的本机假服务运行后通过，没有跳过失败断言或访问实物；日志/tmp/chassis-jog-*.log。独立main+Editor编译0错误（首次55、最后46项既有警告），用/tmp/chassis-jog-compile-20261028.targets补新文件/去重/跳过缺失分析器，独立中间及输出在/tmp，未手改生成csproj/IDE设置。git diff --check通过，三GUID唯一。
- 已更新FIELD_COMMISSIONING操作说明及PROJECT_CONTEXT、本记录，Linux构建会沿已有后处理带上更新后的FIELD_COMMISSIONING.md。源码/无设备验证完成；未操作Unity Play、真实GUI/设备、打包、旧TEST目录或Git提交推送。下一步用户退出Play等导入，在真实运行验收入口/字体/不同分辨率/滚动与停止可见，再完整Linux构建到新目录，在空旷且机械臂工具收妥的条件下低速核对六方向、短点动状态及停止/恢复；软件STOP/COMPLETED不是物理安全保证，硬件急停优先。

## 2026-10-28：审查真实运行连接/启动按钮并提出合并方案（未实施）

- 用户要求先整理连接按钮、分析必要性与可合并项。读取三层同内容AGENTS、PROJECT_CONTEXT/近期WORKLOG、Git状态，保留上述全部未提交修改；只读检查RunScene持久化按钮/输入绑定、Dobot/Lift/Robokit连接、FieldPanel/ManualJog、Servo服务启动/流程准备/动态按钮、VisionImageReceiver和Python电批连接初始化。未把早期生命周期审查中的已修复问题当当前结论。
- 核实底部“连接机器人”实际三目标Dobot.Connect+Lift.Connect+Robokit.ConnectAll，旁边“连接底盘”只调用Robokit；现场又有JSON来源的机械臂与底盘/升降连接，手动面板沿用当前底盘字段。这是入口/命名/参数来源重复，底层已有连接去重，不声称重复入口必然重复TCP。断开三直接设备，不含相机/Python服务；上电、使能（含ClearError/速度3%）和底盘2002自动重定位不是普通连接。
- 正式非Vision流程已通过PrepareFieldServiceAsync按需启动/核对拧紧服务；原“启动程序”同时承担阶段人工继续。相机按钮是启动SDK采集/HTTP预览，不是视觉精调。电批Python连接成功会reset_driver，不能把服务启动包装成无副作用网络连接；立即停止独立时主要停电批、正式时委托流程，新底盘手动有独立停止，不能统称任意状态整机急停。
- 新增REAL_CONNECTION_BUTTON_AUDIT_2026-10-28.md，列11类入口、实际行为/保留或合并建议及证据。建议统一“设备连接”面板，机械臂/底盘/电缸保留分设备连接/断开和准确状态；范围明确的一键连接可选，不绑定上电使能/服务/重定位。现场按钮收口到同面板；底盘手动可保留共用函数/配置的快捷连接。服务启停独立管理，流程继续独立命名，重定位移高级；先统一地址/端点来源和停止占用，避免删按钮却残留多套配置。
- 本轮只新增审查文档与更新WORKLOG，不改运行代码、场景、配置、连接策略、Git索引/提交或打包；未Unity Play、服务启动、实物通信或编译测试。git diff --check通过。审查阶段完成；下一步用户确认入口/合并范围后才实施并补无设备连接/参数/占用/断开回归，当前无需Unity手动操作。

## 2026-10-28：整理正式连接入口，现场测试面板保持原样

- 用户修订为保留现场面板测试入口并批准实施。重新读取三层同内容AGENTS、PROJECT_CONTEXT/WORKLOG、按钮审查、Git状态、Simulation生命周期/界面、RunScene实际按钮位置/持久化回调、各设备连接接口、Servo/Vision动态按钮与既有Harness；保留之前通信/日志/档案/底盘手动全部未提交修改。事先保存FieldCommissioningPanel.cs、ChassisJog partial及Settings SHA256，结束时逐一相同；不改现场UI/连接/JSON/单测/停止/半自动逻辑或底盘手动快捷入口。
- 新增Assets/DeviceConnectionPanel.cs及唯一meta（9bec87df3094478fa24ed31b36eab20c），Simulation.Awake按需挂载，无Inspector新绑定。限定StatusReal查找ConnectBtn，替换整个ButtonClickedEvent移除场景中三条持久化连接回调，点击只开面板；底部靠右改152×38“设备连接”，当前实例隐藏ConnectBaseBtn/DisconnectBtn/PowerOnBtn/EnableBtn/ResetBaseBtn，不编辑场景/Prefab/YAML。原开始运行及动态日志/电批按钮不搬动；面板可关闭/拖动/滚动，不因开关窗口建立/断开连接。
- 新面板每设备独立IP/连接补连/断开及真实端点和已有反馈信息，三设备并行连接/逐项断开为明确范围的快捷操作；失败分别显示，不把尝试结束当全部成功。复用原ConnectAsync/ConnectAllAsync和Disconnect/DisConnect，不新增socket/SDK或隐式运动。数字IP/端口校验、已连端点改变必须先断开、同端点补反馈、连接中可取消、revision防迟到结果覆盖取消提示，绑定冲突拒绝对应行。任务/算法/手动/停止核对占用时不换地址或直接断线，委托已有停止/提示后需人工再断开。
- 原右侧机器人/底盘IP改为只读镜像，用SetTextWithoutNotify显示控制器当前值，地址编辑集中在面板；不调用旧输入回调或读写现场JSON，端口显示沿当前控制器配置。连接过程中若旧现场入口改变当前配置，保留新值并提示不一致，不把旧参数写回。正式StartRun增加连接在途提示，原FieldRun仍比较本次现场配置与实际连接，失败明确拒绝，不自动换地址。现场面板始终是原测试/流程参数入口，指南说明两者区别及重启不保存新输入。
- 机械臂上电/使能移入明确的准备区，单独人工许可，每次消耗许可，任务/连接中撤销旧许可；仍调用原PowerOn/EnableRobot（含ClearError/速度3%），无自动串联。底盘2002自动重定位移到可展开高级区，连接三端口并单独确认现场条件，不称回原点/定位已成功。相机按钮文字改开启/关闭相机预览，拧紧空闲按钮改启动/关闭拧紧服务并适配字体缩放，原正式阶段确认/继续、独立正反转/停止保留；不改变服务启动/关闭算法或增加一键连接的Python/相机动作。
- DeviceTcpConnection增加纯只读IsOpen/Describe/AbsentOrMatches，Dobot/Robokit/Lift增加ViewConnecting/HasConnection/EndpointsAligned/ConnectionDescription等只读信息；描述真实远端/端口及现有新鲜度，不发新硬件查询，也不把TcpClient最近Connected状态当实时探测/安全就绪。IPv4-mapped IPv6显示规范化为IPv4，匹配仍保留原端点比较；原通信时序、协议、端口、重试及电缸超时继续策略不改。
- 新tests/DeviceConnectionUiHarness直接链接生产面板，63项处理器检查：持久化三回调整体替换/入口零通信/原事件对象不改、重复实例隐藏/开始运行保留、右侧只读无回调、模拟隐藏、错误IP/端口、单设备独立、同端点补连、异端点拒绝、并发去重、连接取消及跨入口配置变化、单项失败/断开失败隔离、八类占用及停止路由、准备/高级许可/绑定缺失和冲突/旧许可撤销。GUI和设备替身不等于Unity实际渲染/实物验收。
- Lifecycle原25+8=33项通过，新增实际机器人双端口/反馈失效可补连、地址错配/断开状态、电缸实际端点及无额外查询等只读展示验证；原假服务Accept异步回调与Connected返回存在竞争，给测试增加有界等待真实Accept后保留原复用断言，未修改生产连接时序或放松断言。Chassis原26+1=27通过，新增部分/随机端口不能伪装三端口就绪；初轮IPv6-mapped显示不符导致检查失败，规范化显示后通过。原57手动点动/停止恢复竞态保持通过。
- 完整无设备回归：DeviceUI63/Lifecycle33/Chassis27/Manual57/JogUI28/FieldRobot108/FieldWorkflow101/Offline22/RunData37/History32/Console22/Operation7/Python53，合计590通过+1长时跳过。网络仅审批后的本机随机127.0.0.1假服务，Modbus/相机/Unity为替身，无实物访问。各日志/tmp/device-panel-*.log；独立主工程+Editor编译0错误55项既有警告，用/tmp/device-panel-compile-20261028.targets补新文件、按FullPath去重并去掉本机缺失分析器，独立中间/输出在/tmp，不手改生成csproj/IDE设置。meta GUID唯一，git diff --check通过。
- 更新FIELD_COMMISSIONING操作指南、PROJECT_CONTEXT及本记录，原REAL_CONNECTION_BUTTON_AUDIT加用户修订/实施边界提示，避免原“改现场入口”建议误导。源码/无设备验证完成，未改Git索引/提交/推送/标签、现场持久JSON、ProjectSettings、原Linux包或其他工程；未启动Unity Play、相机/拧紧硬件进程或实物。下一步用户退出Play等导入，先验收新入口/字体/不同分辨率、打开零连接、单设备连接/取消/端点/旧测试入口，再完整Linux构建到新目录，监护验证原正式流程；连接/应答/断开不代表物理停稳或实际到位，停止/急停保护不合并进普通连接。

## 2026-10-28：审查同学新拧紧退出补丁，讨论集成方案（未实施）

- 用户要求先仔细阅读新版本、说明修改进软件的思路。读取项目规则/近期PROJECT_CONTEXT与WORKLOG、Git状态，完整阅读ExternalCode/退出受力优化补丁_20261023解压目录四个文件（退出模块/安装器/测试/说明），核对ZIP清单、当前cr10af_hybrid_x/servo_contact_cycle/unity_robot_client与original两原件、Servo服务/Field配置和阶段调用、Dobot网关/测量/现场权限及Linux构建复制逻辑。保留此前通信、运行档案、底盘手动/连接界面等未提交修改。
- 确认新包是退出专用补丁：速度≤0.6mm/s、无载小段≤0.15mm/有载≤0.05mm、提前Y/Z有限减载、首个改善位置保留、横偏0.30mm限制、实际TCP投影进度与跟踪校验、轴向提前停止min(18N,硬力限×0.6)、退出内部/外部预算90s及余量。每段stop_at_end=True是该策略设计，不改粗定位轨迹节奏；横向评价值不是纯N，触发12时清除至多7.8。补丁说明仍为未真机验证。
- 发现不能直接安装：补丁指定-X退出，当前适配版及旧原件是-X卡入/+X退出；新模块缺配套基础参数control_period_s/min_servo_duration_s/lateral_clear_n/lateral_hard_n/search_rounds等定义。其deadline执行依赖基类，新旧超时结构也不一致；新模块直建Dashboard/Feedback及close不能替换现有共享Unity会话。仅AST及内存纯转换检查证明当前/旧原件机器人入口均Unrecognized、当前服务没有run_robot_stage、旧服务不满足ROBOT_MAX_RUNTIME_S结构；未调用安装入口或写运行文件。
- 新增.codex/TIGHTENING_EXIT_PATCH_REVIEW_2026-10-28.md记录实参/保护/方向/时序/打包差异及方案：补齐同学真机使用的完整ubuntu20_04基座并确认方向，原件留档，只在ContactCycle的EXITING接策略；Python保留算法、Unity独占通信，目标/实测回执同源，搜索阈值与硬停分开、不放宽原保护，段末停止与全局锁存分开；同步内外超时/服务能力版本，复用单独退出入口与运行独立文本档案，先替身回归再监护短距离验收。
- 当前审查/方案阶段完成，仅新增审查文档并追加WORKLOG，未改运行代码/现场JSON/场景/项目版本，未导入硬件模块、访问设备、执行原安装器入口或缺基座的补丁测试、启动Unity Play/编译/打包/提交推送。当前无需Unity人工检查。下一步请用户提供匹配补丁的完整基础程序及工具退出方向，确认后再最小适配；不能把同学离线测试说明当成本项目集成/真机验证结论。

## 2026-10-28：补齐完整拧紧程序后的复核与适配方案修订（未实施）

- 用户已取得完整代码，要求再看。重读项目AGENTS、近期PROJECT_CONTEXT/WORKLOG、Git状态、前轮审查；完整阅读新ExternalCode/程序和使用文档_X方向修订版_192.168.192.19/ubuntu20_04的机器人420行/电批1758行、两个测试、README/TXT和依赖及先读我，核对ZIP清单，复核退出模块/安装器及当前Python适配/ContactCycle、C#服务启动/版本回执、现场配置/阶段、网关测量方向/指南。保留之前全部未提交通信/档案/手动底盘/界面改动，未执行文件内的真机安装或运动说明。
- 新完整基座与补丁两个入口在内存纯变换匹配且幂等；基类safety_ok实际检查deadline，所需滤波/阈值/搜索/周期参数齐全。先读我、CLI、自动周期和测试确认方向明确改为+X卡入/-X退出；目前项目仍旧-X卡入/+X退出。完整包未包含优化退出模块/标记，需要叠加先前补丁；旧配置不能静默获得反向授权。
- 比对当前版确认基础算法也已更新：横向EMA/滞回、分层搜索/硬停阈值、自适应步长和限次搜索；电批接收持续更新，独立结果线程先停止/确认再保存，动作前/结果后/退出前检查新鲜低速无错反馈；新增看门狗/单调时钟、实际OK保持/JAM窗口、坏帧恢复、后台Agg同快照保存等。目标28Nm及主要故障阈值仍沿原件，不宣称重新标定。基础源码缺失障碍已消除，不必重复索要文件。
- 修订此前“只换退出”建议：保留新版基础算法及必要结果/停转修复再叠加退出优化，Unity继续独占机械臂，ContactCycle唯一编排，保留现有界面/9100控制/9101曲线/19120网关/模拟隔离。新原件无这些桥接、env名不同且无参只检查退出，不能覆盖直跑；正常段末Stop与全局取消分开，保留Unity停止确认/锁定；启动回执、方向/测量、分层阈值、结果处理中与停转证明、单调时钟/旧time.time及内外超时必须一并适配。NG_SLIP/JAM即便成功退出也不变OK、不自动进下一目标；现有硬保护不自动从20放宽26。
- 原包11项离线测试通过；在/tmp/tightening-full-review.ydLfSB用apply_patch生成原件+纯文本补丁的独立临时副本，不运行安装入口、不修改项目运行文件，再运行原11+退出15=26项均通过（此前11为同一套，不累计成37项独立检查）。父进程显式拒绝真实socket连接，子进程仅dry-run/--check、执行路径均Mock/Plant；禁写pycache、Matplotlib配置仅/tmp。不启动新GUI/真实服务或访问设备。初次AST比较脚本使用本机Python3.8没有的ast.unparse报错，改为get_source_segment后比较成功；无运行副作用。
- 更新TIGHTENING_EXIT_PATCH_REVIEW文末完整复核/顶部状态提示及PROJECT_CONTEXT、本WORKLOG，保留首次审查为历史并标明最新结论。当前仅审查与无设备原件回归完成，未改运行代码/场景/现场JSON/版本，未Unity编译/Play/打包/提交推送。下一步待用户批准适配后实施并补Unity网关/周期契约回归、更新操作指南，再监护核对工具方向/停转和短距离插入退出；26项通过不是Unity集成或实机通过。当前无需Unity人工操作。

## 2026-10-28～29：实施新版拧紧基座＋退出优化的统一通信适配

- 用户批准开始修改。重读AGENTS、PROJECT_CONTEXT/WORKLOG、Git状态及两轮审查和完整原件，核对Python三适配层/服务启动及曲线、C#Field配置/阶段/权限/网关/测量/Servo、记录器/构建和现有Harness。保留全部前轮未提交通信/数据保存/底盘手动/设备连接界面修改，不修改Git索引/分支/标签。没有执行原件真机安装器、原件GUI或设备命令。
- cr10af_hybrid_x.py迁移20261023基座数值逻辑，+X卡入/-X退出；保留新版EMA/滞回、有限搜索/自适应步长和内部deadline。去掉原件机器人直连，只用UnityRobotClient。新增cr10af_exit_optimized.py，保留原补丁小步/受力减载/首个改善保留/真实轴向投影及横偏、姿态、行程/跟踪检查；适配共享会话、取消和阶段停止，停止/关闭失败不能变成completed。不连接或关闭外层持有的机器人TCP，也不让Python新增真实机器人socket。
- ContactCycle改接口3/contact-20261023，补齐原件参数、独立退出预算和方向许可；保持唯一编排，不同时运行同学原件_auto_cycle/机器人子进程。真实全周期卡入前停止请求+停转确认、结果后和缓冲后再次确认；run_id/反馈时间/新鲜live_speed/错误码/后台结果处理/停转确认必须匹配。电批故障、反馈/通信超时、取消不调度退出；NG_SLIP/JAM可在停转后退出，但结果仍NG，不放行下一目标。单独插入/退出不调用电批控制/准备回调，须现场人工确认停转及行程。
- V26服务保留原9100控制、9101曲线、环境变量、嵌入模式和隔离模拟，不照搬独立TkGUI或原件直连机械臂。移植新结果处理线程/互斥/停止锁存、真实OK保持与卡滞窗口、帧头跨recv/CRC恢复、设备错误优先、单调时钟/看门狗、Agg同快照后台保存。新live_speed不取冻结曲线speed；接收保持运行以取得停转反馈，IO1秒边界/异常socket清理及监听先bind原改进保留。主程序实际发送边界增加停止锁存后拒绝正反转，正常Stop/Reset不被阻止；按钮入队返回真实接受/忙状态，不假forward_queued。
- FieldCommissioningSettings增加positiveXInsertionConfirmed=false、exitStageTimeoutSeconds=90、contactLateralTrigger/Clear/Slow=18/12/12，原lateralLimitN=20硬保护不放宽至原件26；解除<触发<硬限、减速≤触发，明确原加权评价非纯N。旧JSON由new+FromJsonOverwrite显式补默认、null/数组/空文本拒绝，不自动保存或反向授权。面板增加一行明确新版方向许可并改本次确认文字，未重做连接/现场单测UI；非视觉模式开始前要求方向确认。卡入/退出单测和完整周期外层预算分别联动，不再两个阶段都用30秒。
- Dobot网关新增受会话权限的只读relative_target，只有GetPose/RelPointTool计算，无移动；客户端缓存所算目标，移动核对六维目标漂移>0.01则拒绝。正常finish_stage与全局stop锁存分开，段末停止仍确认；真实接触时长节奏需要新方向许可或原实验许可。位置稳定停止判据仅在新接触会话/原实验许可生效，不把新方向勾选扩展成改变粗定位/返程停止规则。MotionDiagnostics参考轴同步为插入+X/退出-X，原真实GetPose/User/Tool/力/ServoP路径不改，不推测新硬件API。
- C#Servo核对Python接口3/策略/能力/方向与本次configuration_id，并在任何接触/模拟周期请求前检查服务版本；网关acquire回执也检查策略，旧服务/旧网关混用拒绝。轮询检查周期/策略/配置未改变。结果处理、停止线程、操作未结束不直接结束Python/释放现场等待；OnApplicationQuit遇在途保留进程，不把窗口关闭当物理急停。程序仍须正常停止后关闭/完整更新。
- 新cycle_report只按需读取一次，带计划/实测距离/载荷/搜索及tool信息，由C#捕获原RunDataSession引用，保存为commands.jsonl的algorithm_result/detail，不假作设备下发；旧会话结束不污染新运行。原motion.csv/run.log保留。电批CSV/PNG通过SERVO_LOG_DIR写persistentDataPath/ServoLogs，不要求安装目录可写；不自动进入运行数据ZIP。预检加入新模块，Linux顶层*.py构建复制沿用，后处理另附TIGHTENING_ADAPTATION.md。
- 新test_contact_upgrade.py共21项无设备方法检查，含七种OK/NG/通信终态、前后停转、旧run/后台未完阻止退出、共享会话/取消/停止失败、假位移/旋转工具轴、原件数值方法AST比对、旧网关拒绝、真实发送边界停止及入队冲突。原测试按新接口3/新方向更新，不放宽停止/力反馈断言；接触测试原来只缩短HybridExit而未缩短新退出会保留长周期并造成后续lease冲突，改为明确配置插入和退出两段短距离，保留真实算法执行。新增网关只读预计算/目标漂移拒绝、Field旧JSON/新预算/限值、RunData完整算法证据测试。
- 测试过程中修正了迁移后独立电批按钮的EXECUTION_ENABLED原件专用变量及不可达AUTO_CYCLE分支；最终四运行模块的LOAD_GLOBAL字节码检查无未定义全局。AST对照卡入lateral_state/lateral_search及退出read_pose/wrench/sampled_cost/update_progress/move_checked/search_exit八方法不变。原件两脚本及退出补丁SHA256与审查记录相同；未改原ZIP/解压原件。
- 最终无实物回归620通过+1长时跳过：DeviceUI63/Lifecycle33/Chassis27/Manual57/JogUI28/FieldRobot108/FieldWorkflow107/Offline22/RunData38/History32/Console22/Operation7/Python76（77方法运行、1长时跳过；21新测试已含其中，不重复累计）。另实际隔离Python子进程冒烟成功：接口3、六种实物命令拒绝、SIMULATED_OK、取消、零假电批连接；只用自建127.0.0.1服务和设备/Unity替身。没有启动新实物服务、连接真实设备/相机或运行Unity Play。
- 主工程+Editor独立编译0错误55项序列化/既有等警告，使用此前临时targets纳入前轮新C#文件、去重及跳过本机缺失分析器，中间/输出仅/tmp/contact-upgrade-*，不手改Unity生成csproj、Library/Temp、场景/Prefab/ProjectSettings或版本。git diff --check通过。日志/tmp/contact-python-tests.log、contact-robot/field/lifecycle/chassis/data等及contact-*-Harness-tests.log、contact-upgrade-build.log、contact-smoke-tests.log；CLI dry-run分别核对负X优化退出0.6/0.15/90及正X卡入1.2/2/30，无设备命令。
- 新增TIGHTENING_ADAPTATION_2026-10-28.md具体改造/配置/操作，FIELD指南最前添加新版优先说明，更新PROJECT_CONTEXT与审查状态。本阶段源码与无设备验证完成；未打包Linux、修改工控机持久配置、提交/推送/打标签。下一步用户退出Play导入、检查新版方向框/滚动/字体/提示与旧入口，然后完整构建新目录、正常停旧服务并部署，现场核对工具方向/净空/停转，先监护短距离仅插入/退出并对照数据，再单目标全周期。无新Inspector绑定；GUI/真实协议/停转和减载效果仍待现场验收，不能把默认20mm或软件完成当实际安全到位证明。

## 2026-10-30：核对最新实测卡入/下发失败（只诊断）

- 用户要求先检查并报告，不批准修代码。重读同内容父级/项目AGENTS、近期PROJECT_CONTEXT/WORKLOG及Git状态，保留上一轮通信/档案/底盘手动/设备界面/新拧紧适配所有未提交修改。读取wulaoshi/testdata/20261029-*全部12报告的result/config/build-info、run.log/cycle-failure、commands/metadata、robot-feedback/motion，核对Python客户端/HybridExit/优化退出/ContactCycle/电批服务、C#网关/Field连接及服务日志出口、Device面板和场景只读端口、相关Harness测试替身；本地读取用户Dobot V4.6.0 PDF端口和RobotMode说明。
- 三次InsertOnly首因均是预计算目标非六维，记录中零ServoP/MovJ请求、GetPose/RelPointTool返回正常，moved_mm=0。客户端无preview仍显式发expected_target:null，Unity按非null数组进入长度检查。用apply_patch只在/tmp/contact-diagnosis-20261030.hYvxdG创建无控制组件的独立最小Unity工程，2022.3.62f2c1 batch/nographics实际JsonUtility四输入复现：null→长度0、缺省→null、[]→0、六值→6，进程退出0。旧System.Text.Json Harness没覆盖此差异，属于我们的可选字段契约适配缺陷，不是同学卡入算法运动失败。
- 两次SemiSingle的robot-feedback.csv证明实际连192.168.192.19:30005，配置期望30004，mode5/有效；流程在FieldConnectedTo即拒绝，未发运动。正式连接面板只采用当前控制器端口，控制器/RunScene旧值30005与FieldSettings30004未统一。另054224真实mode6且新鲜/无报警，文档确认拖拽模式，拒绝正确，不能删模式检查。
- 054457 Contact首因卡入前停转门槛EXIT_BLOCKED，电批TCPtrue但samples0/feedback_time0/live_speed空/device_error缺省-1；未发机械臂卡入。原始电批stdout未进入run.log（只有RobotTrace/ContactCycle入队），尚不能区分设备没回传/模式无效/解析丢帧；需Player.log或电批完整stdout/原始帧，保留门槛而不是假0停转。
- 代码额外发现通用hard_stop_driver第469行设置stop_requested，新同学原件无此副作用；正常hold/复位/结果停止会使后续启动及wait_tool_stopped自锁。仅AST提取当前和原件相关函数，假send_cmd/时钟/事件、没有导入主服务，组合复现当前正常启动false/零正转、正常新鲜停转false、hold后启动false，原件能发送正转/确认停转且不设置取消锁。此前Mock停止/确认各自隔离而漏了组合副作用；此缺陷不是本批日志首因，不混为同一事件。
- 退出两份横向评价越20、另一Unity力/力矩先超限后停止确认超时；最后054851在90s走约10.5864/20mm，70条ServoP，段起点间隔中位1.284s/单段运动约0.3s，串行查询/网关调度监控开销不可忽略；回执耗时非纯TCP延迟，不能仅删载荷/无限延时。Recovery成功只代表停止恢复成功。
- 新增TESTDATA_DIAGNOSIS_2026-10-30.md逐份证据/归属/未知项/建议顺序，更新PROJECT_CONTEXT与本日志；未修改任何运行脚本/现场JSON/场景/限值/服务，未连接设备或运行实物Python主程序，未加载本项目Unity Play、打包、提交/推送。诊断阶段完成、缺陷尚未修复。下一步用户批准后先修可选字段契约/连接端口来源/正常停止vs用户取消，补真实Unity和组合回归，再取电批有效反馈证据、优化退出节奏预算。当前不需要Inspector操作，也不建议未修适配前继续全流程试车。

## 2026-10-30：仅修机械臂连接端口/IP来源，统一已保存JSON

- 用户批准先改连接端口，要求JSON修改实际生效；未授权本轮修卡入/停止等其余问题。重读父级同内容AGENTS、项目AGENTS、最新PROJECT_CONTEXT/WORKLOG与诊断/Git状态，读取完整Device面板、Field配置加载/保存/连接、Dobot主连接及Commissioning端点匹配/DeviceTcpConnection、场景只读端口、DeviceUI/FieldRobot/FieldWorkflow/Lifecycle Harness与操作指南。保留所有此前未提交通信/档案/底盘手动/拧紧工作，没有覆盖用户现场文件。
- 修改FieldCommissioningSettings增加统一FileName、ReadRobotConnectionFile及机械臂端点专用校验：只读已保存JSON的robotIp/dashboardPort/feedbackPort，缺文件/坏JSON/无效数字IP/越界端口拒绝，不静默取场景30005，也不硬编码30004，不因无关Python未装/运动参数拒绝正式设备面板的连接。未改全流程原有配置/保护校验。
- 修改DeviceConnectionPanel机械臂行改只读JSON IP/端口，打开和“重读JSON/当前地址”只刷新，连接时重新读文件；失效不保留旧JSON显示或回退，不写文件；底盘/电缸仍沿原编辑/连接方式。FieldCommissioningPanel机械臂连接同用已保存文件，草稿与文件连接字段不同则提示先保存或重读；增加明确“从文件重新读取JSON（覆盖未保存内容）”，任务/机器人连接在途禁止，解析失败保留旧编辑内容，成功重置确认但不变已有连接/文件。面板文字和连接来源提示同步。
- 修改DobotController.Commissioning新增共用ConfigureFieldConnection，先校验/检查流程和连接在途，再比较实际控制+反馈socket；不匹配先明确断开，不自动关连接/热切，有部分连接也不跳过。无连接或已有同端点才应用JSON三字段并复用原ConnectAsync。FieldConnectedTo采用DeviceTcpConnection实际规范IP匹配；正式RunAsync错误加入期望与实际双端点。DobotController.cs仅把“30005反馈”Inspector标题改成通用说明，未改旧调试默认/场景序列化值、RequestControl或反馈线程/指令。
- 新增tests/FieldRobotHarness/ConnectionSettingsTests.cs共13项，真实生产配置器＋自建loopback验证三端点应用、不能伪造已连接、连接/现场/算法占用保护、控制单通道不算完整、旧反馈端口必须明确断开、拒绝后保留通道/字段、实际端点拒绝与详细错误、断开后应用新配置。Harness链接生产DeviceTcpConnection并补配置字段替身。DeviceUI链接生产Settings/ChassisLegacy，独立临时文件模拟JSON读取，扩展81项：开窗零网络/零改控制器、旧30005被文件覆盖、自定义端口而非写死30004、点击前外改文件、新旧IP/端口冲突/断开再连、坏文件/缺失/无效IP/端口、无关参数不阻止连接、忙/取消/权限等。测试临时文件只在自建/tmp GUID目录，不动生产JSON。
- 最终回归342通过：DeviceUI81、FieldRobot121、FieldWorkflow107、ConnectionLifecycle33。FieldRobot初次沙盒执行因socket创建权限被拒，随后经审核仅运行自有127.0.0.1假服务成功；Lifecycle同样仅回环及Modbus替身，不访问真实设备。独立Assembly-CSharp主+Editor编译0错误55项既有/序列化等警告；临时targets仅跳过不存在的本机分析器，生成/输出/tmp/robot-json-build-*，未改Unity生成csproj/Library/Temp/obj、场景/Prefab或ProjectSettings。测试日志/tmp/robot-json-ui/field/workflow/lifecycle-tests.log及robot-json-build.log，git diff --check通过。
- 更新FIELD_COMMISSIONING操作文档顶部和旧连接说明、TESTDATA_DIAGNOSIS后续状态、PROJECT_CONTEXT及本WORKLOG。源码/无设备检查完成，未Play/真实设备连接、运行电批服务、修改工控机配置、打包/提交/标签/推送。下一步用户退出Play导入，先验收JSON只读端口、新重载按钮、文件外改后重读、旧30005断开再按30004连接并核对实际端点；无需新Inspector绑定。工控机需完整重构建部署；卡入空值、普通停止误取消、电批零反馈和退出预算等本轮刻意未动，不建议仅凭连接修复就跑完整拧紧流程。

## 2026-10-30：修拧紧适配空值/普通停止误取消，补电批无反馈诊断

- 用户批准开始修拧紧程序。重读AGENTS/近期PROJECT_CONTEXT及WORKLOG、Git状态和诊断，复核UnityRobotClient/HybridExit、ContactCycle、V26服务停止/发送/接收/解析/结果线程和同学原件；读取C#网关DTO/六维校验、Servo服务版本/启动/日志和Field捕获、构建复制、现有Python/网关/FieldRobot/离线/Console Harness与指南。保留所有前轮未提交修改，特别是刚完成的JSON连接来源统一；未动场景/Prefab/工控机持久JSON或限值。
- 新增tests/test_tightening_fixes.py，先用11项组合回归复现原缺陷6失败（可选目标显式null、普通准备/hold导致正转失败、正常结果停止不能确认、反转前停止自取消），原取消保护/缺反馈拒绝仍通过。修后11项全部通过；随后补5项诊断/实际收包处理组合共16项。没有直接导入会启动硬件线程的V26主模块，而是AST提取相关真实函数组合，使用假socket/事件/时钟。
- UnityRobotClient.move_original_interval没有preview时省略expected_target，避免真实Unity把null数组变[]；匹配preview仍发送完整原六维并消费缓存，失配preview不误用。未新增卡入预计算往返，也没放宽网关的非有限/长度/0.01漂移拒绝。请求追踪可显示实际提供的预计算目标（不记录会话token）。原同学运动/搜索/退出数值方法不改。
- V26 hard_stop_driver、quick_stop_for_home、fast_stop_after_home_reverse去掉普通设备停止设置取消事件的旧副作用，均不清人工停止锁。明确stop_cycle_tool/_do_stop_driver及故障中止保留set，新显式enqueue/prepare才依旧清锁，send_cmd边界拒绝取消后的Forward/Reverse保持。组合验证卡入前hold→正常开始、正常结果停止→本次新鲜低速确认和反转前/后停止均可正常完成；准备中/已有人工取消仍零后续正转，取消后结果不能报告停转确认成功。
- V26新增tool_io连接级诊断（独立锁）：收字节/有效反馈/成帧候选拒绝/解析拒绝/滤波拒绝、连接代号、最近接收前96字节/控制发送前32字节hex、最近IO错误240字符、收字节年龄；连接重置计数，不能混为全量丢包或丢失字节数。接收各拒绝路径和发送/连接失败更新，仅连接事件和约1Hz[ToolTrace]打印，不改变硬件协议/设备模式，不新增运动或查询。unity_status/失败快照返回tool_io，停转超时附连接/年龄/原始转速/错误缺省值/IO证据，不能把原device_error=-1缺省当真设备报警。
- C#Servo把[ToolTrace]入原主线程队列，Field捕获进报告及滚动诊断日志；RuntimeConsole新增测试确认该前缀不会被机械臂周期反馈过滤。ContactCycle接口改4，策略仍contact-20261023，C#附加旧服务、准备、周期请求/轮询检查4；旧3版本明确拒绝，避免只更新UI而继续跑未修Python。未动JSON配置字段/运动力限/方向/原始帧格式/机器人独占通信。
- 真实Unity JSON检查：只在/tmp/contact-diagnosis-20261030.hYvxdG独立最小工程更新DTO探针，不加载项目控制组件/Scene、无网络；2022.3.62f2c1 batch验证修后省略字段保null/运动参数标志完整、旧显式null仍复现空数组、[]/3值仍会拒绝、6值保留，共6检查退出0。证据/tmp/tightening-unity-json-check.log。不是用System.Text.Json替身假称Unity契约通过。
- 完整Python93项运行92通过/1长时跳过（16新项含于其中，不重复累计）；自建C#网关仅回环且Python套接字守卫拒绝非回环地址。原数值方法AST匹配仍通过。FieldRobot121（含端口来源和原停止/漂移/轨迹保护）、OfflineWorkflow22、RuntimeConsole23，共166项C#检查通过。主工程+Editor独立编译0错误64项警告，输出/tmp/tightening-fix-build-*、只跳过缺失本机分析器，未改Unity生成csproj、Library/Temp/obj。五运行Python源码compile通过，不启动入口；diff检查通过，原件两脚本SHA256仍分别fd8e3f…32a/c632c1…bfb。
- 新增tests/smoke_tool_service.py：实际V26子进程SERVO_SIMULATION_ONLY=0，但所有设备/控制/曲线都指定自建127.0.0.1假端点，不访问机器人；假驱动按现有41字节/CRC协议回传并注入一坏CRC。验证真实入队/worker普通复位后正转OK→新鲜停转→CSV落盘、反转RELEASE_CONFIRMED、手动停止后零迟到正反转、[ToolTrace]和坏CRC计数。另tests/smoke_offline_service.py实进程隔离验证接口4/6实物命令拒绝/SIMULATED_OK/取消/零假电批连接通过。两个冒烟单列，不把假驱动成功当物理停转/真机通过；均在临时副本执行并回收自有子进程。
- 更新TIGHTENING_ADAPTATION顶部具体改造/诊断字段/接口4/更新验收，FIELD指南/诊断报告后续状态、PROJECT_CONTEXT与本日志。源码和本轮无设备验收完成；没有连接真实电批/机械臂/相机、运行本项目Play、实际Linux打包、Git提交/标签/推送，也未改现场配置。退出查询/调度节奏和90秒预算本轮未优化/放宽，上次20mm仅走10.59mm仍须后续处理；实际零反馈根因需新报告定位。下一步先用旧软件安全停旧服务，再完整构建新目录部署，退出Play检查Console/日志，核对真实JSON双端点、空闲模式、工具/User/方向和有效停转反馈后监护短距离逐项验收；无新Inspector绑定，不以默认20mm完整周期直接验收。

## 2026-10-30：对照同学柔顺卡入/退出V2（只审查与提出迁移方案）

- 用户新发更新包，要求比较当前差异和改进思路，未授权本轮迁移。重读AGENTS/PROJECT_CONTEXT/WORKLOG/Git状态，保留全部通信/数据/手动底盘/正式连接/拧紧适配未提交修改。读取新包README/VERSION/使用方法/验证/哈希/依赖及全部核心Python、六组测试；逐项对照20261023原件、退出补丁、当前HybridExit/优化退出/ContactCycle/UnityClient、网关/反馈/配置/构建。复核用户Dobot V4.6 PDF印刷112–113页和官方SDK取力接口，不将同学文档中的硬件/安装命令当成本轮操作授权。
- 明确本次电批28Nm/协议/判定/滤波相对原件未变，实质是卡入也用小步实测、两向连续载荷减速、12/18N轴向软停、八轮有改善搜索且限制载荷转移、0.30mm偏移、异常持久文件和只读probe。指出当前退出已有小步实测/力限，不把旧功能算作全新；当前适配写死两轮/插入30s/独立JSON行程需要联动，不能只换退出脚本。
- 16哈希与清单一致（清单CRLF用只读管道规整，不改原件）。/tmp只读离线runner在Ubuntu/Python3.8.10、NumPy1.24.4、Matplotlib3.7.5运行随包46测试全通过，测试主进程禁止网络；已检查子进程仅dry-run/check/参数互斥验证。补充假Plant检查复现：Stop回执失败仍completed并删除状态；blocked记录复位跳过仍存活PID；现有两轮参数传入V2后总轮数仍2。未连接任何实物、运行原件GUI/execute或本项目服务/Play，不以离线通过当工艺/硬件验收。
- 新增.codex/TIGHTENING_V2_REVIEW_2026-10-30.md，记录差异、源码位置/文档依据、风险、最小迁移与短行程验证方案；更新PROJECT_CONTEXT及本日志。本轮未修改运行代码/现场JSON/场景/项目设置、未打包或Git写操作。当前运行版本仍contact-20261023/接口4；建议保留Unity独占IO和ContactCycle编排，迁入双向算法，统一取力/有效参数/预算/版本，接完整周期持久锁，保留停止失败保护及10-30修复。报告/比较已完成，迁移待用户批准；暂无新增Unity手动检查或Inspector绑定。

## 2026-10-30：迁移柔顺卡入/退出V2到软件（接口5）

- 用户批准开始修改。重读项目/父级AGENTS（内容一致）、PROJECT_CONTEXT/WORKLOG、Git状态和V2审查；核对新旧算法、ContactCycle/UnityClient/V26、网关/反馈/配置、Servo启动/版本/证据、现场面板完整流程/恢复、打包及相关测试/指南。保留前轮未提交改动，不覆盖同学原件或现场JSON。
- 改cr10af_exit_optimized引入V2双向实测小步/连续减速/8轮改善搜索与负荷转移拒绝，保留Unity共享client/cancel、停止失败不成功/释放保护；ContactCycle两向、HybridExit公共run/CLI统一V2，实物CLI不允许绕现场入口。卡入≤0.4mm/s/0.10mm、退出≤0.6mm/s/0.15mm，有载进一步缩步，12/18N软停与0.30mm偏移保持。6个数值方法AST对V2原件一致。电批28Nm判定/帧协议、底盘/升降/视觉/粗定位CP与间隔未变。
- 新contact_session.py由C#传SERVO_CONTACT_STATE_PATH固定到persistentDataPath/contact-session.json，独占创建、fsync/原子保存、有界JSON/所有权/PID/身份核对。覆盖完整接触周期，阶段立即/段内约1Hz检查点；完整历史仍在algorithm_result，不塞入状态文件。仅插入成功、异常、取消/重启保留，完整安全退出/停止/释放后才清；补收尾期间取消不能报成功。模拟不读写清除真实记录；遗留记录挡住新目标/偏移/粗定位、手动电批和快捷键入队，保留原取消锁。
- Field面板新增人工解除接触复核：先结束占用/机器人及电批停止、同一设备/User/Tool、旧操作进程不在，再经Unity只读contact_probe复核全局与原始力/力矩、工具/反馈，电批新鲜无错误低速稳定0.3s；失败保留，不运动/使能/切坐标/清零/自动续跑。恢复日志带旧记录/观测写入现场报告。本机停止解锁与接触恢复分开；仅插入完成仍可能接触，不能接着盲点仅退出。单独机械臂测试仍不控制电批，须人工先确认停转。
- 网关统一ReadGlobalToolWrenchAsync的GetForce()，读前后检查Tool/传感器/新鲜度，保留User改变/原始力硬保护；contact_probe无运动租约。带参API文档也合法，本次兼容同学新现场用法，不用失败零力回退。UnityClient/网关/服务/Servo改contact-compliant-v2-20261029/接口5，启动/附加/准备/周期核对目录与版本，拒绝旧3/4服务混用。新建插入预算90s，旧JSON不自动改；有效速度预算校验/面板日志同步，未封顶step/speed时长拒绝不再适用V2（实际受0.25s周期约束），实际网关时间/力限仍保留。未直接消除退出20mm/90s查询调度问题。
- 新tests/test_compliant_v2.py共29项，覆盖数值/实际位移/减载、Stop/存储失败、跨实例/重启/PID/身份/所有权、完整周期跨等待/拧紧/释放、仅插入保留、取消竞态、全局/原始力恢复、手动入队互锁及隔离服务状态/报告不读真实文件。实物服务内的模拟动作不改/清记录，状态仍可显示真实互锁。原配置/升级/诊断/时长/隔离测试按新策略接口更新。Python完整122运行121通过1长时跳过，禁止非回环连接。C#FieldRobot新增8项为129（工具不符/中途变化、无参GetForce、只读无Stop/运动/坐标变化、非有限力/过期），FieldWorkflow110、Offline22、Console23，共284通过。
- 新tests/smoke_contact_v2.py使用实际V26进程+生产C#网关，Dashboard/反馈/电批均自建127.0.0.1，验证完整插入/拧紧/退出、仅插入保留、拒绝盲退出/手动、重启仍锁、显式只读恢复。FieldRobotHarness增加专用--contact-gateway分支，不影响常规测试。原实际进程假电批正转OK/新鲜停转/CSV、反转释放/人工停止及隔离模式完成/取消/六实物命令拒绝/零电批连接冒烟也通过。测试socket经审核仅回环、自有进程均回收，不将假设备成功当物理停转证明。
- 主+Editor独立编译0错误68警告，输出/tmp/compliant-v2-build-*，仅临时targets跳过缺失本机分析器；预检包括新模块/字体/Agg通过，diff检查通过，同学原件16哈希一致。新增V2迁移/操作指南，原适配/现场指南顶部改接口5并保留历史，审查文档标记后续迁移；Editor后处理额外复制V2指南，顶层.py原复制逻辑已包含新模块。同步PROJECT_CONTEXT/本日志。
- 源码及无设备验证完成，未连真实设备/生产Play/Unity画面验收/实际Linux打包/提交标签推送，未改现场JSON/场景/Prefab/ProjectSettings或Unity生成目录。下一步用户退出Play导入，手动检查新区域滚动、有效参数/预算提示/恢复确认（无新增Inspector绑定），安全关闭旧服务后完整构建到新目录，核对端点/实际工具与两类力/有效停转，再监护短行程验证；不以默认20mm或离线通过替代工艺验收。

## 2026-10-30：修复本次现场普通仿真/下发/插入与无预检报告问题

- 用户授权找因并修复三项；随后明确仅仿真模型底盘动，最后亲自确认开启实时反馈是仿真机械臂不动原因、关掉已恢复。重读父/项目AGENTS（同哈希）、PROJECT_CONTEXT/WORKLOG/Git状态，保留通信/拧紧/数据/底盘等全部原未提交修改。读取Simulation/ArmController/MissionController/RealRobotFollower/ChassisController/BITStarPlanner/IK状态还原、场景相关只读字段、Field Settings/Panel/Dobot流程/Servo/ContactCycle、现有测试及指南；已有testdata最新仅10-29，当前机器Player.log也是旧日期，未冒充本次现场日志。只读现场同名JSON见20mm/30s，与照片预算拒绝一致；没有改现场配置。
- 普通仿真入口原未关闭反馈跟随，ArmController.externalControlActive使StartArmSequence直接return；原全流程只赋followEnabled=false也会遗留外部标志。Simulation新增统一只针对模型的模式交接，用完整DisableRealRobotFollow+实际arm释放，更新SyncToggle且不在仿真页恢复已保存同步许可；普通开始/切页/模拟入口共用，已有实物/离线任务则拒绝。不连设备/断端口/发运动。不改路径、角度/单位、IK或同学V2数值方法。Arm/Mission增加播放、停靠/等待及冲突日志，不再无声拒绝。
- 截图下发/插入明确由V2有效0.4mm/s而旧20mm/30s不可能预算挡住；原Validate还把此检查耦合保存/连接/关节微调/仅退出/恢复。Settings保留原严格默认，新增可分离预算和按方向检查；Panel执行所选方向前严格校验，Dobot通用关节占用/Servo配置不执行未用阶段预算，Python将配置期预算校验移到真实start按workflow，在prepare/tool/线程/租约/持久文件前拒绝。原数值范围、力限、方向、有效反馈、停止、持久接触互锁保持。
- 面板新增明确行程/有效速度/理论时长/预算及“补足V2预算并保存”：仅显式点击才保存时间增量max(90,ceil(理论+30))，保留更长值，超过600拒绝且不部分修改；不改速度/行程/力限/方向，清本次确认。20mm旧30补90仅消除不可能预算，仍不承诺查询/停止/搜索耗时能在90s完成，保留现场短行程验收要求。
- 原RunAsync在Busy/BeginReport前的参数/计划失败不会建报告；现在预检拒绝也保存配置草稿、结果/原因、日志、构建信息，明确未进入执行阶段。预检FailureCause不沿用上次周期首错，ExportReport preflightOnly不结束另一任务诊断或混入上次周期失败/清理证据，失败后重新确认。
- 测试：新增SimulationModeHarness编译真实ArmController/RealRobotFollower及从Simulation提取的原入口守卫（含UI调用次序断言），假Unity执行器复现占用/修后播放/遗留标志/四种任务不抢占等10通过，未调用native MuJoCo或真实Unity场景。FieldWorkflow由110增120，检查分阶段/旧预算可保存/修复不增授权/不缩短/超600不部分改。Python配置新增3项，完整125运行124通过1长时跳过；FieldRobot129、Offline22、RuntimeConsole23，共C#304通过。
- 实际Python进程+生产C#网关+自建127.0.0.1假机器人/电批smoke_contact_v2通过：旧预算允许configure、20mm/30s真实插入/完整周期在cycle_id/接触文件变化前拒绝，未用插入30不挡独立退出，仅插入成功/重启仍互锁，旧预算允许显式只读恢复，原完整卡入/拧紧/退出仍通过。沙盒不允许socket的首次检查退出PermissionError后，经审核仅开放自有回环测试；全Pythonrunner有非回环拒绝守卫，子进程均回收，绝无实物连接。
- 主+Editor编译0错误68警告（输出/tmp/field-regression-build-*，临时targets仅跳过本机缺失分析器）、diff检查通过；测试日志/tmp/field-regression-{python-tests,robot-tests,contact-smoke,upgrade-tests}.log。更新FIELD指南、随构建的V2指南、PROJECT_CONTEXT及本日志，接口5不变，要求完整部署修复后的C#/Python，不混用旧服务。源码及无设备验证完成；未打包/提交/标签/推送、未改场景/Prefab/ProjectSettings/Unity生成目录或原件。
- 待人工Unity检查：退出Play导入无编译错，无新增Inspector绑定；打开实时反馈后点普通开始仿真应自动释放模型，确认底盘停靠→机械臂播放日志；有实物任务不可抢。现场核对行程后按新预算按钮并重新确认，先短行程/只读再真实测试；故意无效预算应在“最近报告”产生未执行报告。未做画面/实机验收，不能把回环假设备通过当真机到位或工艺验收。

## 2026-11-12：合入伍老师新UI前的GitHub源码备份教学（未执行上传）

- 目标：用户要求先上传上一次版本，继续由用户手动执行，并解释每一步命令。本轮按当前My project21.5未合入新管理UI的开发版准备教程，未代执行Git提交或推送。
- 读取父/本工程AGENTS、WORKLOG、PROJECT_CONTEXT、旧PUBLISH/Release草稿、Git状态/分支/标签/日志、.gitignore与tests/.gitignore、Player版本及原件对照测试引用。48个跟踪修改、86个未跟踪文件及其他旧工作全部保留；新增教学文档另计。
- 只读核对本地当前release/software-v1.0及GitHub同名分支均为e9062176009174a2a4eb813f09cd4d405497ed20，v1.12-test.20261028已有；新建议v1.12-test.20261112本地/远端无同名标签。Github插件编码斜杠branch URL被参数校验拒绝，随后以matching-refs接口核对成功，无远端写操作。
- 新增.codex/PUBLISH_2026-11-12.md：按当前发布分支编排目录/状态、fetch、指定目录add、暂存审阅、commit、push分支、检查并建立/推送新标签、比较本地及远端分支/标签提交哈希；逐条解释作用和异常停止位置，不复用旧教程的integration切换合并。
- 新增.codex/RELEASE_v1.12-test.20261112.md作为可选测试Release说明，围绕通信/手动底盘/运行档案/柔顺V2/普通仿真及预算修复，区分10月30日历史测试与本轮未复跑状态；源码备份不宣称实机验收/新安装包，保留Player1.9.0和原大资源忽略规则。
- 更新本日志及PROJECT_CONTEXT；同步父级记录和教程入口。没有修改任何业务源码、场景、Prefab、meta、ProjectSettings、忽略规则或运行配置。
- 验证：git diff --check原有改动无空白问题；add --dry-run核对目标不实际暂存。测试会读取ExternalCode内新原件，教程保留完整ExternalCode，避免只加顶层Python导致复算缺依赖。最大未跟踪文件约3MB，无需为本轮引入LFS/重写历史。最终再次核对源码哈希及Git索引/refs保持不变，并检查新文档空白与路径。
- 教程和说明准备完成；实际暂存/提交/fetch/推送/标签/Release尚未由本轮执行。未复跑Unity编译、Play、软件测试、Linux构建或设备动作。
- 下次从用户第8步核对结果开始，确认GitHub分支/标签与新HEAD一致，再考虑选择性迁入根SimulationPlatform新UI；不要覆盖旧标签或把未提交状态当已备份。Unity仅需用户保存文件、退出Play并确认当前脚本编译无错误，无新增Inspector绑定。

## 2026-11-12：讨论伍老师新管理UI的选择性移植方案（未实施）

- 目标：用户要求“先说思路”。重读父/本工程AGENTS、WORKLOG、PROJECT_CONTEXT及新UI核对报告，查看Git状态/历史/标签，读取当前与新ProjectList/ProjectItem/SceneItem、RunHistoryPanel/TaskList、SceneEdit/ProjectEdit、数据模型与Editor验证入口，解析双方主场景相关UI层级。
- 本轮开始工作区干净。只读GitHub确认发布分支及新附注标签解引用均为f22d6b424ec585cff4270ebfcad2344b0a7d53d0，与本地一致，合入前备份已完成；助手未代执行上传。新UI仍位于父目录SimulationPlatform，未导入。
- 确认关键差异：当前MainScene不是老师旧MainScene的相同副本；当前通过RunHistoryPanel动态创建历史及数据导出页，老师新版自带静态Task/Step面板。不能直接整场或整目录覆盖；新静态记录页若直接接当前脚本会缺分页/导出等新增绑定。
- 推荐分批：后续从备份建集成分支；先迁24张图片及实际需要的行Prefab/样式，按UI组经Editor迁主场景并重绑；再合搜索/分页/显式ShowEditPage/文件名/预览交互，保留当前保存、日志、碰撞sidecar恢复和替换流程；最后验旧项目/仿真/记录与重开持久化。场景YAML改动风险来自层级及序列化引用，优先Editor操作或一次性Editor迁移工具，保留原MainScene.meta和核心管理器。
- 项目记录按钮建议接现有RunHistoryPanel.Open，保留来源/结果/分页/报告与ZIP；不启用老师旧静态面板作为第二入口，不重复复制同GUID TaskCell/StepCell。Simulation及History、RunRecorder/RunRecord、IK/BIT*和机器人/底盘/电缸/Python控制保持现有实现。
- 必要适配：Project.Time/SceneModel.Time/GlbModel.FileName作为可选字段，旧XML缺字段能加载；缺时间和原始名按既有记录/路径回退，场景列按真实语义显示保存时间。项目状态区分仿真完成、已下发、中断与真实结果。仅补界面必填/格式校验及菜单返回一致性，不自行编造硬件范围。
- 预览修复要保留现有OnModelLoaded的碰撞恢复顺序，另安排仅编辑页的最终相机定位/同步，避免为了新UI调整共享基类而改变RunScene模型加载；重点验证异步加载后刷新、聚焦、退出重进和无旧画面。
- 本轮仅更新父/子WORKLOG与PROJECT_CONTEXT记录方案和新备份事实，没有移植代码/场景/资源/meta、创建分支或执行设备动作，没有编译/Play/测试；源码及Git refs保持原状，git diff与文档空白检查用于核对记录范围。
- 思路准备完成，实施尚未开始。后续从集成分支和资源/引用映射开始；Unity验收按项目列表→新建/编辑→模型/碰撞→仿真→返回→历史/数据→重启开展，核对三类List/Edit引用、ModelParent/Camera/RawImage及记录返回目标，无需本轮调整Inspector。

## 2026-11-12：实施伍老师新管理UI选择性移植

- 目标：用户“继续吧”授权按前述思路实施。先读父/子AGENTS、WORKLOG、PROJECT_CONTEXT、新UI核对报告、三方增量、列表/编辑/导入/预览/菜单/数据脚本、历史动态入口、Editor验证及glTFast本机源码。任务前仅两份方案记忆修改，均保留；从f22d6b4创建integration/wulaoshi-ui-20261112，不动发布分支/旧标签。
- 先说明MainScene YAML引用风险。新UI不是完整工程，以当前版本保留控制和历史，三方合并老师UI增量；ProjectList冲突按新列表字段+现有RunHistoryPanel入口处理。
- 修改14个既有管理/预览/数据C#（ModelMouseInteraction，JointEdit/JointList、SceneEdit/SceneList、ProjectEdit/ProjectList、ModelImport、Menu/MenuItem、Project/SceneModel/GlbModel、PathTool）；新增ProjectItem、SceneItem、ManagementUiRules及对应meta。迁24PNG及meta、2个新行Prefab及meta，更新确认/消息/接头/用户/状态5个Prefab样式，所有既有meta保持。
- 新增Editor迁移/验证/GLB冒烟三脚本及meta，新增tests/ManagementUiFixtures/create_preview_glb.py，新增本目录MANAGEMENT_UI_MIGRATION_2026-11-12.md并更新父/子记录。不复制旧Task/Step重复GUID资源、RunRecorder/PendingParamLog meta、旧SelectedObjectRecord或整包控制代码。
- MainScene通过/tmp完整隔离副本的Editor工具，按ProjectTabPanel/SceneTabContent/JointTabContent组迁移并重绑。保留原场景GUID、共享相机/模型宿主/ModelRoot层级和当前管理器，移除宿主旧弹窗控件，保留现有动态历史/报告/ZIP入口。回写前从备份场景完整重跑通过，实际场景无重复fileID/缺失本地引用；既有meta字节未改。
- 功能：名称搜索、三列表10条分页/总数/空结果/末页夹紧；三编辑显式入口、标题/面包屑/返回取消、GLB选择和空提示；缓存Edit引用且兼容旧Main查找。主菜单与子菜单统一编辑保护。增加可选时间/原始文件名兼容旧XML，场景时间明确保存时间，删除关联场景不默认改选。
- 状态根据当前来源/模式/结果/Completed显示仿真完成、已下发、中断/停止、运行完成、历史成功等，未将仿真当实物完成。保存前检查名称/模型成功加载和有限数值，不增加或放宽硬件范围，保留原有日志/快照/替换/碰撞sidecar流程。
- 预览保留原OnModelLoaded碰撞恢复位置，另加最终OnPreviewReady避免相机被覆盖；相机围绕包围盒中心缩放，按模型/视窗调整距离、近远裁剪面，1mm模型不被旧近裁剪截掉。加载revision+实例化串行处理取消/迟到结果，不改GLB根层级或机器人坐标单位。
- 隔离验证过程：Unity初次沙箱启动受已有授权数据库只读限制，经自动审核允许后仅在/tmp运行。修正Editor Scene同名冲突和2022.3 API；迁移工具初次错误映射Unity原生层级字段导致副本断言/退出，改为仅托管业务引用、保留Transform/组件所有权，原工程未受影响。已从干净备份完整重跑成功、退出0。
- 最终Unity编译无C#错误，83项检查通过，涵盖必要绑定、旧XML、状态、离轴/毫米预览、22条内存搜索分页、删除末页、空列表和缺失关联；原历史预览中文字符/滚动/结果/详情/返回通过。实际中文空格GLB导入、连续保存文件复用、写/读隔离XML、重载已保存文件、取消后不回写通过；glTFast测试专用官方Uninterrupted代理仅用于非Play冒烟，生产默认未改。
- 测试只读/写/tmp副本的临时模型、配置和操作日志，不连接硬件或生产DB。图形截图试验未形成有效验收证据，不计GUI验收。独立迁移/验证批处理退出0；组合冒烟PASS后的本机Unity退出阶段停滞，已回收本次自建进程，不操作用户Editor。日志/tmp/wulaoshi-ui-20261112/{unity-migration-final,unity-validation-final,unity-save-reopen-final}.log。
- 哈希确认原控制/规划/历史后端、RunScene、ProjectSettings/Packages/ExternalCode及所有原meta保持。MainScene原有TransformHandler/MainWindow两处Missing Script保持原ID/GUID/内容，无新Missing，单独留待后续查旧脚本来源。UserCell/JointCell文本遍历顺序保持。恢复未变内容原换行，MainScene保留CRLF，使用git -c core.whitespace=cr-at-eol diff --check通过，无永久Git配置改动。
- 当前源码、资源和场景移植完成，未提交/推送/打包，未Play或实物验收。下次先在Editor走搜索分页→新建编辑保存取消→真实模型预览/切割重开→仿真返回→历史/报告/ZIP→重启，并查目标分辨率/长名称/中文。新字段已自动绑定，Inspector重点为三List的Edit/Prefab/分页搜索及三Edit的BasePanel/ModelParent/RawImage/Camera和按钮，无须重配设备。验收反馈后小步修订再按用户流程提交。

## 2026-11-12：修正新项目页灰底、说明列表留白

- 目标：用户提供Play截图反馈界面空白。重读父/子AGENTS与WORKLOG、PROJECT_CONTEXT，检查git状态，读取MainScene、老师新MainScene、ProjectList/ProjectItem、迁移与验证工具。工作区保留上一轮全部未提交移植，不回退或重做该批改动；先备份本轮3个代码/场景输入到/tmp/wulaoshi-ui-background-20261112。
- 原因：选择性迁移ProjectTabPanel时遗漏上层ProjectManage自身Image颜色，主工程白色alpha=0.392、老师新场景为0，导致标题/边距/分页周围蒙灰。深蓝列表下半部分则是原视口撑满窗口，当前截图只有3条记录，不是列表丢数据；本轮不擅改表格高度或填充假行。
- 修改MainScene仅Image组件1531501283的m_Color.a从0.392到0，保留CRLF、对象/层级/引用/meta。已先说明场景YAML引用风险；未用Editor整场保存。
- 修改Assets/Editor/ManagementUiMigration.cs显式从来源复制ProjectManage的Image颜色，避免重跑遗漏；ManagementUiValidation.cs新增父背景透明断言，检查总数84。仅在/tmp隔离工程新增一次性渲染帮助器，未加入主工程资源。
- 验证：Unity2022.3.62f2c1实际图形渲染1920×1080，以3条内存项目复现修前灰底、目视确认修后深色背景；84项管理检查和原历史预览检查通过。从HEAD备份场景在/tmp完整重跑迁移工具成功并再次通过84项检查，两个进程均正常退出0。未Play、未操作用户正在运行的Editor、未读取生产库或连接设备。
- 证据：/tmp/wulaoshi-ui-background-20261112/{before.png,after.png,render-validation.log,migration-recheck.log}。修正阶段与备份的场景diff只有一个颜色字段；其他业务脚本/资源保持上一轮状态。Git空白、原meta与本地fileID检查通过，未提交/推送。
- 更新父/子上下文/日志与MANAGEMENT_UI_MIGRATION_2026-11-12.md，记录84项和项目页真实预览范围。该灰底问题修复完成，其他页面/完整Play仍按交接验收。
- 用户手验：退出截图中的Play，重新打开MainScene再运行。Inspector检查SimulationPlatform/Canvas/MainWindow/ContentPanel/ProjectManage的Image→Color Alpha=0；标题/四周恢复深色。无需重挂脚本/替换图片，三条记录与共3条应保留。下次如需紧凑表格，另按用户指定布局调整，不把原深蓝空间误判为未加载。

## 2026-11-12：核对运行记录列表与详情是否有新UI设计

- 目标：用户截图询问记录页是否未改，还是老师没有设计。读取父/子AGENTS、WORKLOG、PROJECT_CONTEXT、新UI审查报告、ProjectList、RunHistoryPanel、TaskList及新旧老师场景/记录脚本/行Prefab；git状态仍为前两轮未提交移植，全部保留。
- 确认截图来自RunHistoryPanel动态创建的“项目运行记录”列表，项目入口仍是RunHistoryPanel.Open；列表及详情布局没有在本次迁移中重做。当前后端具备来源筛选、50条分页、步骤详情、报告目录和ZIP导出，不能直接替换成老师的旧静态页而遗漏绑定。
- 老师已有记录/步骤页设计，但本次未更新：新旧TaskList.cs、StepDetailPanel.cs、TaskCell.prefab、StepCell.prefab逐字节相同；MainScene中TaskTabPanel完整175对象与StepTaskPanel完整139对象（含组件）的序列化内容也完全一致。不能说他没有设计，也不能把旧页算本次新增UI。
- 本阶段只核对和解释，更新父/子日志/上下文；没有修改C#、场景、Prefab、meta、数据或设备，未编译/Play（无运行代码变更）。git diff用于确认记录范围及历史代码保持。
- 问题核对完成；后续若实施风格统一，从RunHistoryPanel列表/详情外观入手，保留当前业务接口。截图当前真实运行筛选显示0条，空表不说明其他筛选无记录；本轮无新增Inspector字段或必须手验的绑定。

## 2026-11-12：统一运行记录列表与步骤详情的新UI样式

- 目标：用户“继续修改吧”授权统一两页视觉并保留现有功能。先读父/子AGENTS、WORKLOG、PROJECT_CONTEXT，检查git状态；读取RunHistoryPanel、TaskList、StepDetailPanel、RunTypeChose、RunRecordItem/StepCellItem、RunRecord/RunStepRecord、RunRecorder查询、PathTool及原Editor验证/资源。已有全部UI移植和灰底修正保持；本轮起点哈希与5份输入备份在/tmp/wulaoshi-history-ui-20261112。
- 修改RunHistoryPanel：继续按需创建动态页，复用现有字体/图片/行Prefab；两页使用深色底、面包屑、标题色条、紧凑操作、分列表头和底部栏。记录页保留全部/仿真离线/真实筛选及50条分页，增加计数、页码、空状态和错误空状态；详情保留时间/结果摘要、步骤、采集值/未采集、数据状态、目录/ZIP入口。移除旧的大按钮与单行斜线表头排版，行内文字换行并按内容计算高度。
- 修改TaskList仅绑定新增显示元素、更新计数/空状态/页码，数据赋值后再计算行高；查询条件/分页容量和导航公共入口保持。修改RunTypeChose选中项文字色；修改StepDetailPanel增加步骤计数、中文状态摘要和打开时清理旧数据状态，原读取档案/打开目录/ZIP导出方法逐字节保持。
- 新增RunHistoryTableLayout.cs及meta：视口尺寸变化时填满宽度或保留最小可读宽度，重新计算已有长文本行高，横向滚动同步表头，无Update成本；原场景、Prefab及全部原meta未改，无新增Inspector挂载。
- 扩展Assets/Editor/WulaoshiMigrationValidation.cs，检查新面包屑/分页、紧凑按钮、目录/ZIP绑定、AutoHide配置、无ID空列表（不接触DB）、长摘要自动增高。临时渲染和DB帮助器仅放/tmp副本，不加入主工程。
- 验证：隔离Unity2022.3.62f2c1编译无C#错误，84项管理+扩展历史检查通过。53条临时LiteDB记录19项通过：首50/末3条、页码、真实26/仿真离线27筛选、实际按钮监听打开详情/返回、3步骤+摘要、缺测/实测、长说明、缩放后行高、窄窗口1640最小宽度及表头同步、空状态及返回项目。夹具只用/tmp数据库，结束后删除夹具记录；不进入Play或连接设备。
- 实际渲染1920×1080/1280×720列表/末页/空状态/详情/窄视口；已目视确认整体样式和字段。初次临时fixture把float参数写成字符串导致测试脚本编译失败，修正后通过。uGUI包源码明确非Play总显示滚动条，帮助器显式驱动布局/ContentSizeFitter并按运行时bounds规则呈现显隐，生产仅配置AutoHide；不把这种预览写成完整Play/真实ZIP验收。最终日志/tmp/wulaoshi-history-ui-20261112/final.log，退出0。
- 核对：与本阶段起点相比，仅4个既有运行时C#及1个Editor验证改动、新增布局脚本/meta，另更新父/子日志/上下文和移植说明。MainScene/Prefab/既有meta、RunRecorder/数据库结构、控制/规划/RunScene、Packages/ProjectSettings/ExternalCode保持，git空白与资源GUID检查通过。未暂存/提交/推送/打包。
- 当前两页样式修改及隔离检查完成。用户需停止Play、等待编译后重进项目→运行记录；手验三筛选、翻页、空列表、详情长说明/滚动和返回；有效数据档案的打开目录/ZIP仍按原流程现场检查。无需Inspector调整或重新配置设备；下一步据真实画面反馈小范围修订，再按用户手动Git流程提交。


## 2026-11-27：公司名称统一为XX公司

- 目标：按用户明确更正，清理项目记忆中的旧公司称谓，以XX公司作为今后统一名称。
- 读取父/主工程AGENTS、WORKLOG、PROJECT_CONTEXT、Git状态和当前手册生成工具；扫描全部项目.codex记忆。开始已有主工程CAD/Windows分析记录和未跟踪文件，本轮完整保留。
- 修改根WORKLOG/PROJECT_CONTEXT中的5处历史引用，改为中性材料描述，避免指向不存在的更名路径；父/主工程PROJECT_CONTEXT均新增优先名称约定，并在两份WORKLOG记录本次更正。未修改或更名用户原始参考文件。
- 同步当前交付手册封面公司文字为XX公司，生成器显式使用XX公司，配套审阅说明和核对记录使用中性参考名称；从现有Word最小替换而非重生成正文，之后同步PDF。
- 验证通过：所有项目.codex旧中文公司称谓为0处，Word/PDF封面仅显示XX公司，生成器后续封面规则一致，PDF仍为29页；1611份已跟踪业务文件及原版式参考哈希保持。无需Unity编译、Play或Editor/Inspector检查，未连接设备或修改软件控制。
- 本次名称更正完成；后续以XX公司续写和审阅手册，具体内容仍按已完成前三章、四至七章框架继续，无新增功能问题。
