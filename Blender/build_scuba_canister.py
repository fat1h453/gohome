"""Build the scuba cylinder and sync it into the Unity and browser mesh bundles.

Run with Blender 4.3:
  blender -b Blender/Fernlicht.blend --python Blender/build_scuba_canister.py
"""

import base64
import gzip
import json
import math
import re
import struct
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1]
BLEND_PATH = ROOT / "Blender" / "Fernlicht.blend"
UNITY_MESH_PATH = ROOT / "Unity" / "Assets" / "Resources" / "Lumen.bytes"
HTML_PATH = ROOT / "Fernlicht.html"

# Blender uses Z up. The runtime bundle converts Blender (x, y, z) into
# game (x, z, y), so this model is designed upright on Blender's Z axis.
COLORS = {
    "shell": (0.88, 0.72, 0.08, 1.0),
    "rubber": (0.13, 0.10, 0.03, 1.0),
    "metal": (0.98, 0.87, 0.31, 1.0),
    "blue": (0.98, 0.47, 0.06, 1.0),
    "hose": (0.055, 0.055, 0.035, 1.0),
    "gauge": (0.93, 0.87, 0.61, 1.0),
    "needle": (0.96, 0.25, 0.07, 1.0),
}

vertices = []
faces = []
vertex_colors = []


def add_vertex(point, color):
    vertices.append(tuple(point))
    vertex_colors.append(COLORS[color])
    return len(vertices) - 1


def add_lathe(profile, color, segments=64):
    """Create a capped revolved pressure vessel profile along local Z."""
    rings = []
    for radius, z in profile:
        ring = []
        for i in range(segments):
            angle = 2.0 * math.pi * i / segments
            ring.append(add_vertex((radius * math.cos(angle), radius * math.sin(angle), z), color))
        rings.append(ring)
    for lower, upper in zip(rings, rings[1:]):
        for i in range(segments):
            j = (i + 1) % segments
            faces.append((lower[i], lower[j], upper[j], upper[i]))
    bottom = add_vertex((0.0, 0.0, profile[0][1]), color)
    top = add_vertex((0.0, 0.0, profile[-1][1]), color)
    for i in range(segments):
        j = (i + 1) % segments
        faces.append((bottom, rings[0][j], rings[0][i]))
        faces.append((top, rings[-1][i], rings[-1][j]))


def add_torus(radius, tube, z, color, major_segments=48, minor_segments=10):
    ring = []
    for i in range(major_segments):
        around = 2.0 * math.pi * i / major_segments
        row = []
        for j in range(minor_segments):
            section = 2.0 * math.pi * j / minor_segments
            r = radius + tube * math.cos(section)
            row.append(add_vertex((r * math.cos(around), r * math.sin(around), z + tube * math.sin(section)), color))
        ring.append(row)
    for i in range(major_segments):
        for j in range(minor_segments):
            faces.append((ring[i][j], ring[(i + 1) % major_segments][j],
                          ring[(i + 1) % major_segments][(j + 1) % minor_segments],
                          ring[i][(j + 1) % minor_segments]))


def add_cylinder_between(start, end, radius, color, segments=14):
    """Add a capped cylinder between two 3D points."""
    a = Vector(start)
    b = Vector(end)
    axis = (b - a).normalized()
    helper = Vector((0.0, 0.0, 1.0))
    if abs(axis.dot(helper)) > 0.92:
        helper = Vector((0.0, 1.0, 0.0))
    u = axis.cross(helper).normalized()
    v = axis.cross(u).normalized()
    rings = []
    for center in (a, b):
        ring = []
        for i in range(segments):
            angle = 2.0 * math.pi * i / segments
            point = center + radius * (math.cos(angle) * u + math.sin(angle) * v)
            ring.append(add_vertex(point, color))
        rings.append(ring)
    for i in range(segments):
        j = (i + 1) % segments
        faces.append((rings[0][i], rings[0][j], rings[1][j], rings[1][i]))
    ca = add_vertex(a, color)
    cb = add_vertex(b, color)
    for i in range(segments):
        j = (i + 1) % segments
        faces.append((ca, rings[0][j], rings[0][i]))
        faces.append((cb, rings[1][i], rings[1][j]))


