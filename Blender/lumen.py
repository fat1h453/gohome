"""Schreibt Blender-Objekte als Modelldatei fuer das Spiel (Unity/Assets/Resources/*Models.bytes).

Verwendung in einem Bauskript:
    import sys, os; sys.path.append(os.path.dirname(os.path.abspath(__file__)))
    import lumen
    lumen.save(pfad, [objekt, ...])

Objektname = Modellname im Spiel (ASCII, hoechstens 16 Zeichen). Objektursprung = Drehpunkt im Spiel.
Exportiert werden lokale Koordinaten, Modifier werden angewendet. Achsen: Blender (x, y, z) wird im Spiel
(x, z, y), also Blender +y = vorne, +z = oben, 1 Einheit = 1 Meter.
Farbe: Punktattribut "Pigment" mit fertigen Anzeigefarben (sRGB, keine Umrechnung). Alpha 1 = normal,
41/255 = Hautton, 82/255 = Haarfarbe. Der Shader zeichnet jedes Dreieck flach schattiert.
"""
import struct
from pathlib import Path

import bpy


def pack(obj):
    name = obj.name.encode("ascii")
    if len(name) > 16:
        raise RuntimeError("Name laenger als 16 Zeichen: " + obj.name)
    evaluated = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    mesh = evaluated.to_mesh()
    mesh.calc_loop_triangles()
    pigment = mesh.color_attributes.get("Pigment")
    if pigment is None or pigment.domain != "POINT":
        raise RuntimeError("Punktattribut Pigment fehlt: " + obj.name)
    triangles = [i for t in mesh.loop_triangles for i in t.vertices]
    if not triangles:
        raise RuntimeError("Keine Dreiecke: " + obj.name)
    out = bytearray(name.ljust(16, b"\0"))
    out += struct.pack("<ii", len(mesh.vertices), len(triangles))
    for vertex, color in zip(mesh.vertices, pigment.data):
        x, y, z = vertex.co
        rgba = (max(0, min(255, round(c * 255))) for c in color.color)
        out += struct.pack("<3f4B", x, z, y, *rgba)
    out += struct.pack("<%di" % len(triangles), *triangles)
    print("%-16s %6d Punkte %6d Dreiecke" % (obj.name, len(mesh.vertices), len(triangles) // 3))
    evaluated.to_mesh_clear()
    return bytes(out)


def save(path, objects):
    names = [o.name for o in objects]
    if len(set(names)) != len(names):
        raise RuntimeError("Doppelte Modellnamen")
    chunks = [pack(o) for o in objects]
    Path(path).write_bytes(struct.pack("<i", len(chunks)) + b"".join(chunks))
    print("geschrieben:", path, len(chunks), "Modelle")
