"""Schuhfarben der Spielfigur: baut aus den Schuhen in HeroModels.bytes je ein Modell in Hellgruen (_g1) und Neongruen (_g2).

Schreibt nur ShoeModels.bytes (48 Modelle, Name = Quelle + Endung). Form, Drehpunkt und Alpha bleiben wie in der Quelle,
umgefaerbt wird allein das Obermaterial. Ringe, die in der Quelle auf links stehen, werden umgedreht. Nach Aenderungen an hero_player.py (foot, wshin, grime) neu ausfuehren.
Ohne Blender: python Blender/build_shoes.py
In Blender (auch --background --python): legt alles zusaetzlich in der Szene GoHome_Schuhe an und exportiert von dort.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
from split_boots import ANKLE, RESOURCES, read, shells, write

# Farben aus hero_player.py: PINK, PINKD (normaler Schuh), HID, HIDD (Winterstiefel), DIRT (Schmutz)
PINK, PINKD, HID, HIDD, DIRT = (222, 42, 138), (164, 24, 100), (138, 88, 52), (88, 52, 34), (104, 74, 46)
# Endung: Stoff, Schattierung, Leder, dunkles Leder (Kappe, Ferse, Rand), Schmutz
COLORS = {
    "_g1": {PINK: (150, 232, 95), PINKD: (102, 174, 62), HID: (150, 232, 95), HIDD: (80, 142, 50), DIRT: (94, 142, 56)},
    "_g2": {PINK: (70, 255, 20), PINKD: (34, 178, 10), HID: (70, 255, 20), HIDD: (22, 132, 12), DIRT: (38, 134, 16)},
}
SOURCES = [part % g + side for part in ("newfoot%d0", "newfoot%d1", "newshin%d1") for g in (0, 1) for side in ("", "L")]
SCENE = "GoHome_Schuhe"


def dirt(color, base):
    """Schmutzanteil 0 bis 1 eines getragenen Punktes und groesste Abweichung von der Mischung Grundfarbe zu Schmutz"""
    way = [d - b for d, b in zip(DIRT, base)]
    k = sum((c - b) * w for c, b, w in zip(color, base, way)) / sum(w * w for w in way)
    return k, max(abs(b + w * k - c) for c, b, w in zip(color, base, way))


def recolor(vertices, clean, tones):
    """clean = fabrikneue Fassung. Ihre Punkte stehen bis zum Fell in derselben Reihenfolge, sie nennt die Grundfarbe."""
    out, count = [], 0
    for i, vertex in enumerate(vertices):
        base = clean[i][3:6] if i < len(clean) else None
        if base in tones and vertex[6] == 255:
            k, off = dirt(vertex[3:6], base)
            assert off < 2.5 and -0.05 < k < 0.8, (i, vertex, base, k, off)
            k = max(0, k)
            vertex = vertex[:3] + tuple(round(a + (b - a) * k) for a, b in zip(tones[base], tones[DIRT])) + (255,)
            count += 1
        out.append(vertex)
    return out, count


def outward(vertices, triangles):
    """Dreht Teilkoerper um, deren Flaechen nach innen zeigen (Sohlenrand, Lederring), erkennbar am negativen Rauminhalt"""
    shell, faces, volume = shells(vertices, triangles), [], {}
    for i in range(0, len(triangles), 3):
        face = triangles[i : i + 3]
        root = shell[face[0]]
        a, b, c = ([p - o for p, o in zip(vertices[k], vertices[root][:3])] for k in face)
        part = a[0] * (b[1] * c[2] - b[2] * c[1]) + a[1] * (b[2] * c[0] - b[0] * c[2]) + a[2] * (b[0] * c[1] - b[1] * c[0])
        volume[root] = volume.get(root, 0) + part
        faces.append((root, face))
    turned = sum(v < -6e-6 for v in volume.values())
    return tuple(k for root, f in faces for k in (f if volume[root] >= -6e-6 else (f[0], f[2], f[1]))), turned


def originals():
    names = {prefix + source for prefix in ("", "n_") for source in SOURCES}
    return {m[0]: m for m in read(os.path.join(RESOURCES, "HeroModels.bytes")) if m[0] in names}


def build(hero):
    result = []
    for ending, tones in COLORS.items():
        for prefix in ("", "n_"):
            for source in SOURCES:
                _, vertices, triangles = hero[prefix + source]
                clean = hero["n_" + source][1]
                painted, count = recolor(vertices, clean, tones)
                assert count == sum(v[3:6] in tones for v in clean), source
                triangles, turned = outward(vertices, triangles)
                assert turned == (2 if "shin" in source else 1), (source, turned)
                result.append((prefix + source + ending, painted, triangles))
    return result


def check(models, hero):
    """Punktzahl, Lage, Alpha und Dreiecke (bis auf die Umlaufrichtung) muessen der Quelle gleichen"""
    corners = lambda t: [sorted(t[i : i + 3]) for i in range(0, len(t), 3)]
    assert len(models) == 48 == len({m[0] for m in models})
    for name, vertices, triangles in models:
        _, old, faces = hero[name[:-3]]
        assert len(name) <= 16 and corners(triangles) == corners(faces) and len(vertices) == len(old), name
        assert all(a[:3] == b[:3] and a[6] == b[6] for a, b in zip(vertices, old)), name


def place(name):
    """Platz und Drehung in der Uebersicht, von +y gesehen. Reihen: normal neu, normal getragen, Winter neu, Winter getragen.
    Spalten: Original, _g1, _g2, erst rechts schraeg von vorn, dann links von der Seite, danach dasselbe fuer die Frau"""
    color = {"_g1": 1, "_g2": 2}.get(name[-3:], 0)
    source = name[:-3] if color else name
    worn, source = not source.startswith("n_"), source.replace("n_", "")
    woman, winter, left = int(source[-2 - source.endswith("L")]), int(source.replace("L", "")[-1]), source.endswith("L")
    shaft = source.startswith("newshin")
    column = color + left * 3 + woman * 6
    return (-column * 0.42, 0, (0, -0.34, -1.0, -1.6)[winter * 2 + worn] + (0 if shaft else ANKLE)), (-1.5708 if left else 0.6)


def to_blender(models):
    """Legt die Modelle als Netze mit Farbattribut Col an. Unity (x, y, z) wird zu Blender (x, z, y).
    Der Achsentausch spiegelt, deshalb laufen die Dreiecke hier andersherum, from_blender dreht sie zurueck."""
    import bpy

    scene = bpy.data.scenes.get(SCENE) or bpy.data.scenes.new(SCENE)
    for obj in [o for o in scene.objects if o.type == "MESH"]:
        mesh = obj.data
        bpy.data.objects.remove(obj)
        if not mesh.users:
            bpy.data.meshes.remove(mesh)
    material = bpy.data.materials.get(SCENE) or bpy.data.materials.new(SCENE)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    if not nodes.get("Col"):
        node = nodes.new("ShaderNodeVertexColor")
        node.name = node.layer_name = "Col"
        shader = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
        shader.inputs["Roughness"].default_value = 0.8
        material.node_tree.links.new(node.outputs["Color"], shader.inputs["Base Color"])
    for name, vertices, triangles in models:
        mesh = bpy.data.meshes.new(name)
        faces = [(triangles[i], triangles[i + 2], triangles[i + 1]) for i in range(0, len(triangles), 3)]
        mesh.from_pydata([(v[0], v[2], v[1]) for v in vertices], [], faces)
        color = mesh.color_attributes.new(name="Col", type="BYTE_COLOR", domain="POINT")
        color.data.foreach_set("color_srgb", [c / 255 for v in vertices for c in v[3:7]])
        mesh.color_attributes.active_color = color
        mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
        mesh.materials.append(material)
        obj = bpy.data.objects.new(name, mesh)
        obj.location, obj.rotation_euler.z = place(name)
        scene.collection.objects.link(obj)
    return scene


def from_blender():
    """Liest die gruenen Modelle aus der Szene zurueck, Reihenfolge wie in build()"""
    import bpy

    scene, result = bpy.data.scenes[SCENE], []
    for ending in COLORS:
        for prefix in ("", "n_"):
            for source in SOURCES:
                mesh = scene.objects[prefix + source + ending].data
                colors = mesh.color_attributes["Col"].data
                vertices = [
                    (v.co.x, v.co.z, v.co.y) + tuple(round(c * 255) for c in colors[i].color_srgb)
                    for i, v in enumerate(mesh.vertices)
                ]
                triangles = tuple(p.vertices[i] for p in mesh.polygons for i in (0, 2, 1))
                result.append((prefix + source + ending, vertices, triangles))
    return result


def main():
    hero = originals()
    models = build(hero)
    try:
        import bpy  # noqa: F401
    except ImportError:
        pass
    else:
        to_blender(list(hero.values()) + models)
        models = from_blender()
    check(models, hero)
    write(os.path.join(RESOURCES, "ShoeModels.bytes"), models)
    print(len(models), "Modelle in ShoeModels.bytes")


if __name__ == "__main__":
    main()