def add_box(center, dimensions, color):
    x, y, z = center
    sx, sy, sz = (v * 0.5 for v in dimensions)
    base = len(vertices)
    for dz in (-sz, sz):
        for dy in (-sy, sy):
            for dx in (-sx, sx):
                add_vertex((x + dx, y + dy, z + dz), color)
    faces.extend((
        (base + 0, base + 1, base + 3, base + 2),
        (base + 4, base + 6, base + 7, base + 5),
        (base + 0, base + 4, base + 5, base + 1),
        (base + 2, base + 3, base + 7, base + 6),
        (base + 0, base + 2, base + 6, base + 4),
        (base + 1, base + 5, base + 7, base + 3),
    ))


def make_model():
    # Rounded high-pressure bottle with a rubber boot and shoulder taper.
    add_lathe([
        (0.155, 0.045), (0.190, 0.045), (0.207, 0.070),
        (0.212, 0.105), (0.212, 0.640), (0.204, 0.680),
        (0.180, 0.704), (0.136, 0.727), (0.103, 0.738),
        (0.096, 0.765), (0.096, 0.795), (0.075, 0.810),
    ], "shell")
    add_lathe([(0.17, 0.025), (0.205, 0.025), (0.216, 0.045),
               (0.216, 0.090), (0.203, 0.108), (0.17, 0.108)], "rubber")

    # Two metal retaining bands and a blue service stripe.
    add_torus(0.213, 0.012, 0.265, "metal")
    add_torus(0.213, 0.012, 0.565, "metal")
    add_torus(0.214, 0.008, 0.415, "blue")

    # Valve block, hand wheel, and outlet fittings at the bottle shoulder.
    add_lathe([(0.064, 0.795), (0.074, 0.805), (0.074, 0.835),
               (0.055, 0.850), (0.055, 0.880)], "metal", 20)
    add_cylinder_between((-0.108, 0.0, 0.854), (0.108, 0.0, 0.854), 0.025, "metal")
    add_cylinder_between((-0.054, 0.0, 0.840), (-0.054, 0.0, 0.868), 0.036, "blue")
    add_cylinder_between((0.054, 0.0, 0.840), (0.054, 0.0, 0.868), 0.036, "blue")
    add_cylinder_between((0.0, -0.035, 0.828), (0.0, -0.110, 0.828), 0.026, "metal")

    # Front-facing pressure gauge: dark bezel, pale dial, and orange needle.
    add_cylinder_between((0.045, -0.201, 0.525), (0.045, -0.246, 0.525), 0.054, "rubber", 20)
    add_cylinder_between((0.045, -0.246, 0.525), (0.045, -0.253, 0.525), 0.044, "gauge", 20)
    add_cylinder_between((0.045, -0.258, 0.525), (0.045, -0.264, 0.525), 0.003, "needle", 8)
    add_box((0.055, -0.261, 0.535), (0.045, 0.006, 0.004), "needle")

    # Breathing hose curves from the valve down to a compact regulator.
    hose = [
        (0.080, -0.015, 0.842), (0.153, -0.050, 0.820),
        (0.201, -0.105, 0.755), (0.220, -0.145, 0.640),
        (0.220, -0.150, 0.465), (0.190, -0.165, 0.335),
        (0.135, -0.180, 0.280), (0.080, -0.190, 0.300),
    ]
    for a, b in zip(hose, hose[1:]):
        add_cylinder_between(a, b, 0.012, "hose", 8)
    add_cylinder_between((0.076, -0.190, 0.300), (0.076, -0.224, 0.300), 0.044, "rubber", 16)
    add_cylinder_between((0.076, -0.224, 0.300), (0.076, -0.240, 0.300), 0.027, "blue", 16)


def install_mesh():
    make_model()
    old = bpy.data.objects["jug"]
    mesh = bpy.data.meshes.new("scuba_canister_mesh")
    # Match the established in-game canister silhouette: broad enough to read
    # as a pressure bottle beside the player instead of a thin gas cylinder.
    model_vertices = [(x * 1.85, y * 1.46, z) for x, y, z in vertices]
    mesh.from_pydata(model_vertices, [], faces)
    mesh.update()
    pigment = mesh.color_attributes.new(name="Pigment", type="FLOAT_COLOR", domain="POINT")
    for i, color in enumerate(vertex_colors):
        pigment.data[i].color = color
    old_mesh = old.data
    old.data = mesh
    old.name = "jug"
    if old_mesh.users == 0:
        bpy.data.meshes.remove(old_mesh)
    return mesh


