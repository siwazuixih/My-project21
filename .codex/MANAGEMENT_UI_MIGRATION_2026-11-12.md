# 伍老师新管理 UI 移植说明

日期：2026-11-12。分支：`integration/wulaoshi-ui-20261112`。基线：已上传的 `f22d6b4 / v1.12-test.20261112`。本轮代码、资源和场景已经写入工作区，尚未提交、推送或打包。

## 已迁入

- 项目/场景名称搜索；项目、场景、接头列表每页10条、总数及前后翻页。
- 新项目和场景行，显示关联模型/接头、时间、备注和项目状态。
- 三类整页编辑的标题、面包屑、返回、取消、保存、上传占位和已选文件提示。
- 24张配套图片、新ProjectCell/SceneCell，以及确认框、消息框、接头/用户行等样式更新。
- GLB导入扩展名检查、非空和有限数值格式校验。仅做管理页输入校验，没有增加或放宽硬件参数范围。
- 原始文件名、保存时间和旧XML缺字段的兼容；修复换接头文件后的保存以及重复保存复用路径。
- 默认斜视、聚焦、比例缩放及以模型包围盒中心观察；按模型尺度设置预览裁剪面，避免毫米模型被旧近裁剪面截掉。
- 页面关闭/切换后拒绝迟到加载结果，模型实例化串行处理；顶部菜单和模型子菜单统一要求先返回编辑页。

## 保留的现有实现

- 仿真及真实运行继续使用原RunScene、Simulation/History、Mission、Arm、IK/BIT*、反馈跟随、设备连接/停止、底盘、电缸和Python流程。相关文件与备份哈希一致。
- 新项目记录按钮调用现有 `RunHistoryPanel.Open`，保留历史筛选、50条分页、步骤、报告目录和数据ZIP导出。不启用老师场景中的旧静态TaskTabPanel/StepTaskPanel。
- 复用 `Resources/Run/History/TaskCell`、`StepCell`；没有再在Prefabs目录复制相同GUID的资源，也未替换RunRecorder/PendingParamLog的meta。
- 原场景GUID和所有原有meta均保留。未修改ProjectSettings、Packages、ExternalCode、现场配置或实际项目数据。
- 未迁入旧SelectedObjectRecord等没有本次调用闭环的结构，未更新软著源码交存或说明书截图。

项目状态采用“已配置、运行中、仿真完成、已下发、已中断、已停止、运行完成、历史成功、结果待确认”等明确文字。仅配置场景不称设备就绪；没有Completed字段的旧实物成功记录标为“历史成功”，不补造到位证据。场景时间列显示“保存时间”。

## 场景处理方式

在 `/tmp/wulaoshi-ui-20261112/project` 独立工程中，用Unity Editor迁移三个管理UI组，并重绑相机、模型宿主和业务组件引用。只复制组件的托管序列化字段，不改Unity管理的层级/组件内部身份。工具从备份场景完整重跑通过后，再把生成的MainScene回写主工程。

原模型宿主和ModelRoot层级保留，旧弹窗控件移除，三个宿主常驻，整页编辑默认隐藏。编辑页相机通过新增最终预览回调定位，现有OnModelLoaded碰撞恢复流程顺序保留。当前场景沿用原CRLF换行，未做永久Git配置修改。

用户随后提供的Play截图暴露父背景漏迁：`ContentPanel/ProjectManage`自身Image仍是旧半透明白色（alpha=0.392），而老师新场景为透明（alpha=0）。已将MainScene仅该颜色字段改为0，迁移工具也显式复制此父节点颜色；没有重写层级或改变按钮引用。三条记录下方的深蓝空区来自原列表视口撑满窗口，保持原分页布局。

## 验证结果及范围

用户随后授权继续统一运行记录与详情页，现已完成两页动态布局的样式适配：面包屑与标题色条、紧凑动作/筛选、分列对齐表头、底部计数与50条分页、空记录提示、详情数据状态栏及长文本行高。新增RunHistoryTableLayout在尺寸变化时调整宽度/行高，横向滚动同步表头；沿用原历史行Prefab和全部既有meta，不再修改MainScene。

本阶段隔离Unity编译、84项管理与扩展历史验证通过；53条隔离LiteDB记录的19项检查通过，覆盖50+3条翻页、真实/仿真筛选、实际详情及返回按钮监听、实测/未采集、长文本、窗口缩放、横向表头同步和空状态。临时数据已清理。1920×1080/1280×720实际渲染及日志在 `/tmp/wulaoshi-history-ui-20261112/`，预览为`records.png`、`empty.png`、`detail.png`、`narrow.png`、`detail-narrow.png`，最终日志为`final.log`。

这些是非Play界面检查。uGUI源码在非Play时强制显示滚动条，预览帮助器显式驱动布局并按包内运行时bounds规则呈现显隐；生产ScrollRect配置为AutoHide。RunRecorder和档案读取/打开/ZIP代码保持，未读取生产数据、触发真实导出或设备动作。用户仍需停止当前Play，等待编译后重进“项目→运行记录”，用现有数据检查筛选/翻页/详情/返回及有效档案目录、ZIP；全部引用由代码生成，无需新增Inspector挂载。

