# CATIA 导入前置转换验证

最新进展（2026-11-27，功能已接入）：用户随后要求加入现有软件。ModelImport按需调用独立STEP转换进程，SceneEdit/JointEdit的过滤、校验、格式提示及原文件名保存均已接入STP/STEP；GLB仍直读，保存后的运行文件仍是相对路径GLB。运行组件、一次性安装器和说明在`ExternalCode/CadImport`，本机独立依赖已离线安装到其中被忽略的`.runtime/linux-x86_64`，不依赖/tmp试验环境，也未改系统/设备Python。新Editor后处理准备目标平台转换文件，不把Linux库放入Windows包。无需改场景或Inspector。

最终隔离Unity编译实际运行源码与新构建脚本，无C#编译错误；驱动生产导入协程/真实转换器、两个页面状态与实际保存方法，45项通过、进程0。包含真实NIST/中文空格及引号美元字符路径、原文件名/GLB相对路径/XML重开、重复保存、尺寸/轴向、转换失败保留旧预览、关闭后拒绝迟到结果、缺Python仅影响STP且GLB继续可用，以及两个页面旧“仅支持glb”文字的运行时修正。构建后处理另通过Linux实际资源复制后运行转换、Windows不混入Linux二进制；不是完整Player构建/Windows执行验证。结果和验证源码在`tests/CadImportFixtures/{integration-result.json,build-runtime-result.json,CadModelImportValidation.cs,CadBuildRuntimeValidation.cs}`，完整证据`/tmp/wulaoshi-step-integration-20261127`。中间发现新.meta的GUID长度有误导致Editor脚本被忽略，已修正并最终重验；既有.meta保持。

此前真实公开STP探针：306/306面网格化、32215三角形，隔离Unity54项通过、正常退出0。输出与探针/结果见`tests/CadImportFixtures/step-glb-validation/README.md`及`nist_ftc07.glb`；正式worker输出与该GLB哈希相同，纯线框STEP实际拒绝且不生成空GLB。CAD Exchanger仍未取得评估包/许可或执行，原生CATIA兼容未实现；老师实际模型、大装配/颜色与完整GUI、Windows目标环境仍待验。操作/依赖部署说明见`ExternalCode/CadImport/README.md`。

此前原生实测：已自行找到公开CATPart并完成cadmpeg0.6.12测试，见 `CATIA_NATIVE_TEST_2026-11-27.md`。该开源转换器未恢复可用模型，Unity复核为零网格；下文87/110项仅指更早的自建STEP中间链路，不表示原生导入通过。原件已保存到tests/CadImportFixtures/native。以下保留第一阶段历史结果。

日期：2026-11-27。已实际验证 **已知尺寸的 STEP → GLB → Unity/glTFast 加载、预览重置、保存与重开**。CATIA 原生文件解析尚未验证：本轮未找到可用 CATPart/CATProduct 样例或原生转换 SDK。

结论支持保留现有 Unity 加载流程、在入口前增加 CAD 转换环节；目前软件尚未增加 CATIA 导入功能，老师的真实模型仍待验。本轮是 Linux 验证，不能代替另一个 Windows 部署任务的目标机验收。

## 环境和样例

- 独立目录：`/tmp/wulaoshi-catia-validation-20261127`。没有安装到系统 Python 或修改主工程依赖。
- Python 3.8.10，官方PyPI `cadquery-ocp 7.7.0` 的CPython3.8/manylinux_2_31 x86_64 wheel，下载后按官方SHA256校验。7.7.2对应cp38包要求manylinux_2_35，不能直接用于本轮环境。
- Open CASCADE STEPCAFControl读写、XCAF名称/颜色/装配结构、RWGltf输出。本轮没有使用CATIA解析器。
- 临时最小工程使用相同Unity2022.3.62f2c1、glTFast6.14.1和主工程缓存中已有依赖。原样复制FileManager、PathTool、GlbModel、ModelMouseInteraction，实际调用保存辅助/XML类及预览重置方法；源文件哈希保持。
- 自建两个已知模型，先输出STEP，再由新XCAF文档读取STEP后网格化导出GLB；不是CATIA原生文件，也不是老师实际从CATIA导出的STEP。

