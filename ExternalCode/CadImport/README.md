# STP/STEP 模型导入

场景模型和接头模型均可直接选择`.stp`或`.step`（含大写后缀）。后台使用独立Open CASCADE进程转成GLB，现有预览、保存、碰撞及运行时加载继续使用GLB。原GLB入口不依赖本目录的Python组件。

保存后，GLB复制到应用目录`Files/<模型ID>/`，XML中记录相对GLB路径，原始STP文件名记入既有`Glb.FileName`。重新打开已保存的模型无需重新转换或保留源STP；本功能不复制源STP归档，也不保存CAD参数历史/PMI编辑能力。原生CATPart/CATProduct仍需提供方先导出STP。

## 当前机器

2026-11-27已在Linux/Python3.8下准备`.runtime/linux-x86_64/packages`，使用SHA已核对的官方cadquery-ocp7.7.0 wheel离线安装。运行依赖实际放在本目录，不引用`/tmp`。`.runtime`不提交Git，不改系统或拧紧/视觉Python环境。

## Windows x64 打包

首次在构建机器上准备 Windows 转换包，从工程根目录执行一次（Windows 可用 `py -3` 替代 `python3`）：

```bash
python3 ExternalCode/CadImport/setup_runtime.py --bundle-windows
```

脚本校验官方 Windows x64 嵌入版 Python 3.11.9 和 OCP 7.7.0 安装包的 SHA-256，再准备 `.runtime/windows-x86_64/bundle`。已有这两个官方压缩包时，可加 `--archive-dir 目录` 离线准备。该目录是本地生成的构建依赖，不进入 Git。若需重新准备，先移出旧的 `bundle` 目录。

Unity 的 Windows x64 构建把脚本和完整转换包复制到 exe 同级的 `ExternalCode/CadImport`。缺少转换包会提示在构建机准备后重试。把整个输出目录移到目标机后，STP 导入便可使用包内 Python，运行时无需安装 Python 或联网。请保留 `.runtime` 子目录。

## Linux 或现有的手动运行环境

使用 64 位 Python 3.8～3.11，在工程根目录或完整软件运行目录执行一次：

```bash
python3 ExternalCode/CadImport/setup_runtime.py
```

安装器固定使用已验证的`cadquery-ocp==7.7.0`，只安装到本目录的`.runtime/<平台>/packages`。有官方对应Python/系统版本的wheel时可传`--wheel 文件路径`离线安装。Linux wheel要求glibc2.31及以上；切换Python版本或平台时应在目标环境重新运行安装器。

可用 `CAD_IMPORT_PYTHON` 指定匹配的 Python 解释器完整路径，仅影响 CAD 进程。未显式指定时，Windows 优先使用随包的 Python。手动运行环境仍可通过安装器记录的路径启动。路径失效时，Linux 回退 `python3`，Windows 回退 `python`。

Unity不会自动联网安装依赖，也不会在启动或导入GLB时检查CAD组件。缺少Python/组件只使当前STP导入失败；当前旧预览仍可使用。重新选择文件、关闭编辑页或销毁宿主会取消该次转换，不停止设备进程。

## 单位、方向与验收

- STEP声明的单位（包括英寸）先统一为毫米，再输出为米。
- 采用CAD Z-up→glTF Y-up的显示约定，随后由glTFast转换Unity手性；不是自动判断作者的设计方向。外层根保持零旋转，防止现有预览重置清除坐标修正。
- 保留XCAF可读取的名称、颜色和装配变换；节点、材质及复杂装配应使用对方实际模型验收。纯线框/无可显示曲面的模型会报错；缺少参数历史/PMI不会阻止普通三维显示，个别曲面不能网格化时记录警告。
- 网格精度为0.05mm线性偏差、0.20弧度角偏差。重复实例是否共享mesh取决于导出器；大装配性能尚待实测。

测试资料与源模型在`tests/CadImportFixtures`。`CadModelImportValidation.cs`只在隔离Unity项目驱动生产协程和保存方法；不应放入正式运行场景。真实NIST样例的306个面、32215个三角形已验证，老师实际文件、完整GUI操作及Windows环境仍需检查。

依赖来源和接口请见 [Python 官方嵌入版](https://www.python.org/downloads/release/python-3119/)、[官方固定版本 wheel](https://pypi.org/project/cadquery-ocp/7.7.0/)、[OCP 源码](https://github.com/CadQuery/OCP) 和 [OCCT GLB 接口](https://dev.opencascade.org/doc/refman/html/class_r_w_gltf___caf_writer.html)。随包保留第三方元数据和许可文件。