def recolor_backpack_meshes():
    result = {}
    for name in ("exo", "harness0", "harness1"):
        mesh = bpy.data.objects[name].data
        pigment = mesh.color_attributes.get("Pigment")
        if pigment is None:
            raise RuntimeError("Missing Pigment colors on " + name)
        for index, value in enumerate(pigment.data):
            color = value.color
            # Keep the cyan center of the backpack's HP light for its shader mask.
            hp_sphere = name == "exo" and color[0] < 0.35 and color[1] > 0.62 and color[2] > 0.50
            if hp_sphere:
                continue
            shade = max(color[0], color[1], color[2])
            value.color = (1.0, 0.79 + 0.09 * shade, 0.015 + 0.035 * shade, 1.0)
        result[name] = mesh
    return result



def build_backpack_meshes():
    pi=math.pi; sin=math.sin; cos=math.cos
    shell_color = (0.018, 0.065, 0.19, 1.0)
    panel_color = (0.025, 0.20, 0.53, 1.0)
    blue = (0.045, 0.34, 0.92, 1.0)
    ice = (0.32, 0.78, 1.0, 1.0)
    binding = (0.012, 0.035, 0.105, 1.0)
    metal = (0.12, 0.48, 0.82, 1.0)
    gold = (1.0, 0.68, 0.08, 1.0)
    hp_mask = (0.035, 0.86, 0.98, 1.0)

    def builder():
        return {'v': [], 'f': [], 'c': []}

    def vertex(b, p, color):
        b['v'].append(tuple(p)); b['c'].append(color); return len(b['v']) - 1

    def ellipsoid(b, center, scale, color, segments=28, rings=16):
        cx, cy, cz = center; sx, sy, sz = scale; rows=[]
        for ri in range(rings + 1):
            phi = -pi * .5 + pi * ri / rings; row=[]
            for si in range(segments):
                theta = 2*pi*si/segments
                row.append(vertex(b,(cx+sx*cos(phi)*cos(theta),cy+sy*cos(phi)*sin(theta),cz+sz*sin(phi)),color))
            rows.append(row)
        for ri in range(rings):
            for si in range(segments):
                b['f'].append((rows[ri][si],rows[ri][(si+1)%segments],rows[ri+1][(si+1)%segments],rows[ri+1][si]))

    def torus_front(b, zc, major, minor, y, color, around=36, tube=10):
        rows=[]
        for ai in range(around):
            theta=2*pi*ai/around; row=[]
            for ti in range(tube):
                phi=2*pi*ti/tube
                radius=major+minor*cos(phi)
                row.append(vertex(b,(radius*cos(theta),y+minor*sin(phi),zc+radius*sin(theta)),color))
            rows.append(row)
        for ai in range(around):
            for ti in range(tube):
                b['f'].append((rows[ai][ti],rows[(ai+1)%around][ti],rows[(ai+1)%around][(ti+1)%tube],rows[ai][(ti+1)%tube]))

    def box(b, center, size, color):
        x,y,z=center; sx,sy,sz=(v*.5 for v in size)
        pts=[(x-sx,y-sy,z-sz),(x+sx,y-sy,z-sz),(x+sx,y+sy,z-sz),(x-sx,y+sy,z-sz),
             (x-sx,y-sy,z+sz),(x+sx,y-sy,z+sz),(x+sx,y+sy,z+sz),(x-sx,y+sy,z+sz)]
        ids=[vertex(b,p,color) for p in pts]
        for face in ((0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)):
            b['f'].append(tuple(ids[i] for i in face))

    def ribbon(b, path, width=.065, yfront=-.12, yback=-.065, color=None):
        if color is None: color=blue
        rows=[]
        for i,(x,z) in enumerate(path):
            before=path[max(0,i-1)]; after=path[min(len(path)-1,i+1)]
            dx=after[0]-before[0]; dz=after[1]-before[1]; length=max(1e-6,(dx*dx+dz*dz)**.5)
            nx=-dz/length*width*.5; nz=dx/length*width*.5
            row=[]
            yf=yfront[i] if isinstance(yfront,(tuple,list)) else yfront
            yb=yback[i] if isinstance(yback,(tuple,list)) else yback
            for yy in (yf,yb):
                row.extend((vertex(b,(x+nx,yy,z+nz),color),vertex(b,(x-nx,yy,z-nz),color)))
            rows.append(row)
        for i in range(len(rows)-1):
            a=rows[i];d=rows[i+1]
            b['f'] += [(a[0],d[0],d[1],a[1]),(a[2],a[3],d[3],d[2]),(a[0],a[2],d[2],d[0]),(a[1],d[1],d[3],a[3])]
        a=rows[0];d=rows[-1]
        b['f'] += [(a[0],a[1],a[3],a[2]),(d[0],d[2],d[3],d[1])]

    def install(name, b, obj_location, xscale=1.0):
        mesh=bpy.data.meshes.new(name+'_reworked_mesh')
        mesh.from_pydata([(x*xscale,y-.15,z) for x,y,z in b['v']],[],b['f']); mesh.update()
        pigment=mesh.color_attributes.new(name='Pigment',type='FLOAT_COLOR',domain='POINT')
        for i,color in enumerate(b['c']): pigment.data[i].color=color
        obj=bpy.data.objects[name]
        old=obj.data; obj.data=mesh; obj.location=obj_location; obj.scale=(1,1,1)
        if old.users==0: bpy.data.meshes.remove(old)
        return mesh

    shell=builder()
    # Keep the legacy health-metre mesh in the bundle, but hide its standalone Blender object.
    ellipsoid(shell,(0,.075,.305),(.175,.145,.205),panel_color,32,18)
    ellipsoid(shell,(0,-.052,.315),(.168,.038,.168),binding,32,16)
    torus_front(shell,.315,.132,.029,-.094,ice)
    torus_front(shell,.315,.098,.012,-.102,blue)
    ellipsoid(shell,(0,-.104,.315),(.079,.025,.079),hp_mask,28,16)
    shell_mesh=install('exo',shell,(2,-13,.81))
    bpy.data.objects['exo'].hide_set(True)

    def build_harness(winter=False):
        harness=builder()
        if winter:
            front_values=[.275,.305,.310,.300,.300]
            back_y=-.095
        else:
            front_values=[.350,.355,.360,.350,.340]
            back_y=-.095
        front_y=front_values[0]
        # A narrow, faceted equipment cassette with stacked armored panels.
        box(harness,(0,-.145,.355),(.325,.235,.425),shell_color)
        box(harness,(0,-.274,.365),(.282,.026,.325),panel_color)
        box(harness,(0,-.293,.365),(.232,.018,.245),shell_color)
        box(harness,(0,-.270,.565),(.270,.035,.060),metal)
        box(harness,(0,-.020,.295),(.224,.052,.098),panel_color)
        box(harness,(0,-.010,.174),(.190,.070,.050),shell_color)
        # Raised segmented armor ribs and recessed cooling slots make it read as a powered unit.
        for zc in (.245,.275,.455,.485):
            box(harness,(0,-.309,zc),(.178,.012,.012),ice)
        for side in (-1,1):
            box(harness,(side*.135,-.286,.365),(.018,.018,.285),metal)
            for zc in (.305,.335,.395,.425):
                box(harness,(side*.072,-.307,zc),(.022,.010,.012),ice)
        for side in (-1,1):
            box(harness,(side*.157,-.13,.280),(.048,.165,.135),panel_color)
            # Raised zipper rails and pull tabs are separate geometry, not painted lines.
            box(harness,(side*.183,-.029,.282),(.012,.025,.073),ice)
            box(harness,(side*.154,.041,.301),(.032,.024,.035),metal)
        # Reinforced base and a raised lid seam give the pack a clear, manufactured silhouette.
        box(harness,(0,-.145,.145),(.285,.205,.048),binding)
        box(harness,(0,-.145,.505),(.305,.225,.018),metal)
        # The round health instrument is recessed into the rear-facing shell and keeps its live shader mask.
        ellipsoid(harness,(0,-.281,.432),(.125,.027,.125),binding,32,18)
        torus_front(harness,.432,.101,.019,-.309,gold)
        torus_front(harness,.432,.077,.010,-.318,blue)
        ellipsoid(harness,(0,-.326,.432),(.060,.023,.060),hp_mask,28,16)
        for side in (-1,1):
            rear=[(side*.12,.57),(side*.17,.49),(side*.155,.36),(side*.12,.22),(side*.10,.145)]
            front_path=[(side*.12,.57),(side*.165,.49),(side*.145,.37),(side*.105,.22),(side*.09,.16)]
            # Wide, closed ribbons sit just outside the suit on both sides of the shoulder.
            ribbon(harness,rear,.078,back_y+.020,back_y-.020,binding)
            # Follow the suit surface from the shoulder to the lower chest to avoid a floating or clipping strap.
            ribbon(harness,front_path,.078,[v+.018 for v in front_values],[v-.018 for v in front_values],blue)
            # Raised shoulder cushions bridge the front and rear runs around the suit seam.
            ellipsoid(harness,(side*.14,(front_values[0]+back_y)*.5,.568),(.066,(front_values[0]-back_y)*.5+.024,.055),blue,20,12)
            # Raised ice-blue edge piping and dark binding give the webbing a sewn, padded finish.
            piping=[front_values[0]+.022,front_values[1]+.022,front_values[2]+.022,front_values[3]+.022]
            ribbon(harness,[(side*.144,.53),(side*.177,.47),(side*.155,.34),(side*.116,.20)],.010,piping,[v-.006 for v in piping],ice)
            ribbon(harness,[(side*.144,.53),(side*.177,.47),(side*.155,.34),(side*.116,.20)],.006,[v-.010 for v in piping],[v-.015 for v in piping],binding)
        ribbon(harness,[(-.105,.16),(-.05,.145),(0,.14),(.05,.145),(.105,.16)],.075,back_y+.020,back_y-.020,binding)
        chest_y=front_values[2]+.020
        ribbon(harness,[(-.145,.355),(-.07,.35),(0,.35),(.07,.35),(.145,.355)],.070,chest_y+.018,chest_y-.018,blue)
        # A raised quick-release buckle and its inset release pad join the chest straps.
        box(harness,(0,chest_y+.043,.355),(.092,.044,.078),binding)
        box(harness,(0,chest_y+.071,.355),(.060,.016,.050),metal)
        box(harness,(0,chest_y+.082,.355),(.027,.009,.020),ice)
        return harness

    harness_mesh=install('harness0',build_harness(False),(-5,6,.943),.86)
    harness_winter=install('harness1',build_harness(True),(-5,6,.943),.94)
    bpy.data.objects['harness0'].hide_set(False)
    bpy.data.objects['harness1'].hide_set(True)
    return {'exo':shell_mesh,'harness0':harness_mesh,'harness1':harness_winter}

