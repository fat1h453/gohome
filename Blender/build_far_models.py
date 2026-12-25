"""Erzeugt vereinfachte Fernmodelle fuer Pflanzen und andere haeufige Objekte (FarModels.bytes).

blender --background --factory-startup --python-exit-code 3 --python Blender/build_far_models.py

Liest Lumen.bytes und die neueren Modelldateien, reduziert die Dreiecke und speichert jedes Modell unter dem Namen
mit angehaengtem "~". Rendering/Fernlicht.Batches.cs zeichnet es in der Ferne und im Schattenbild.
Nach Aenderungen an einem der Modelle neu ausfuehren.
"""
import os
import struct
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
import lumen  # noqa: E402

RESOURCES = os.path.join(HERE, "..", "Unity", "Assets", "Resources")

# Modell -> Anteil der Dreiecke, der uebrig bleibt
KEEP = {
    "canopy0": 0.16, "canopy1": 0.18, "canopy2": 0.16, "palm": 0.24, "plantain": 0.08,
    "pine": 0.14, "fern0": 0.35, "fern1": 0.35, "fern2": 0.35, "bloom": 0.25, "lily": 0.5,
    "cactus": 0.3, "spire": 0.45, "honeycomb": 0.2, "lamp": 0.4, "ice": 0.5,
}


def read(path):
    data = open(path, "rb").read()
    count, = struct.unpack_from("<i", data, 0)
    offset, result = 4, {}
    for _ in range(count):
        name = data[offset:offset + 16].rstrip(b"\0").decode("ascii")
        n, m = struct.unpack_from("<ii", data, offset + 16)
        offset += 24
        points = [struct.unpack_from("<3f4B", data, offset + 16 * i) for i in range(n)]
        offset += 16 * n
        result[name] = (points, struct.unpack_from("<%di" % m, data, offset))
        offset += 4 * m
    return result


def simplify(name, points, indices, keep):
    # Punkte zusammenlegen, sonst reisst das Modell an jeder Flaechenkante auf
    lookup, unique, remap = {}, [], []
    for p in points:
        key = (round(p[0], 4), round(p[1], 4), round(p[2], 4), p[3], p[4], p[5], p[6])
        if key not in lookup:
            lookup[key] = len(unique)
            unique.append(p)
        remap.append(lookup[key])
    faces, seen = [], set()
    for i in range(0, len(indices), 3):
        f = tuple(remap[k] for k in indices[i:i + 3])
        if len(set(f)) == 3 and frozenset(f) not in seen:
            seen.add(frozenset(f))
            faces.append(f)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([(p[0], p[2], p[1]) for p in unique], [], faces)
    pigment = mesh.color_attributes.new("Pigment", "FLOAT_COLOR", "POINT")
    for i, p in enumerate(unique):
        pigment.data[i].color = [c / 255 for c in p[3:7]]
    obj = bpy.data.objects.new(name + "~", mesh)
    bpy.context.scene.collection.objects.link(obj)
    modifier = obj.modifiers.new("Fern", "DECIMATE")
    modifier.ratio = keep
    modifier.use_collapse_triangulate = True
    return obj


models = read(os.path.join(RESOURCES, "Lumen.bytes"))
for file in ("PropModels.bytes", "PlantModels.bytes", "StructureModels.bytes"):
    if os.path.exists(os.path.join(RESOURCES, file)):
        models.update(read(os.path.join(RESOURCES, file)))
objects = [simplify(name, *models[name], keep) for name, keep in KEEP.items()]
lumen.save(os.path.join(RESOURCES, "FarModels.bytes"), objects)
for name in KEEP:
    print("%-10s vorher %6d Dreiecke" % (name, len(models[name][1]) // 3))
