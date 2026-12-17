"""Isolated real STEP -> GLB probe using cadquery-ocp 7.7.0; no CATIA parser."""
import hashlib
import json
import math
import struct
import sys
import time
from pathlib import Path

import numpy as np
from OCP.Bnd import Bnd_Box
from OCP.BRep import BRep_Tool
from OCP.BRepBndLib import BRepBndLib
from OCP.BRepCheck import BRepCheck_Analyzer
from OCP.BRepMesh import BRepMesh_IncrementalMesh
from OCP.IFSelect import IFSelect_RetDone
from OCP.Message import Message_ProgressRange
from OCP.RWGltf import RWGltf_CafWriter
from OCP.STEPCAFControl import STEPCAFControl_Reader
from OCP.TCollection import TCollection_ExtendedString, TCollection_AsciiString
from OCP.TColStd import TColStd_IndexedDataMapOfStringString
from OCP.TDF import TDF_LabelSequence
from OCP.TDocStd import TDocStd_Document
from OCP.TopAbs import TopAbs_FACE, TopAbs_SOLID
from OCP.TopExp import TopExp_Explorer
from OCP.TopLoc import TopLoc_Location
from OCP.TopoDS import TopoDS
from OCP.XCAFApp import XCAFApp_Application
from OCP.XCAFDoc import XCAFDoc_DocumentTool


def require(value, message):
    if not value:
        raise RuntimeError(message)