- Unity `2022.3.62f2c1` 隔离批处理编译无C#错误，迁移工具从备份场景重跑成功并正常退出。
- 最新管理验证84项通过：必要绑定、旧XML、状态含义、离轴模型的缩放中心、毫米模型裁剪、22条内存数据的搜索/分页/删除末页/空列表、删除关联场景时不自动改选、空下拉清除旧标题，以及项目父背景透明。
- 原 `WulaoshiMigrationValidation` 历史预览检查通过，覆盖记录资源、中文字体字符、滚动、结果含义、详情和返回。
- 实际GLB冒烟通过：生成的立方体、中文带空格文件名、真实导入/实例化、保存两次复用文件、写入并重读隔离工程XML、重新导入保存文件、最终相机朝向、关闭后迟到结果不回写。只使用测试副本的模型、配置及操作日志，没有访问生产数据库或设备。
- 冒烟在Editor循环中显式驱动生产加载协程，使用glTFast官方UninterruptedDeferAgent供非Play测试；生产默认代理未改。没有将其写成完整Player或真机验收。
- 迁移和独立验证的 `-quit` 进程退出码0。组合GLB冒烟输出PASS后，当前机器的Unity退出阶段有停滞，已回收自建测试进程；没有操作用户主工程进程。
- 全Assets无重复GUID；主场景、新行Prefab无缺失本地fileID或重复对象ID；原有meta、控制/历史后端、外部程序和项目设置哈希保持一致。UserCell/JointCell的文本遍历绑定顺序保持。
- 通过兼容现有CRLF的空白检查：`git -c core.whitespace=cr-at-eol diff --check`。此参数仅影响本次命令，不修改仓库配置。

首轮测试日志在 `/tmp/wulaoshi-ui-20261112/`：`unity-migration-final.log`、`unity-validation-final.log`、`unity-save-reopen-final.log`。首轮截图试验未形成可用证据；灰底修正后，已在隔离工程用真实Unity渲染1920×1080项目页，以三条内存项目复现灰底并目视确认修后深色背景。新截图`before.png`、`after.png`及验证日志`render-validation.log`、迁移复查日志`migration-recheck.log`在 `/tmp/wulaoshi-ui-background-20261112/`。截图仅覆盖项目页非Play预览，不代表全部界面及真实数据运行验收。

## 后续全UI检查

用户随后要求检查全部UI。已补查LoginScene→MainScene→RunScene正式入口，并修正用户返回/新建权限、状态色、编辑底部按钮、登录缺相机及日志标题遮挡等问题。全UI38项、管理84项、历史19项与设备/日志假设备检查通过，28张预览整理为图库。正式入口共4处旧Missing Script仍保留，完整Play/模型/视频/曲线/档案ZIP仍需人工验收。细节及逐页图库入口见[全UI检查报告](UI_AUDIT_2026-11-12.md)。下文两处MainScene缺失描述为管理迁移阶段范围，并非全部场景只有两处。

## 已有问题及人工验收

当前MainScene在迁移前已有两处Missing Script：`TransformHandler`和`MainWindow`。它们在迁移组之外，原组件ID、GUID及序列化内容保持；本次没有用空脚本或猜测绑定掩盖。后续需单独核对历史脚本来源或确认是否已废弃。

用户在Unity中等待导入、确认无编译错误后，从 `LoginScene → MainScene` 验收：

1. 项目/场景搜索、超过10条翻页、删除末页、空搜索与刷新。
2. 三类页面新建/编辑、保存、取消、返回、顶部与子菜单切换；空名称/缺模型/无效数值应提示。
3. 实际GLB及旧模型重开、旋转/缩放/刷新/聚焦、小模型显示与连续换文件；不残留前一个模型。
4. 场景网格切割、保存、重开恢复，接头替换和项目快照保持。
5. 进入原仿真、返回管理，查看记录/筛选/详情/报告目录/ZIP，再重启核对旧项目和历史保留。
6. 实际中文显示、表格列宽、长名称、滚动和目标分辨率。上述Play/画面、原有碰撞实物模型及完整打包验收仍需人工完成。

Inspector绑定已自动写入并验证，无须重新逐个挂载；如手工调整，重点看三个List的Edit/行Prefab、分页/搜索按钮，三个Edit的BasePanel/ModelParent/ModelDisplayImage/modelCamera及返回/取消/保存/上传/刷新/聚焦按钮。原控制和现场参数不因本次UI重绑而重新配置。

可通过 `Tools → Validation → Management UI migration (no hardware)` 重跑84项预览检查。真实GLB批处理冒烟只允许在临时工程执行；测试模型由 `tests/ManagementUiFixtures/create_preview_glb.py` 生成，入口为 `ManagementUiPreviewSmoke.Run -managementUiFixture <临时GLB绝对路径>`，使用 `-batchmode -nographics` 且由脚本自行退出，不添加 `-quit`。测试入口不会自动进入Play。

若Editor正在Play，请先停止，再重新打开磁盘上的MainScene并运行，避免继续看旧内存场景。Inspector中 `SimulationPlatform/Canvas/MainWindow/ContentPanel/ProjectManage → Image → Color` 的Alpha应为0；无需更换Sprite或重挂脚本。

下一步先完成人工验收、按反馈小范围调整，再按用户的手动Git流程提交集成分支；发布分支和旧备份标签目前未移动。
