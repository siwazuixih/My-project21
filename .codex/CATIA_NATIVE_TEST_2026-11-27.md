# 公开 CATIA 原生模型转换实测

日期：2026-11-27。按用户要求自行寻找真实CATIA模型并测试，不再用自行生成的STEP替代原生验证。

**结论：公开样例已取得并实际测试；本次使用的开源转换器cadmpeg 0.6.12未通过可用模型导入验收。** 主工程尚未增加CATIA支持。该结论限于本轮工具版本和样例，不能推断所有转换器或CATIA文件都不可用。

## 模型来源

| 样例 | 来源 | 本地原件 |
| --- | --- | --- |
| 8×6×0.5英寸板件 | 作者sheetd/BatchProcess，MIT许可 | tests/CadImportFixtures/native/SS_PL_8x6x0.5_B.CATPart |
| NIST FTC07复杂零件 | NIST公开模型，经cadmpeg固定版本语料镜像取得，公有领域声明 | tests/CadImportFixtures/native/nist_ftc_07_asme1_rd_ct5290_ra.CATPart |
| 同一FTC07设计STEP | 同一公开语料 | tests/CadImportFixtures/native/nist_ftc_07_asme1_ap242-e2.stp |

两份CATPart均确认具有 `V5_CFV2` 原生容器头，分别70,639和1,524,108字节；不是将GLB/STEP改后缀。板件下载内容额外核对Git blob哈希，工具记录NIST模型由CATIA V5R29 SP3 HF0保存。来源URL、SHA256和许可说明随测试文件保留。

来源：[BatchProcess作者样例](https://github.com/sheetd/BatchProcess/tree/master/SampleFiles/Models%20to%20Process)、[NIST模型目录](https://www.mbx-if.org/home/cax/resources/)、[固定版本语料及来源说明](https://github.com/cadmpeg/cadmpeg/tree/v0.6.12/corpus/nist-pmi)。

## 工具和执行范围

- [cadmpeg 0.6.12](https://github.com/cadmpeg/cadmpeg/releases/tag/v0.6.12)，发布构建9d7592c64b11。使用官方Linux发布包，按发布SHA256校验，不使用安装脚本或安装到系统。
- 发布包需要glibc2.35，宿主为2.31；从Ubuntu官方仓库下载libc6 2.35-0ubuntu3.18，按包索引SHA256校验，仅解压到 `/tmp/wulaoshi-catia-native-20261127/runtime`，通过该目录加载器运行，没有替换系统库。
- 对两份原生文件执行inspect和默认convert→STEP，保存JSON报告和完整日志；没有使用allow-errors、关闭校验或伪造实体。
- 用上一阶段隔离OCP7.7.0/Open CASCADE独立读取输出，核对实际面/实体，并对板件尝试GLB输出。最后在相同Unity2022.3.62f2c1/glTFast6.14.1临时工程复核。
- 全部模型处理在本机/tmp，未进入Play或启动设备。在线备用入口的客户端资源请求403，未完成在线转换，不列作另一转换器测试结果。

## 实际结果

| 检查 | 板件 | NIST FTC07 |
| --- | --- | --- |
| 原生容器识别 | 成功 | 成功，识别V5R29 |
| 转换程序退出码 | 0 | 0 |
| 输出STEP文件 | 有 | 有 |
| Open CASCADE读取后的实体数 | 0 | 0 |
| Open CASCADE读取后的面数 | 0，只有20条边 | 22 |
| 同设计公开STEP交叉核对 | 未用文件名猜测生成替代几何 | 1个实体、306个面 |
| 可用模型验收 | 未通过 | 未通过 |

板件报告明确包含 `topology.boundary-graph-not-emitted`：检测到面记录，但边界图没有输出。STEP只有GEOMETRIC_SET，不含ADVANCED_FACE或MANIFOLD_SOLID_BREP。Open CASCADE可以合法读取这组曲线，不能据此认为恢复了板件实体。

NIST输出含302条ADVANCED_FACE文本实体，但有缺失/不可写边界等报告，Open CASCADE实际仅恢复22个面，没有闭合实体；公开STEP可恢复306个面和1个实体。不能以文件中的实体行数代替读取结果，也不能把开放曲面计算出的“体积”当实体体积。

这不是我们增加了大量参数拦截：默认转换仍返回0，问题是输出不完整。后续接入只需按显示/碰撞实际需要检查网格和尺寸等必要数据，不应因未保留全部参数历史或PMI而全局禁止模型显示。

## 后续 STP 路线验证（2026-11-27）

后续已按用户授权把STP/STEP接入正式场景/接头管理入口，独立转换→GLB预览/保存，45项实际生产协程/页面保存检查通过，Linux资源复制后转换通过；见`CATIA_IMPORT_VALIDATION_2026-11-27.md`和`ExternalCode/CadImport/README.md`。不改变本报告的原生cadmpeg失败结论，也不表示已支持CATPart/CATProduct。

用户随后明确模型来源是CATIA，允许提供方导出STP。新一轮对公开对应STP完成实际GLB转换：306个面全部三角化、32215个三角形，同版本隔离Unity54项通过且正常退出0；输出/探针/结果见`tests/CadImportFixtures/step-glb-validation/README.md`。不是从本轮CATPart成功转换而来，也不是本机CATIA实际导出。另查CAD Exchanger官方示例，安装包与评估许可需先申请，本轮未取得/执行该SDK，不混同为模型转换失败；上文cadmpeg结论不变。

## Unity 实际复核

板件STEP经Open CASCADE导出264字节GLB，导出函数仍返回true，但GLB没有mesh。Unity诊断记录为：

- 原生CATPart直接交给现有glTFast：不接受。
- 转换GLB加载：true；实例化：true；场景数：1。
- 实际MeshFilter：0；网格顶点：0。
- 最终状态：`IMPORT_NOT_USABLE`。

该结果证明“文件存在、转换成功、Unity加载成功”仍可能没有可见模型。当前界面若仅接转换进程返回值，会出现导入成功但空白的条件。Unity已写出上述诊断JSON及日志，随后批处理未在120秒内退出，被外层timeout终止（124）；不把本轮记为正常进程退出或原生导入通过。0网格还由GLB结构和独立CAD读取交叉确认；退出等待原因未进一步定位，不宣称主工程存在同一问题。

## 证据和后续

临时目录 `/tmp/wulaoshi-catia-native-20261127` 保存downloads.json、runtime-source.json、native-cli-results.json、两份inspect/convert日志和报告、occt-shape-audit.json、native-glb-attempt.json、native-unity-result.json及native-unity.log。原件与来源已保存在工程tests/CadImportFixtures/native，便于换工具复测。

主工程运行代码、场景/Prefab/meta、设置和设备环境均未改，也没有提交或推送。本次只新增公开测试资料、报告并更新记忆。前一阶段87项STEP/110项Unity验证仍是中间链路结果，不能替代本轮原生兼容结论。

下一步暂不把cadmpeg此版本接入正式导入。应评估更完整的CATIA转换器/SDK，用这些现成样例复测可见网格、完整性、尺寸、朝向、保存重开，再增加两个管理入口。CATProduct和Windows执行亦未覆盖。本轮无需Inspector操作。