| 样例 | CAD几何，单位毫米 | Unity尺寸，单位米 |
| --- | --- | --- |
| 单件 | 红色100×60×20长方体 | 0.100×0.020×0.060 |
| 装配 | 上述底座＋两根蓝色10×10×50立柱，三个实例 | 0.100×0.070×0.060 |

测试明确采用CAD Z-up→glTF Y-up，再由glTFast转Unity坐标；立柱CAD位置(25,20,20)/(75,20,20) mm，对应Unity位置(-0.025,0.020,-0.020)/(-0.075,0.020,-0.020) m。实际CATIA模型仍需核对设计坐标，不能套用未经确认的轴向假设。

## 实测结果

- **转换87项通过**：STEP读写、三角化、GLB2结构/内嵌buffer、有效顶点/三角形、已知尺寸/轴向、名称/颜色/重复几何与实例位置。
- **最终Unity110项通过，进程退出0，无C#编译错误**：同版本glTFast加载/实例化、尺寸/朝向、装配层级/实例位置、材质颜色、网格可添加MeshCollider、真实预览重置、生产Files复制/相对路径/XML保存后重载/子路径稳定，以及中文/空格路径。
- Unity采用非Play、`-nographics`批处理，检查几何/材质属性和辅助逻辑；没有截图或完整管理页按钮/生产数据库/碰撞侧文件编辑恢复验收，没有启动服务或设备。

## 发现的接入要求

1. **单位和轴向分别核对。** 本库默认数值已从毫米转米，但不自动改变模型轴向；试验转换明确设置轴向映射。
2. **坐标修正要保留在预览重置之后。** 当前ModelImport选加载后的根对象，ModelMouseInteraction.ResetModelTransform清其旋转。用生产方法真实复现：直接旋转根的100×20×60模型在重置后变成100×60×20方向。最终试验输出采用 `CadImportRoot（旋转为零）→CAD_Z_UP_to_Y_UP→零件/装配`，110项包含该反例与修正后的检查。只改了临时转换结果，主工程脚本未改。
3. **实例保留不等于网格复用。** 两个立柱的名称/几何/位置正确，但GLB输出两份独立mesh。小样例可用，大装配需另测体积、导入时间及内存，不承诺自动轻量化。
4. **材质按真实色彩空间核对。** 当前内置管线glTFast将线性baseColor转换为Gamma属性；最终测试按此比较颜色。
5. **固定转换环境。** 本机Python/系统与二进制库有版本约束；独立转换进程可以避免影响电批服务环境。原GLB路径不应依赖CAD工具是否安装。

## 文件与复查

证据均在上述临时目录：

- `validate_step_glb.py`、`conversion.log`、`conversion-result.json`：转换脚本和最终87项结果。
- `unity/Assets/Editor/CadImportValidation.cs`、`unity-validation.log`、`unity-result.json`：最终110项Unity检查，含预览重置反例。
- `download.json`、`production-hashes.json`：依赖来源/校验和生产脚本哈希。
- `fixtures/known_part.step`、`fixtures/known_part.glb`：最终单件样例。
- `fixtures/known_assembly.step`、`fixtures/known_assembly.glb`：最终装配样例。
- `*_raw.glb`保留原默认轴向；`*_unsafe_axis_root.glb`用于重置反例，不是推荐导入文件。

官方接口依据：[OCCT GLB输出接口](https://dev.opencascade.org/doc/refman/html/class_r_w_gltf___caf_writer.html)、[OCP项目](https://github.com/CadQuery/OCP)。原生CATIA候选参考前一阶段的[Unity格式表](https://docs.unity.com/en-us/asset-transformer-sdk/2025.7/manual/functions/import-export)及[CAD Exchanger转换说明](https://cadexchanger.com/catia-to-glb/)，本轮没有安装或实测这两个商业SDK。

## 后续验证

需要真实CATPart、带齐引用零件的CATProduct及CATIA版本。若允许中间格式，还需CATIA真实导出的STEP与已知尺寸，自建STEP通过不能替代该导出设置的验收。原生直接导入需要适配转换器/许可后再测。

当前不需Inspector调整，可用现有管理页手动导入两个最终GLB看外观。真实样例通过后，再接ModelImport/两个管理入口、来源记录和正式保存，补管理页全流程及碰撞编辑恢复验收；Windows按其专门记录另验部署与转换工具。
