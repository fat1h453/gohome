"""Author and export the Fernlicht running cycle from Blender.

Run with Blender 4.3:
  blender -b Blender/Fernlicht.blend --python Blender/build_run_cycle.py
"""

import csv
import json
import math
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[1]
BLEND_PATH = ROOT / "Blender" / "Fernlicht.blend"
CSV_PATH = ROOT / "Unity" / "Assets" / "Resources" / "RunCycle.csv"
HTML_PATH = ROOT / "Fernlicht.html"
SAMPLE_COUNT = 32
CYCLE_FRAMES = 24.0
HTML_MARKER = "const RUN_CYCLE="

COLORS = {
    "suit": (0.28, 0.46, 0.58, 1.0),
    "dark": (0.07, 0.11, 0.15, 1.0),
    "trim": (0.24, 0.77, 0.85, 1.0),
    "visor": (0.15, 0.32, 0.39, 1.0),
    "backpack": (0.98, 0.82, 0.02, 1.0),
}

verts = []
faces = []
colors = []
groups = []


def add_vertex(p, color, bone):
    verts.append(tuple(p))
    colors.append(COLORS[color])
    groups.append(bone)
    return len(verts) - 1


def ellipsoid(center, scale, color, bone, segments=20, rings=12):
    cx, cy, cz = center
    sx, sy, sz = scale
    grid = []
    for r in range(rings + 1):
        phi = -math.pi * 0.5 + math.pi * r / rings
        row = []
        for s in range(segments):
            theta = math.tau * s / segments
            row.append(add_vertex((cx + sx * math.cos(phi) * math.cos(theta),
                                   cy + sy * math.cos(phi) * math.sin(theta),
                                   cz + sz * math.sin(phi)), color, bone))
        grid.append(row)
    for r in range(rings):
        for s in range(segments):
            faces.append((grid[r][s], grid[r][(s + 1) % segments],
                          grid[r + 1][(s + 1) % segments], grid[r + 1][s]))


def segment(a, b, radius, color, bone, segments=16):
    ax, ay, az = a
    bx, by, bz = b
    grid = []
    for x, y, z in (a, b):
        row = []
        for s in range(segments):
            angle = math.tau * s / segments
            row.append(add_vertex((x + radius * math.cos(angle), y + radius * math.sin(angle), z), color, bone))
        grid.append(row)
    for s in range(segments):
        faces.append((grid[0][s], grid[0][(s + 1) % segments],
                      grid[1][(s + 1) % segments], grid[1][s]))
    lower = add_vertex(a, color, bone)
    upper = add_vertex(b, color, bone)
    for s in range(segments):
        faces.append((lower, grid[0][(s + 1) % segments], grid[0][s]))
        faces.append((upper, grid[1][s], grid[1][(s + 1) % segments]))


def make_rig(collection):
    arm_data = bpy.data.armatures.new("Fernlicht run skeleton")
    rig = bpy.data.objects.new("Fernlicht_RunRig", arm_data)
    collection.objects.link(rig)
    rig.location = (0.0, -26.0, 0.0)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bones = {}

    def bone(name, head, tail, parent=None, connect=False):
        item = arm_data.edit_bones.new(name)
        item.head = head
        item.tail = tail
        if parent:
            item.parent = bones[parent]
            item.use_connect = connect
        bones[name] = item

    bone("root", (0, 0, 0), (0, 0, .88))
    bone("pelvis", (0, 0, .82), (0, 0, 1.02), "root")
    bone("spine", (0, 0, .96), (0, 0, 1.45), "pelvis")
    bone("head", (0, 0, 1.42), (0, 0, 1.70), "spine")
    for side, x in (("L", -.13), ("R", .13)):
        bone("thigh." + side, (x, 0, .91), (x, 0, .53), "pelvis")
        bone("shin." + side, (x, 0, .53), (x, 0, .15), "thigh." + side, True)
        bone("foot." + side, (x, 0, .15), (x, -.22, .09), "shin." + side, True)
    for side, x in (("L", -.24), ("R", .24)):
        bone("upper_arm." + side, (x, 0, 1.40), (x, 0, 1.08), "spine")
        bone("forearm." + side, (x, 0, 1.08), (x, 0, .82), "upper_arm." + side, True)
    bpy.ops.object.mode_set(mode="OBJECT")
    rig.show_in_front = True
    arm_data.display_type = "OCTAHEDRAL"
    for pose_bone in rig.pose.bones:
        pose_bone.rotation_mode = "XYZ"
    return rig