def pack_replacement(mesh, mesh_name):
    mesh.calc_loop_triangles()
    out = bytearray()
    name = mesh_name.encode("ascii").ljust(16, b"\0")
    triangles = [vertex for tri in mesh.loop_triangles for vertex in tri.vertices]
    out.extend(name)
    out.extend(struct.pack("<ii", len(mesh.vertices), len(triangles)))
    pigment = mesh.color_attributes.get("Pigment")
    for i, vertex in enumerate(mesh.vertices):
        # Game coordinates use Y up; Blender source uses Z up.
        x, y, z = vertex.co
        color = pigment.data[i].color if pigment else (0.5, 0.5, 0.5, 1.0)
        rgba = tuple(max(0, min(255, round(v * 255.0))) for v in color)
        out.extend(struct.pack("<3f4B", x, z, y, *rgba))
    for index in triangles:
        out.extend(struct.pack("<i", index))
    return bytes(out)


def rework_winter_suit():
    """Build a clean insulated torso shell with integrated color panels and broad hips."""
    verts, faces, colors = [], [], []
    snow=(.84,.93,1.0,1.0); pale=(.58,.78,.98,1.0); blue=(.07,.31,.70,1.0); ice=(.36,.77,1.0,1.0)
    # The lower shell extends past the thighs so the suit reads as one balanced silhouette.
    profile=[(-.055,.290,.145),(-.015,.325,.165),(.045,.340,.172),(.155,.330,.168),(.305,.310,.162),(.445,.294,.158),(.545,.258,.140),(.605,.165,.112),(.645,.105,.095)]
    count=64; rows=[]
    for z,rx,ry in profile:
        row=[]
        for i in range(count):
            angle=2*math.pi*i/count; nx=math.cos(angle); ny=math.sin(angle); x=rx*nx; y=ry*ny
            color=snow
            if z<-.13 and ny>.15: color=pale
            if .08<z<.50 and ny>.76 and abs(nx)>.25: color=pale
            if abs(nx)>.76 and -.12<z<.48: color=blue
            if z>.575: color=blue
            if ny>.94 and abs(x)<.023 and .04<z<.53: color=ice
            verts.append((x,y,z));colors.append(color);row.append(len(verts)-1)
        rows.append(row)
    for lower,upper in zip(rows,rows[1:]):
        for i in range(count): faces.append((lower[i],lower[(i+1)%count],upper[(i+1)%count],upper[i]))
    faces.append(tuple(reversed(rows[0])));faces.append(tuple(rows[-1]))
    result=bpy.data.meshes.new('body1_rebuilt_ice_suit_shell')
    result.from_pydata(verts,[],faces);result.update()
    pigment=result.color_attributes.new(name='Pigment',type='FLOAT_COLOR',domain='POINT')
    for i,color in enumerate(colors):pigment.data[i].color=color
    bpy.data.objects['body1'].data=result
    return result


