"""Trennt die Stiefel der Spielfigur vom Schienbein, damit der Fuss ein eigenes Gelenk bekommt.

Liest die vier Unterschenkel newshin00 bis newshin11 aus Lumen.bytes und haengt acht Modelle an PlayerModels.bytes an:
newshinXX (ohne Stiefel, ersetzt das Original beim Laden) und newfootXX (Stiefel, Drehpunkt = Knoechel).
Braucht kein Blender: python Blender/split_boots.py
build_player_gear.py ruft das Skript am Ende selbst auf, weil es PlayerModels.bytes neu schreibt.
"""
import os
import struct

RESOURCES = os.path.join(
    os.path.dirname(os.path.abspath(__file__)), "..", "Unity", "Assets", "Resources"
)
ANKLE = -0.36  # Hoehe des Knoechels unter dem Knie, muss zu ShinLength in Fernlicht.Footwork.cs passen
TOE = 0.15  # Teilkoerper, die weiter als das nach vorne reichen, gehoeren zum Stiefel
SHINS = ("newshin00", "newshin01", "newshin10", "newshin11")


def read(path):
    data = open(path, "rb").read()
    count, at, models = struct.unpack_from("<i", data)[0], 4, []
    for _ in range(count):
        name = data[at : at + 16].split(b"\0")[0].decode("ascii")
        points, indices = struct.unpack_from("<ii", data, at + 16)
        at += 24
        vertices = [struct.unpack_from("<3f4B", data, at + 16 * i) for i in range(points)]
        at += 16 * points
        triangles = struct.unpack_from("<%di" % indices, data, at)
        at += 4 * indices
        models.append((name, vertices, triangles))
    return models


def write(path, models):
    out = bytearray(struct.pack("<i", len(models)))
    for name, vertices, triangles in models:
        out += name.encode("ascii").ljust(16, b"\0")
        out += struct.pack("<ii", len(vertices), len(triangles))
        for vertex in vertices:
            out += struct.pack("<3f4B", *vertex)
        out += struct.pack("<%di" % len(triangles), *triangles)
    open(path, "wb").write(out)


def shells(vertices, triangles):
    """Ordnet jedem Punkt die Nummer seines zusammenhaengenden Teilkoerpers zu."""
    parent = list(range(len(vertices)))

    def find(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i

    for i in range(0, len(triangles), 3):
        a, b, c = (find(k) for k in triangles[i : i + 3])
        parent[b] = a
        parent[find(c)] = a
    return [find(i) for i in range(len(vertices))]


def part(name, vertices, triangles, keep, lift):
    index, points = {}, []
    for i, vertex in enumerate(vertices):
        if keep[i]:
            index[i] = len(points)
            points.append((vertex[0], vertex[1] + lift) + tuple(vertex[2:]))
    return name, points, [index[i] for i in triangles if keep[i]]


def split():
    target = os.path.join(RESOURCES, "PlayerModels.bytes")
    result = [m for m in read(target) if not m[0].startswith(("newshin", "newfoot"))]
    for name, vertices, triangles in read(os.path.join(RESOURCES, "Lumen.bytes")):
        if name not in SHINS:
            continue
        shell = shells(vertices, triangles)
        front = {}
        for i, vertex in enumerate(vertices):
            front[shell[i]] = max(front.get(shell[i], -9), vertex[2])
        boot = [front[s] > TOE for s in shell]
        result.append(part(name, vertices, triangles, [not b for b in boot], 0))
        result.append(part(name.replace("shin", "foot"), vertices, triangles, boot, -ANKLE))
        print(name, sum(boot), "von", len(boot), "Punkten im Stiefel")
    write(target, result)


if __name__ == "__main__":
    split()