def make_preview_suit(collection, rig):
    # Simple rigid weighted suit pieces make the Blender action easy to inspect.
    ellipsoid((0, 0, 1.20), (.24, .16, .34), "suit", "spine", 28, 16)
    ellipsoid((0, .17, 1.18), (.23, .12, .29), "backpack", "spine", 20, 12)
    ellipsoid((0, -.151, 1.21), (.16, .025, .24), "trim", "spine", 24, 12)
    ellipsoid((0, -.16, 1.58), (.145, .13, .17), "suit", "head", 24, 14)
    ellipsoid((0, -.264, 1.59), (.108, .026, .082), "visor", "head", 24, 12)
    ellipsoid((-.24, 0, 1.40), (.10, .11, .11), "dark", "spine", 16, 10)
    ellipsoid((.24, 0, 1.40), (.10, .11, .11), "dark", "spine", 16, 10)
    for side, x in (("L", -.24), ("R", .24)):
        segment((x, 0, 1.38), (x, 0, 1.08), .075, "suit", "upper_arm." + side)
        ellipsoid((x, 0, 1.08), (.078, .08, .078), "trim", "forearm." + side, 14, 8)
        segment((x, 0, 1.07), (x, -.01, .82), .060, "suit", "forearm." + side)
        ellipsoid((x, -.01, .80), (.065, .065, .08), "dark", "forearm." + side, 14, 8)
        segment((x * .52, 0, .86), (x, 0, .53), .092, "suit", "thigh." + side)
        ellipsoid((x, 0, .53), (.096, .09, .09), "dark", "shin." + side, 14, 8)
        segment((x, 0, .52), (x, 0, .15), .065, "suit", "shin." + side)
        ellipsoid((x, -.035, .12), (.073, .16, .08), "dark", "foot." + side, 16, 10)

    mesh = bpy.data.meshes.new("Fernlicht run suit mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    color_attr = mesh.color_attributes.new(name="Pigment", type="FLOAT_COLOR", domain="POINT")
    for i, value in enumerate(colors):
        color_attr.data[i].color = value
    obj = bpy.data.objects.new("Fernlicht_RunPreviewSuit", mesh)
    collection.objects.link(obj)
    obj.location = rig.location
    groups_by_name = {}
    for group_name in sorted(set(groups)):
        groups_by_name[group_name] = obj.vertex_groups.new(name=group_name)
    for index, group_name in enumerate(groups):
        groups_by_name[group_name].add([index], 1.0, "REPLACE")
    modifier = obj.modifiers.new("Run skeleton", "ARMATURE")
    modifier.object = rig
    material = bpy.data.materials.new("Fernlicht run suit colors")
    material.diffuse_color = (.35, .58, .69, 1.0)
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    shader = nodes.get("Principled BSDF")
    pigment = nodes.new("ShaderNodeVertexColor")
    pigment.layer_name = "Pigment"
    links.new(pigment.outputs["Color"], shader.inputs["Base Color"])
    shader.inputs["Metallic"].default_value = .18
    shader.inputs["Roughness"].default_value = .4
    obj.data.materials.append(material)
    return obj


def make_action(rig):
    old = bpy.data.actions.get("Fernlicht_RunCycle")
    if old:
        bpy.data.actions.remove(old)
    action = bpy.data.actions.new("Fernlicht_RunCycle")
    rig.animation_data_create()
    rig.animation_data.action = action
    scene = bpy.context.scene
    scene.render.fps = 24
    scene.frame_start = 1
    scene.frame_end = 25
    scene.frame_set(1)

    # The key poses follow a grounded sprint: compressed contacts, clear flight,
    # knees folding behind the hips, and counter-swinging bent arms.
    for frame in range(1, 26, 3):
        theta = math.tau * (frame - 1) / CYCLE_FRAMES
        root = rig.pose.bones["root"]
        root.location.z = .014 - .018 * math.cos(2.0 * theta)
        root.keyframe_insert("location", frame=frame, group="Root bounce")

        spine = rig.pose.bones["spine"]
        spine.rotation_euler.x = .115 + .017 * math.sin(theta - .25)
        spine.rotation_euler.y = .025 * math.sin(theta)
        spine.keyframe_insert("rotation_euler", frame=frame, group="Torso")

        head = rig.pose.bones["head"]
        head.rotation_euler.x = -.062 - .012 * math.sin(theta - .25)
        head.rotation_euler.y = -.012 * math.sin(theta)
        head.keyframe_insert("rotation_euler", frame=frame, group="Head stabilization")

        rig.pose.bones["thigh.L"].rotation_euler.x = .53 * math.sin(theta)
        rig.pose.bones["thigh.R"].rotation_euler.x = -.53 * math.sin(theta)
        rig.pose.bones["shin.L"].rotation_euler.x = .15 + .95 * max(0.0, -math.cos(theta)) ** 1.35
        rig.pose.bones["shin.R"].rotation_euler.x = .15 + .95 * max(0.0, math.cos(theta)) ** 1.35
        rig.pose.bones["foot.L"].rotation_euler.x = -.11 + .16 * math.sin(theta + .45)
        rig.pose.bones["foot.R"].rotation_euler.x = -.11 - .16 * math.sin(theta + .45)
        for side, arm_sign in (("L", -1.0), ("R", 1.0)):
            arm = rig.pose.bones["upper_arm." + side]
            arm.rotation_euler.x = .172 + arm_sign * .50 * math.sin(theta)
            arm.keyframe_insert("rotation_euler", frame=frame, group="Arms")
            elbow = rig.pose.bones["forearm." + side]
            elbow.rotation_euler.x = -.59 - arm_sign * .12 * math.cos(theta)
            elbow.keyframe_insert("rotation_euler", frame=frame, group="Elbows")
        for side in ("L", "R"):
            rig.pose.bones["thigh." + side].keyframe_insert("rotation_euler", frame=frame, group="Legs")
            rig.pose.bones["shin." + side].keyframe_insert("rotation_euler", frame=frame, group="Knees")
            rig.pose.bones["foot." + side].keyframe_insert("rotation_euler", frame=frame, group="Feet")

    for fcurve in action.fcurves:
        for key in fcurve.keyframe_points:
            key.interpolation = "BEZIER"
            key.handle_left_type = "AUTO_CLAMPED"
            key.handle_right_type = "AUTO_CLAMPED"
        fcurve.modifiers.new("CYCLES")
    return action


def sample_runtime_cycle(rig):
    scene = bpy.context.scene
    rows = []
    for i in range(SAMPLE_COUNT):
        frame = 1.0 + CYCLE_FRAMES * i / SAMPLE_COUNT
        scene.frame_set(math.floor(frame), subframe=frame - math.floor(frame))
        bpy.context.view_layer.update()
        pose = rig.pose.bones
        # Columns: pelvis bob, torso pitch/roll, left/right hip and knee,
        # left/right shoulder and elbow offsets, head pitch and roll.
        rows.append([
            pose["root"].location.z,
            pose["spine"].rotation_euler.x,
            pose["spine"].rotation_euler.y,
            pose["thigh.L"].rotation_euler.x,
            pose["thigh.R"].rotation_euler.x,
            pose["shin.L"].rotation_euler.x,
            pose["shin.R"].rotation_euler.x,
            pose["upper_arm.L"].rotation_euler.x - .172,
            pose["upper_arm.R"].rotation_euler.x - .172,
            pose["forearm.L"].rotation_euler.x + .293,
            pose["forearm.R"].rotation_euler.x + .293,
            pose["head"].rotation_euler.x,
            pose["head"].rotation_euler.y,
        ])
    return rows


def update_html(rows):
    html = HTML_PATH.read_text(encoding="utf-8")
    start = html.find(HTML_MARKER)
    function = html.find("function RunPose", start)
    end = html.rfind(";", start, function)
    if start < 0 or function < 0 or end < start or html.find(HTML_MARKER, start + 1) >= 0:
        raise RuntimeError("Could not find one RUN_CYCLE block in Fernlicht.html")
    html = html[:start] + "const RUN_CYCLE=" + json.dumps(rows, separators=(",", ":")) + ";" + html[function:]
    HTML_PATH.write_text(html, encoding="utf-8")


def main():
    previous = bpy.data.collections.get("RunCycleAuthoring")
    if previous:
        for obj in list(previous.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.collections.remove(previous)
    collection = bpy.data.collections.new("RunCycleAuthoring")
    bpy.context.scene.collection.children.link(collection)
    rig = make_rig(collection)
    make_preview_suit(collection, rig)
    make_action(rig)
    rows = sample_runtime_cycle(rig)
    with CSV_PATH.open("w", newline="", encoding="utf-8") as file:
        writer = csv.writer(file, lineterminator="\n")
        for row in rows:
            writer.writerow([format(value, ".7f") for value in row])
    update_html(rows)
    bpy.context.scene.frame_set(1)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_PATH))
    print("Created Fernlicht_RunCycle with", SAMPLE_COUNT, "baked poses")
    print("Wrote", CSV_PATH)
    print("Updated", HTML_PATH)


main()
