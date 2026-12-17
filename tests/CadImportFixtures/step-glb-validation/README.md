# 真实 STP → GLB 验证结果（2026-11-27）

后续：STP/STEP已接入正式ModelImport及场景/接头页面，独立组件在`ExternalCode/CadImport`；生产协程/页面保存集成检查最终45项通过，结果在上级`integration-result.json`。本文以下保留本目录早期独立探针结果，不再表示正式入口未改造。原生CATPart/CATProduct仍未接入，Windows对应依赖及目标机运行另验。

用户需求是使用对方提供的CATIA来源模型，允许对方从CATIA导出STP。本目录验证已有真实公开STP能否转换并进入现有Unity链路，不是CATIA原生解析器，也没有修改正式导入按钮。

## 输入与结果

- 输入：`../native/nist_ftc_07_asme1_ap242-e2.stp`，同一NIST FTC07设计另有CATPart原件。来源、许可与原件SHA见相邻`native/README.md`和`sources.json`。这是公开发布的STEP，不是本机运行CATIA导出的文件，也不是老师尚未提供的实际模型。
- 输入SHA256：`aa8115c12e12a99cc439477cbfd222916f9ec629fbb3c9002b18e0c264c9a892`。
- 输出：`nist_ftc07.glb`，906232字节，SHA256 `eabe0ca6e82cefb35b45c1502f82ac06ef4d974905e16e86fc351070f76c4758`。
- OCP7.7.0读到1个实体、306个面；306个面全部三角化，输出32215个三角形、2个mesh、2个材质。STEP声明英寸，读取转毫米、GLB转米；明确采用CAD Z-up→glTF Y-up的显示策略，不自动猜作者方向。
- 对比曲面几何与输出网格边界，最大误差约0.0000046mm。边界范围含所有可三角化面，不将其当单独实体的工程尺寸；样例也有PMI/曲线内容。最初把曲线/标注包围盒与网格比较造成误报，已改为比较实际面的几何边界，没有放宽尺寸阈值。GLB导出提示跳过无三角化数据的COMPOUND节点，不代表丢失实体面；PMI/参数历史不属于本次显示验收。
- Unity2022.3.62f2c1、glTFast6.14.1隔离工程54项通过，正常退出0，无C#编译错误：实际加载/实例化、23906顶点/32215三角形、材质/Renderer、生产预览重置后尺寸、MeshCollider、Files复制及XML相对路径保存重开、子节点路径稳定、中文空格路径。非Play、nographics；未截图或完整管理页面/生产碰撞编辑流程验收，未操作设备。

`nist_ftc07.json`、`unity-result.json`为原始诊断结果副本，路径保留执行时的隔离位置。主工程FileManager、PathTool、GlbModel、ModelMouseInteraction与隔离副本SHA一致。

## 手动查看

在现有模型管理的GLB导入入口选择本目录的`nist_ftc07.glb`，检查外观、旋转缩放，再保存重开。无需新增Inspector绑定。当前正式入口仍只接受既有格式，本轮没有使其直接读取`.stp`。

## 复现与边界

`probe_real_step.py`是本轮转换探针，需隔离环境的cadquery-ocp7.7.0与numpy。本机只使用此前下载到`/tmp`的依赖，没有更改系统Python或电批环境：

```bash
PYTHONPATH=/tmp/wulaoshi-catia-validation-20261127/python python3 \
  tests/CadImportFixtures/step-glb-validation/probe_real_step.py \
  tests/CadImportFixtures/native/nist_ftc_07_asme1_ap242-e2.stp \
  /tmp/wulaoshi-real-step-20261127/reproduced.glb
```

`RealStepValidation.cs`仅作为隔离工程验证源码留档，不要复制进正式Assets作为运行功能。完整临时工程、原始日志及XML在`/tmp/wulaoshi-real-step-20261127`和`/tmp/wulaoshi-catia-validation-20261127/unity`。

原生CATIA→GLB候选CAD Exchanger本轮仅核对取得条件：官方示例要求先获取评估许可和包地址，本机未取得，未完成该SDK转换，不记模型转换失败或成功。前次cadmpeg0.6.12两个CATPart失败的记录仍有效。依据：[官方SDK示例获取说明](https://github.com/cadexchanger/cadexchanger-sdk-python-examples#running)。

当前结论是该真实公开STP到现有Unity辅助链路可用。老师实际STP、完整装配、颜色/节点语义和Windows目标环境仍应另验；接入时按需转换，不因CAD依赖缺失阻断原GLB。