def matrix(node):
    if "matrix" in node:
        return np.array(node["matrix"]).reshape(4, 4, order="F")
    transform = np.eye(4)
    transform[:3, 3] = node.get("translation", [0, 0, 0])
    x, y, z, w = node.get("rotation", [0, 0, 0, 1])
    rotation = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)],
                         [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],
                         [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
    transform[:3, :3] = rotation @ np.diag(node.get("scale", [1, 1, 1]))
    return transform


def main(source, target):
    started = time.monotonic()
    target.parent.mkdir(parents=True, exist_ok=True)
    doc = TDocStd_Document(TCollection_ExtendedString("MDTV-XCAF"))
    app = XCAFApp_Application.GetApplication_s()
    app.NewDocument(TCollection_ExtendedString("MDTV-XCAF"), doc)
    # OCCT converts the STEP's declared source units (inches in this specimen)
    # to millimetres when transferring. The document-to-GLB scale is then 0.001.
    XCAFDoc_DocumentTool.SetLengthUnit_s(doc, 0.001)
    reader = STEPCAFControl_Reader()
    reader.SetColorMode(True)
    reader.SetNameMode(True)
    require(reader.ReadFile(str(source)) == IFSelect_RetDone, "STEP read failed")
    require(reader.Transfer(doc), "STEP document transfer failed")
    shapes = XCAFDoc_DocumentTool.ShapeTool_s(doc.Main())
    roots = TDF_LabelSequence()
    shapes.GetFreeShapes(roots)
    require(roots.Length() > 0, "STEP has no free shapes")
    bounds = Bnd_Box()
    faces = solids = mesh_faces = triangles = 0
    for i in range(1, roots.Length() + 1):
        shape = shapes.GetShape_s(roots.Value(i))
        require(not shape.IsNull(), "Null shape")
        require(BRepCheck_Analyzer(shape).IsValid(), "Invalid specimen shape")
        explorer = TopExp_Explorer(shape, TopAbs_SOLID)
        while explorer.More():
            solids += 1
            explorer.Next()
        mesher = BRepMesh_IncrementalMesh(shape, 0.05, False, 0.20, True)
        require(mesher.IsDone(), "Meshing did not complete")
        explorer = TopExp_Explorer(shape, TopAbs_FACE)
        while explorer.More():
            faces += 1
            face = TopoDS.Face_s(explorer.Current())
            # The specimen contains annotation/curve-only children outside the
            # body. Compare rendered face bounds, not text/PMI wire extents.
            BRepBndLib.AddOptimal_s(face, bounds, False, False)
            triangulation = BRep_Tool.Triangulation_s(face, TopLoc_Location())
            if triangulation is not None and triangulation.NbTriangles() > 0:
                mesh_faces += 1
                triangles += triangulation.NbTriangles()
            explorer.Next()
    require(faces > 0 and mesh_faces == faces, "Some CAD faces lack a triangle mesh")
    require(not bounds.IsVoid() and not bounds.IsOpen(), "Unbounded shape")
    writer = RWGltf_CafWriter(TCollection_AsciiString(str(target)), True)
    require(writer.Perform(doc, TColStd_IndexedDataMapOfStringString(), Message_ProgressRange()), "GLB export failed")
    data = target.read_bytes()
    magic, version, total = struct.unpack_from("<III", data)
    require(magic == 0x46546C67 and version == 2 and total == len(data), "Invalid GLB header")
    json_length, json_type = struct.unpack_from("<II", data, 12)
    require(json_type == 0x4E4F534A, "Missing GLB JSON")
    model = json.loads(data[20:20 + json_length])
    bin_offset = 20 + json_length
    bin_length, bin_type = struct.unpack_from("<II", data, bin_offset)
    require(bin_type == 0x004E4942, "Missing embedded GLB binary")
    binary = data[bin_offset + 8:bin_offset + 8 + bin_length]
    # Explicit display policy: CAD Z-up -> glTF Y-up. This is not inference of
    # the author's intended orientation. The identity outer root survives the
    # application's existing ModelMouseInteraction.ResetModelTransform().
    for scene in model["scenes"]:
        inner = len(model["nodes"])
        model["nodes"].append({"name": "CAD_Z_UP_to_Y_UP", "children": scene["nodes"],
                               "rotation": [-math.sqrt(0.5), 0, 0, math.sqrt(0.5)]})
        outer = len(model["nodes"])
        model["nodes"].append({"name": "CadImportRoot", "children": [inner]})
        scene["nodes"] = [outer]
    encoded = json.dumps(model, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    encoded += b" " * (-len(encoded) % 4)
    binary += b"\0" * (-len(binary) % 4)
    target.write_bytes(struct.pack("<III", magic, version, 28 + len(encoded) + len(binary))
                       + struct.pack("<II", len(encoded), json_type) + encoded
                       + struct.pack("<II", len(binary), bin_type) + binary)

    def accessor(index):
        acc = model["accessors"][index]
        view = model["bufferViews"][acc["bufferView"]]
        dtype = np.dtype({5126: "<f4", 5125: "<u4", 5123: "<u2", 5121: "u1"}[acc["componentType"]])
        width = {"VEC3": 3, "VEC2": 2, "VEC4": 4, "SCALAR": 1}[acc["type"]]
        return np.ndarray((acc["count"], width), dtype=dtype, buffer=binary,
                          offset=view.get("byteOffset", 0) + acc.get("byteOffset", 0),
                          strides=(view.get("byteStride", dtype.itemsize * width), dtype.itemsize)).copy()

    # Compute glTF scene bounds including instance transforms, not accessor
    # bounds alone.
    vertices, emitted_triangles = [], 0

    def visit(index, parent):
        nonlocal emitted_triangles
        node = model["nodes"][index]
        world = parent @ matrix(node)
        if "mesh" in node:
            for primitive in model["meshes"][node["mesh"]]["primitives"]:
                require(primitive.get("mode", 4) == 4, "Expected triangle primitives")
                points = accessor(primitive["attributes"]["POSITION"])
                require(len(points) > 0 and np.isfinite(points).all(), "Invalid or empty mesh")
                indices = accessor(primitive["indices"]).ravel() if "indices" in primitive else np.arange(len(points))
                require(len(indices) > 0 and len(indices) % 3 == 0 and indices.max() < len(points), "Invalid triangles")
                emitted_triangles += len(indices) // 3
                vertices.append((world @ np.c_[points, np.ones(len(points))].T).T[:, :3])
        for child in node.get("children", []):
            visit(child, world)

    for index in model["scenes"][model.get("scene", 0)]["nodes"]:
        visit(index, np.eye(4))
    require(vertices, "Empty GLB")
    require(emitted_triangles == triangles, "GLB dropped triangles")
    points = np.vstack(vertices)
    cad = np.array(bounds.Get()).reshape(2, 3)
    expected_min = np.array([cad[0, 0], cad[0, 2], -cad[1, 1]]) / 1000
    expected_max = np.array([cad[1, 0], cad[1, 2], -cad[0, 1]]) / 1000
    max_bounds_error_m = float(np.max(np.abs(np.r_[points.min(0)-expected_min, points.max(0)-expected_max])))
    require(max_bounds_error_m < 0.0002, "Mesh dimensions differ from CAD geometry: " + json.dumps(
        {"cad_bounds_mm": cad.tolist(), "glb_min_m": points.min(0).tolist(),
         "glb_max_m": points.max(0).tolist(), "expected_min_m": expected_min.tolist(),
         "expected_max_m": expected_max.tolist(), "max_error_mm": max_bounds_error_m * 1000}))
    result = {"status": "PASS", "scope": "Published NIST FTC07 STEP specimen, NOT a native CATIA conversion",
              "source": str(source), "source_sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
              "output": str(target), "output_sha256": hashlib.sha256(target.read_bytes()).hexdigest(),
              "output_bytes": target.stat().st_size, "seconds": round(time.monotonic()-started, 3),
              "cad_solids": solids, "cad_faces": faces, "meshed_faces": mesh_faces,
              "triangles": triangles, "glb_triangles": emitted_triangles,
              "meshes": len(model["meshes"]), "materials": len(model.get("materials", [])),
              "cad_bounds_mm": cad.ravel().tolist(), "glb_min_m": points.min(0).tolist(),
              "glb_max_m": points.max(0).tolist(), "glb_size_m": (points.max(0)-points.min(0)).tolist(),
              "bounds_error_mm": max_bounds_error_m * 1000,
              "axis_policy": "explicit CAD Z-up -> glTF Y-up; Unity glTFast subsequently reflects X"}
    target.with_suffix(".json").write_text(json.dumps(result, indent=2))
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main(Path(sys.argv[1]).resolve(), Path(sys.argv[2]).resolve())
