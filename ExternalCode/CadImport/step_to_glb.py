"""STEP -> GLB worker. Invoked on demand by Unity; never starts device services."""
import argparse
import json
import math
import platform
import shutil
import struct
import sys
from pathlib import Path


def runtime_platform():
    system = "windows" if sys.platform == "win32" else "linux"
    machine = platform.machine().lower().replace("amd64", "x86_64")
    return system + "-" + machine


def normalize_glb(path):
    """Keep a zero-rotation root above the CAD Z-up -> glTF Y-up correction.

    The application's preview resets its model root transform. Binary buffers
    are streamed unchanged so a large STEP does not require a second mesh copy.
    """
    with path.open("rb") as source:
        magic, version, total = struct.unpack("<III", source.read(12))
        size, kind = struct.unpack("<II", source.read(8))
        if magic != 0x46546C67 or version != 2 or kind != 0x4E4F534A:
            raise RuntimeError("转换结果不是有效的 GLB 文件")
        model = json.loads(source.read(size))
        triangle_count = 0
        for mesh in model.get("meshes", []):
            for primitive in mesh.get("primitives", []):
                position = primitive.get("attributes", {}).get("POSITION")
                if position is None or model["accessors"][position]["count"] == 0:
                    continue
                indices = primitive.get("indices", position)
                if primitive.get("mode", 4) == 4:
                    triangle_count += model["accessors"][indices]["count"] // 3
        if triangle_count == 0 or not model.get("scenes"):
            raise RuntimeError("模型没有可显示的三角网格，请确认导出的是三维零件或装配")
        nodes = model.setdefault("nodes", [])
        for scene in model["scenes"]:
            correction = len(nodes)
            nodes.append({"name": "CAD_Z_UP_to_Y_UP", "children": scene.get("nodes", []),
                          "rotation": [-math.sqrt(0.5), 0, 0, math.sqrt(0.5)]})
            outer = len(nodes)
            nodes.append({"name": "CadImportRoot", "children": [correction]})
            scene["nodes"] = [outer]
        payload = json.dumps(model, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
        payload += b" " * (-len(payload) % 4)
        remaining = total - source.tell()
        rewritten = path.with_suffix(".normalizing")
        try:
            with rewritten.open("wb") as output:
                output.write(struct.pack("<III", magic, version, 20 + len(payload) + remaining))
                output.write(struct.pack("<II", len(payload), kind))
                output.write(payload)
                shutil.copyfileobj(source, output)
        except BaseException:
            rewritten.unlink(missing_ok=True)
            raise
    rewritten.replace(path)
    return triangle_count


def convert(source, output):
    runtime = Path(__file__).resolve().parent / ".runtime" / runtime_platform()
    packages = runtime / "packages"
    # The embedded interpreter already finds its matching packages via ._pth.
    using_bundle = Path(sys.executable).resolve().parent == runtime / "bundle"
    if not using_bundle and packages.is_dir():
        sys.path.insert(0, str(packages))
    try:
        from OCP.BRep import BRep_Tool
        from OCP.BRepMesh import BRepMesh_IncrementalMesh
        from OCP.IFSelect import IFSelect_RetDone
        from OCP.Interface import Interface_Static
        from OCP.Message import Message_ProgressRange
        from OCP.RWGltf import RWGltf_CafWriter
        from OCP.STEPCAFControl import STEPCAFControl_Reader
        from OCP.TCollection import TCollection_ExtendedString, TCollection_AsciiString
        from OCP.TColStd import TColStd_IndexedDataMapOfStringString
        from OCP.TDF import TDF_LabelSequence
        from OCP.TDocStd import TDocStd_Document
        from OCP.TopAbs import TopAbs_FACE
        from OCP.TopExp import TopExp_Explorer
        from OCP.TopLoc import TopLoc_Location
        from OCP.TopoDS import TopoDS
        from OCP.XCAFApp import XCAFApp_Application
        from OCP.XCAFDoc import XCAFDoc_DocumentTool
    except ImportError as error:
        raise RuntimeError("STP 转换组件未准备好，请运行 ExternalCode/CadImport/setup_runtime.py。" + str(error)) from error

    doc = TDocStd_Document(TCollection_ExtendedString("MDTV-XCAF"))
    XCAFApp_Application.GetApplication_s().NewDocument(TCollection_ExtendedString("MDTV-XCAF"), doc)
    reader = STEPCAFControl_Reader()
    reader.SetNameMode(True)
    reader.SetColorMode(True)
    # Import source units (including inches) into millimetres; GLB uses metres.
    Interface_Static.SetCVal_s("xstep.cascade.unit", "MM")
    XCAFDoc_DocumentTool.SetLengthUnit_s(doc, 0.001)
    if reader.ReadFile(str(source)) != IFSelect_RetDone or not reader.Transfer(doc):
        raise RuntimeError("无法读取 STEP 文件，请确认它是完整的三维 STP/STEP 模型")
    shapes = XCAFDoc_DocumentTool.ShapeTool_s(doc.Main())
    roots = TDF_LabelSequence()
    shapes.GetFreeShapes(roots)
    faces = meshed = 0
    for index in range(1, roots.Length() + 1):
        shape = shapes.GetShape_s(roots.Value(index))
        if shape.IsNull():
            continue
        BRepMesh_IncrementalMesh(shape, 0.05, False, 0.20, True)
        explorer = TopExp_Explorer(shape, TopAbs_FACE)
        while explorer.More():
            faces += 1
            triangulation = BRep_Tool.Triangulation_s(TopoDS.Face_s(explorer.Current()), TopLoc_Location())
            if triangulation is not None and triangulation.NbTriangles() > 0:
                meshed += 1
            explorer.Next()
    # Wire-only/empty CAD cannot be shown. Missing PMI/history is irrelevant to
    # mesh display; individual unmeshed surfaces are reported as a warning.
    if meshed == 0:
        raise RuntimeError("STEP 中没有可显示的曲面，请导出三维实体或曲面模型")
    output.parent.mkdir(parents=True, exist_ok=True)
    writer = RWGltf_CafWriter(TCollection_AsciiString(str(output)), True)
    if not writer.Perform(doc, TColStd_IndexedDataMapOfStringString(), Message_ProgressRange()):
        raise RuntimeError("STEP 网格输出失败")
    triangles = normalize_glb(output)
    if meshed < faces:
        print("警告：有 %d/%d 个曲面未生成网格，请检查模型完整性。" % (faces - meshed, faces), file=sys.stderr)
    print(json.dumps({"output": str(output), "faces": faces, "meshed_faces": meshed,
                      "triangles": triangles}, ensure_ascii=False))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    try:
        convert(args.source.resolve(), args.output.resolve())
    except Exception as error:
        print("STP转换失败：" + str(error), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