def recolor_icy_suit_part(name):
    source = bpy.data.objects[name].data
    pigment = source.color_attributes.get('Pigment')
    if pigment is None: raise RuntimeError('Missing Pigment colors on ' + name)
    result = bpy.data.meshes.new(name + '_icy_blue_reworked')
    result.from_pydata([v.co[:] for v in source.vertices], [], [tuple(p.vertices) for p in source.polygons]); result.update()
    target = result.color_attributes.new(name='Pigment', type='FLOAT_COLOR', domain='POINT')
    for i, item in enumerate(pigment.data):
        r,g,b,a = item.color
        x,y,z=source.vertices[i].co
        if name=='head1' and y>.16 and -.08<z<.12 and abs(x)<.15:
            target.data[i].color=(.68,.37,.23,a)
        elif r > g*1.12 and r > b*1.35:
            light = max(.58,min(.95,(r+g+b)/3+.33)); target.data[i].color=(light*.79,light*.91,light,a)
        elif g > r*1.35 and b > r*1.25:
            target.data[i].color=(.12,.43,.78,a)
        else: target.data[i].color=(r,g,b,a)
    bpy.data.objects[name].data=result
    return result


def build_winter_hood_mesh():
    """Keep only winter-specific hood geometry; the visible face is always head0."""
    source=bpy.data.objects['winterHeadSource'].data
    standard=bpy.data.objects['head0'].data
    standard_coords={tuple(round(q,6) for q in v.co) for v in standard.vertices}
    adjacency=[set() for _ in source.vertices]
    for polygon in source.polygons:
        ids=list(polygon.vertices)
        for index in ids: adjacency[index].update(other for other in ids if other!=index)
    unseen=set(range(len(source.vertices))); hood_vertices=set()
    while unseen:
        seed=unseen.pop(); stack=[seed]; component={seed}
        while stack:
            vertex=stack.pop()
            for other in adjacency[vertex]&unseen:
                unseen.remove(other);component.add(other);stack.append(other)
        if any(tuple(round(q,6) for q in source.vertices[i].co) not in standard_coords for i in component):
            hood_vertices.update(component)
    hood_faces=[p for p in source.polygons if all(i in hood_vertices for i in p.vertices)]
    used=sorted({i for p in hood_faces for i in p.vertices})
    if not used or not hood_faces: raise RuntimeError('Could not isolate winter hood geometry')
    remap={old:new for new,old in enumerate(used)}
    mesh=bpy.data.meshes.new('head1_winter_hood_only')
    mesh.from_pydata([source.vertices[i].co[:] for i in used],[],[tuple(remap[i] for i in p.vertices) for p in hood_faces]);mesh.update()
    src_color=source.color_attributes.get('Pigment')
    if src_color is None: raise RuntimeError('Winter hood has no Pigment attribute')
    pigment=mesh.color_attributes.new(name='Pigment',type='FLOAT_COLOR',domain='POINT')
    for new,old in enumerate(used):pigment.data[new].color=src_color.data[old].color
    bpy.data.objects['head1'].data=mesh
    return mesh


