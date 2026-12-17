# 公开 CATIA 原生导入测试样例

用于验证原生CAD转换器，不是运行时资源。来源URL、大小、SHA256见 `sources.json`；2026-11-27原生实测结果见 `.codex/CATIA_NATIVE_TEST_2026-11-27.md`。后续已接入STP/STEP导入，当前可在场景/接头管理入口选择本目录的公开STP测试；CATPart/CATProduct尚未接入。组件说明见 `ExternalCode/CadImport/README.md`，45项集成结果见上级`integration-result.json`。

## BatchProcess 板件

- `SS_PL_8x6x0.5_B.CATPart`：从作者 [sheetd/BatchProcess](https://github.com/sheetd/BatchProcess/tree/master/SampleFiles/Models%20to%20Process) 原样下载，70,639字节，CATIA V5原生文件。
- 文件名对应8×6×0.5英寸板件，换算名义尺寸203.2×152.4×12.7mm；本次转换未恢复可显示的实体，不能把名义值当作转换测量结果。
- 仓库MIT许可保存在 `BatchProcess-LICENSE.txt`，保留作者声明。

## NIST FTC 07

- `nist_ftc_07_asme1_rd_ct5290_ra.CATPart`：CATIA V5-6R2019原生零件，包含复杂曲面。
- `nist_ftc_07_asme1_ap242-e2.stp`：同一NIST FTC07设计公开的STEP文件，用于交叉核对。NIST不保证这些文件无误，不应视作全部几何问题的最终裁决依据。
- 作者：National Institute of Standards and Technology。数据来自 [NIST模型发布目录](https://www.mbx-if.org/home/cax/resources/)，本地文件通过 [cadmpeg v0.6.12公开语料](https://github.com/cadmpeg/cadmpeg/tree/v0.6.12/corpus/nist-pmi) 取得，来源说明见其README。
- NIST测试系统由美国联邦政府雇员履职开发，原发布声明按17 USC105属于公有领域；其使用不表示NIST推荐或背书。NIST不承担相关使用责任，不对质量、可靠性等作保证。参见 [NIST声明](https://www.nist.gov/disclaimer) 与 [开放许可说明](https://www.nist.gov/open/license)。不使用NIST标识。

保留原始文件名与字节。更换转换器后，应重新检查可显示网格、单位、朝向、完整面/实体和保存重开；转换程序退出0或STEP读取成功不足以作为导入验收。
