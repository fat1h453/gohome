"""Baut nur die Spenderautos ohne Motorhaube und ersetzt sie in Unity/Assets/Resources/VehicleModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_nohood.py
Optional hinter "--": anderer Zielpfad.

Die Formen stehen in build_vehicles.py (engine_bay, junk_car, little_car). Alle anderen Eintraege der Datei bleiben
Byte fuer Byte gleich. Zu beiden Autos entsteht auch das Fernmodell mit "~" am Namen.
"""
import os

HOME = os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(HOME, "build_vehicles.py"), encoding="utf-8") as cars:
    exec(compile(cars.read().split("\njunk_car()\n")[0], "build_vehicles.py", "exec"))
with open(os.path.join(HOME, "build_far_models.py"), encoding="utf-8") as far:
    exec(compile(far.read().split("models = read(")[0], "build_far_models.py", "exec"))


def entries(path):
    """Modelldatei als Liste aus (Name, rohe Bytes)."""
    data = open(path, "rb").read()
    at, found = 4, []
    for _ in range(struct.unpack_from("<i", data)[0]):
        n, m = struct.unpack_from("<ii", data, at + 16)
        size = 24 + 16 * n + 4 * m
        found.append((data[at : at + 16].rstrip(b"\0").decode("ascii"), data[at : at + size]))
        at += size
    if at != len(data):
        raise RuntimeError("Modelldatei beschaedigt: " + path)
    return found


junk_car(hood=False)
little_car(hood=False)
args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(RESOURCES, "VehicleModels.bytes")
part = target + ".part"
lumen.save(part, [m.build() for m in models])
fresh = entries(part)
near = read(part)
lumen.save(part, [simplify(name, *near[name], 0.16) for name in near])
fresh += entries(part)
os.remove(part)
names = {name for name, _ in fresh}
result = [e for e in entries(target) if e[0] not in names] + fresh
open(target, "wb").write(struct.pack("<i", len(result)) + b"".join(raw for _, raw in result))
print("ersetzt:", target, len(result), "Modelle")