def build_character_extras():
    """Create selectable haircuts and a cap in the standard head's local coordinates."""
    def create(name,style):
        verts=[];faces=[];colors=[]
        def add(point):verts.append(point);colors.append((1.,1.,1.,1.));return len(verts)-1
        def dome(rx,ry,base,height,segments=40,rings=8):
            rows=[]
            for ri in range(rings+1):
                phi=(math.pi*.5)*ri/rings;row=[]
                for si in range(segments):
                    a=2*math.pi*si/segments
                    row.append(add((rx*math.sin(phi)*math.cos(a),ry*math.sin(phi)*math.sin(a),base+height*math.cos(phi))))
                rows.append(row)
            for ri in range(rings):
                for si in range(segments):faces.append((rows[ri][si],rows[ri][(si+1)%segments],rows[ri+1][(si+1)%segments],rows[ri+1][si]))
        def ellipsoid(center,scale,segments=20,rings=12):
            cx,cy,cz=center;sx,sy,sz=scale;rows=[]
            for ri in range(rings+1):
                phi=-math.pi*.5+math.pi*ri/rings;row=[]
                for si in range(segments):
                    a=2*math.pi*si/segments
                    row.append(add((cx+sx*math.cos(phi)*math.cos(a),cy+sy*math.cos(phi)*math.sin(a),cz+sz*math.sin(phi))))
                rows.append(row)
            for ri in range(rings):
                for si in range(segments):faces.append((rows[ri][si],rows[ri][(si+1)%segments],rows[ri+1][(si+1)%segments],rows[ri+1][si]))
        if style=='cap':
            dome(.245,.245,.285,.145)
            rows=[]
            for z,rx,ry in ((.285,.245,.245),(.300,.305,.285)):
                row=[]
                for si in range(48):
                    a=2*math.pi*si/48;row.append(add((rx*math.cos(a),ry*math.sin(a),z)))
                rows.append(row)
            for i in range(48):faces.append((rows[0][i],rows[0][(i+1)%48],rows[1][(i+1)%48],rows[1][i]))
        else:
            dome(.235,.225,.282,.155)
            if style=='long':
                for side in (-1,1):ellipsoid((side*.196,-.006,.115),(.055,.105,.190))
            if style=='curly':
                for i in range(9):
                    a=2*math.pi*i/9;ellipsoid((.155*math.cos(a),.145*math.sin(a),.390),(.072,.070,.062),16,10)
                ellipsoid((0,0,.427),(.090,.088,.058),16,10)
        mesh=bpy.data.meshes.new(name+'_mesh');mesh.from_pydata(verts,[],faces);mesh.update()
        pigment=mesh.color_attributes.new(name='Pigment',type='FLOAT_COLOR',domain='POINT')
        for i,c in enumerate(colors):pigment.data[i].color=c
        obj=bpy.data.objects.get(name)
        if obj is None:obj=bpy.data.objects.new(name,mesh);bpy.context.scene.collection.objects.link(obj)
        else:obj.data=mesh
        obj.location=bpy.data.objects['head0'].location
        obj.hide_set(True)
        return mesh
    def device(name,kind):
        verts=[];faces=[];colors=[]
        def add(p,c):verts.append(p);colors.append((*c,1.));return len(verts)-1
        if kind=='visor':
            # Slim cyclops optic lens centered on the face, oriented toward -Y.
            blue=(.20,.88,1.); dark=(.035,.10,.14)
            for z in (.120,.205):
                rings=[]
                for radius in (.128,.108):
                    row=[]
                    for i in range(32):
                        a=2*math.pi*i/32
                        row.append(add((radius*math.cos(a),-.226,z+radius*.73*math.sin(a)),blue if radius<.12 else dark))
                    rings.append(row)
                for i in range(32):faces.append((rings[0][i],rings[0][(i+1)%32],rings[1][(i+1)%32],rings[1][i]))
            for side in (-1,1):
                ids=[add((side*x,-.218,z),dark) for x,z in ((.108,.158),(.19,.168),(.22,.188),(.19,.205))]
                faces.append(tuple(ids))
        else:
            # Single futuristic earpiece on the character's left side.
            cyan=(.22,.84,1.); dark=(.035,.12,.16)
            for cx,cy,cz,rx,ry,rz,col in ((-.225,-.012,.145,.045,.072,.088,dark),(-.249,-.023,.15,.025,.052,.059,cyan),(-.258,-.05,.15,.012,.018,.02,(.55,.97,1.))):
                rows=[]
                for ri in range(9):
                    phi=-math.pi*.5+math.pi*ri/8;row=[]
                    for si in range(20):
                        a=2*math.pi*si/20;row.append(add((cx+rx*math.cos(phi)*math.cos(a),cy+ry*math.cos(phi)*math.sin(a),cz+rz*math.sin(phi)),col))
                    rows.append(row)
                for ri in range(8):
                    for si in range(20):faces.append((rows[ri][si],rows[ri][(si+1)%20],rows[ri+1][(si+1)%20],rows[ri+1][si]))
        mesh=bpy.data.meshes.new(name+'_mesh');mesh.from_pydata(verts,[],faces);mesh.update()
        pigment=mesh.color_attributes.new(name='Pigment',type='FLOAT_COLOR',domain='POINT')
        for i,c in enumerate(colors):pigment.data[i].color=c
        obj=bpy.data.objects.get(name)
        if obj is None:obj=bpy.data.objects.new(name,mesh);bpy.context.scene.collection.objects.link(obj)
        else:obj.data=mesh
        obj.location=bpy.data.objects['head0'].location;obj.hide_set(True);return mesh
    return {'hairShort':create('hairShort','short'),'hairLong':create('hairLong','long'),'hairCurly':create('hairCurly','curly'),'opticVisor':device('opticVisor','visor'),'earHeadset':device('earHeadset','ear')}


