import bpy
import math
from pathlib import Path


BLEND_PATH = Path(__file__).with_name("Fernlicht.blend")
SOURCE_ROWS = {
    "Female_Standard": (0, -5.0, "body0", "head0", "harness0"),
    "Female_Winter": (1, -3.0, "body1", "head1", "harness1"),
}


def recolored_mesh(source, name, part):
    mesh = source.copy()
    mesh.name = name + "_Mesh"
    for vertex in mesh.vertices:
        z = vertex.co.z
        if part.startswith("body"):
            if z > .32:  # shoulders and chest
                width = 1.075
            elif z > .12:  # waist
                width = .91
            else:  # hips
                width = 1.13
            vertex.co.x *= width
            vertex.co.y *= 1.035 if z > .32 else (1.0 if z > .12 else 1.08)
        elif part.startswith("thigh"):
            vertex.co.x *= 1.10
        elif part.startswith("upper") or part.startswith("fore"):
            vertex.co.x *= .97
    mesh.update()
    return mesh


def ellipse(verts, faces, center, radii, segments=24, rings=12):
    rows = []
    for ri in range(rings + 1):
        phi = -math.pi / 2 + math.pi * ri / rings
        row = []
        for si in range(segments):
            theta = 2 * math.pi * si / segments
            row.append(len(verts))
            verts.append((center[0] + radii[0] * math.cos(phi) * math.cos(theta),
                          center[1] + radii[1] * math.cos(phi) * math.sin(theta),
                          center[2] + radii[2] * math.sin(phi)))
        rows.append(row)
    for lower, upper in zip(rows, rows[1:]):
        for i in range(segments):
            j = (i + 1) % segments
            faces.append((lower[i], lower[j], upper[j], upper[i]))


def ponytail_mesh():
    verts, faces = [], []
    ellipse(verts, faces, (0, .055, .315), (.241, .229, .145), 40, 12)
    # A tapered, gently curved ponytail falling behind the collar.
    path = [(0, .195, .265, .092), (0, .255, .18, .088),
            (0, .305, .075, .074), (.012, .345, -.035, .058),
            (.025, .365, -.115, .025)]
    rings = []
    sides = 20
    for x, y, z, radius in path:
        row = []
        for si in range(sides):
            angle = 2 * math.pi * si / sides
            row.append(len(verts))
            verts.append((x + radius * math.cos(angle), y,
                          z + radius * math.sin(angle)))
        rings.append(row)
    for a, b in zip(rings, rings[1:]):
        for i in range(sides):
            j = (i + 1) % sides
            faces.append((a[i], a[j], b[j], b[i]))
    mesh = bpy.data.meshes.new("Female_Ponytail_Sculpted_Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    pigment = mesh.color_attributes.new(name="Pigment", type="FLOAT_COLOR", domain="POINT")
    for item in pigment.data:
        item.color = (.105, .055, .032, 1.0)
    return mesh


def ensure_collection(name):
    old = bpy.data.collections.get(name)
    if old:
        for obj in list(old.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.collections.remove(old)
    collection = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(collection)
    return collection


def make_variant(collection, source, name, offset, part):
    obj = source.copy()
    obj.data = recolored_mesh(source.data, name, part)
    obj.name = name
    collection.objects.link(obj)
    obj.location = source.location.copy()
    obj.location.x += offset
    obj.hide_set(False)
    obj.hide_render = False
    return obj


def build():
    # Keep the source part library intact and create parallel, independently editable sets.
    for collection_name, (row, center_x, body_name, head_name, harness_name) in SOURCE_ROWS.items():
        collection = ensure_collection(collection_name)
        offset = 8.0
        sources = []
        for obj in list(bpy.data.objects):
            if obj.type != "MESH":
                continue
            if abs(obj.location.y - 6.0) > .04:
                continue
            if abs(obj.location.x - center_x) > .58:
                continue
            # Only character parts occupy the three source rows at this location.
            if obj.name.startswith(("body", "harness", "head", "upper", "fore", "thigh", "shin", "tear", "comms", "exo", "scarf")):
                sources.append(obj)
        for source in sources:
            base = source.name.split(".")[0]
            if base.startswith(("body", "head", "harness", "upper", "fore", "thigh", "shin")):
                part = base
            else:
                part = "detail"
            make_variant(collection, source, collection_name + "_" + source.name, offset, part)
        head = bpy.data.objects.get(head_name)
        if head:
            hair = bpy.data.objects.new(collection_name + "_Ponytail", ponytail_mesh())
            collection.objects.link(hair)
            hair.location = head.location.copy()
            hair.location.x += offset
            hair.hide_set(False)
            hair.hide_render = False

    # Tag the two body choices in Blender's collection tree for quick inspection.
    bpy.data.collections["Female_Standard"].color_tag = "COLOR_04"
    bpy.data.collections["Female_Winter"].color_tag = "COLOR_05"
    bpy.context.scene.frame_set(bpy.context.scene.frame_current)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_PATH), compress=True)
    print("Created editable Female_Standard and Female_Winter character collections")


build()