def replace_bundle_mesh(data, replacements):
    count = struct.unpack_from("<i", data, 0)[0]
    offset = 4
    chunks = [None]
    replaced = set()
    for _ in range(count):
        name = data[offset:offset + 16].split(b"\0", 1)[0].decode("ascii")
        n, m = struct.unpack_from("<ii", data, offset + 16)
        end = offset + 24 + n * 16 + m * 4
        if name in replacements:
            chunks.append(replacements[name])
            replaced.add(name)
        else:
            chunks.append(data[offset:end])
        offset = end
    if offset != len(data):
        raise RuntimeError("Unexpected Lumen mesh bundle structure")
    extras=set(replacements)-replaced
    chunks=[struct.pack('<i',count+len(extras))]+chunks[1:]
    chunks.extend(replacements[name] for name in sorted(extras))
    return b"".join(chunks)


def sync_html_mesh(mesh_bytes, old_mesh_bytes):
    html = HTML_PATH.read_text(encoding="utf-8")
    pattern = re.compile(r'("Lumen"\s*:\s*")([A-Za-z0-9+/=]+)(")')
    match = pattern.search(html)
    if not match:
        raise RuntimeError("Could not find the embedded Lumen mesh payload")
    previous = gzip.decompress(base64.b64decode(match.group(2)))
    if previous != old_mesh_bytes:
        raise RuntimeError("HTML and Unity mesh bundles differed before update")
    encoded = base64.b64encode(gzip.compress(mesh_bytes, compresslevel=9, mtime=0)).decode("ascii")
    html = html[:match.start(2)] + encoded + html[match.end(2):]
    HTML_PATH.write_text(html, encoding="utf-8")


def main():
    mesh = install_mesh()
    replacements = {"jug": pack_replacement(mesh, "jug")}
    replacements["body1"] = pack_replacement(rework_winter_suit(), "body1")
    replacements["head1"] = pack_replacement(build_winter_hood_mesh(), "head1")
    for name,extra_mesh in build_character_extras().items():replacements[name]=pack_replacement(extra_mesh,name)
    for part in ('upper1','fore1','thigh1','shin1','comms1'):
        replacements[part] = pack_replacement(recolor_icy_suit_part(part), part)
    for name, backpack_mesh in build_backpack_meshes().items():
        replacements[name] = pack_replacement(backpack_mesh, name)
    old_bundle = UNITY_MESH_PATH.read_bytes()
    packed = replace_bundle_mesh(old_bundle, replacements)
    UNITY_MESH_PATH.write_bytes(packed)
    sync_html_mesh(packed, old_bundle)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_PATH))
    print("Built scuba canister:", len(mesh.vertices), "vertices,", len(mesh.loop_triangles), "triangles")
    print("Updated", UNITY_MESH_PATH)
    print("Updated", HTML_PATH)


main()
