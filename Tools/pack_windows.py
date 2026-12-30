"""Stellt den Windows-Player in Game-Build ohne Unity-Editor aus dem Quellstand zusammen.

Voraussetzungen: ein vorhandener Mono-Player derselben Unity-Version in Game-Build, das .NET SDK 8.
Ablauf: C#-Quellen mit Roslyn gegen die Player-Bibliotheken übersetzen, Assembly-CSharp.dll ersetzen und neue
oder geänderte Dateien aus Unity/Assets/Resources (.bytes, .csv, .wav) in resources.assets eintragen.
Grenzen: Shader, Texturen, Szene und ProjectSettings übernimmt das Werkzeug nicht. Neue Klänge liegen als
PCM vor. Serialisierte Felder von Fernlicht dürfen sich nicht ändern. Dafür bleibt Unity zuständig.

Aufruf: py -3 Tools/pack_windows.py [--build ORDNER] [--dll FERTIGE.dll] (Linux: python3)
"""

import argparse
import glob
import os
import shutil
import struct
import subprocess
import tempfile
import wave

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEXT, AUDIO, MANAGER = 49, 83, 147
RATES = {8000: 1, 11025: 3, 16000: 5, 22050: 6, 24000: 7, 32000: 8, 44100: 9, 48000: 10}


def align(data, size):
    return data + b"\0" * (-len(data) % size)


def text(value):
    raw = value.encode("utf-8")
    return align(struct.pack("<i", len(raw)) + raw, 4)


class Assets:
    """Unity-Datei der Version 22 ohne Typbäume. Es wird nur angehängt, bestehende Daten bleiben liegen."""

    def __init__(self, path):
        self.path = path
        raw = open(path, "rb").read()
        self.meta_size, self.size, self.offset = struct.unpack(">IQQ", raw[20:40])
        assert struct.unpack(">I", raw[8:12])[0] == 22 and raw[16] == 0, "unbekanntes Dateiformat"
        self.head = raw[:48]
        self.meta = raw[48 : 48 + self.meta_size]
        self.data = bytearray(raw[self.offset : self.size])
        self._read()

    def _read(self):
        m, p = self.meta, 0
        p = m.index(b"\0") + 1 + 4
        assert m[p] == 0, "Typbäume werden nicht unterstützt"
        count = struct.unpack_from("<i", m, p + 1)[0]
        p += 5
        self.types = []
        for _ in range(count):
            kind, _, script = struct.unpack_from("<iBh", m, p)
            p += 7 + (16 if kind == 114 else 0) + 16
            self.types.append(kind)
        self.table = p
        count = struct.unpack_from("<i", m, p)[0]
        p += 4
        self.objects = {}
        for _ in range(count):
            p = (p + 3) & ~3
            key, start, size, kind = struct.unpack_from("<qQIi", m, p)
            self.objects[key] = [start, size, kind]
            p += 24
        self.rest = m[p:]
        q = p
        count = struct.unpack_from("<i", m, q)[0]
        q += 4
        for _ in range(count):
            q = ((q + 4 + 3) & ~3) + 8
        count = struct.unpack_from("<i", m, q)[0]
        q += 4
        self.externals = []
        for _ in range(count):
            q = m.index(b"\0", q) + 1 + 20
            end = m.index(b"\0", q)
            self.externals.append(m[q:end].decode())
            q = end + 1

    def get(self, key):
        start, size, _ = self.objects[key]
        return bytes(self.data[start : start + size])

    def of(self, kind):
        return [k for k, o in self.objects.items() if self.types[o[2]] == kind]

    def put(self, key, value, kind):
        old = self.objects.get(key)
        if old and len(value) <= old[1]:
            start = old[0]
            self.data[start : start + len(value)] = value
        else:
            self.data += b"\0" * (-len(self.data) % 16)
            start = len(self.data)
            self.data += value
        self.objects[key] = [start, len(value), self.types.index(kind)]

    def save(self):
        meta = self.meta[: self.table] + struct.pack("<i", len(self.objects))
        for key in sorted(self.objects):
            meta = align(meta, 4) + struct.pack("<qQIi", key, *self.objects[key])
        # Hinter der Objektliste bleibt die Ausrichtung auf vier Byte erhalten
        assert (len(meta) - (len(self.meta) - len(self.rest))) % 4 == 0
        meta += self.rest
        offset = (48 + len(meta) + 15) & ~15
        size = offset + len(self.data)
        head = self.head[:20] + struct.pack(">IQQ", len(meta), size, offset) + self.head[40:]
        with open(self.path, "wb") as f:
            f.write((head + meta).ljust(offset, b"\0") + self.data)


def name_of(raw):
    size = struct.unpack_from("<i", raw)[0]
    return raw[4 : 4 + size].decode("utf-8"), (4 + size + 3) & ~3


def lines(asset):
    """Inhalt eines TextAsset ohne Längenangabe und ohne den Unterschied zwischen CRLF und LF."""
    start = name_of(asset)[1] + 4 if asset else 0
    return asset[start:].replace(b"\r", b"").rstrip(b"\0")


def sound_bank(path):
    """PCM16 als FMOD-Bank (FSB5) mit genau einem Klang."""
    with wave.open(path) as w:
        assert w.getsampwidth() == 2, path + ": nur 16 Bit"
        channels, rate, frames = w.getnchannels(), w.getframerate(), w.getnframes()
        pcm = w.readframes(frames)
    sample = RATES[rate] << 1 | (channels - 1) << 5 | frames << 34
    body = align(pcm, 32)
    head = struct.pack("<4s6I", b"FSB5", 1, 1, 8, 0, len(body), 2) + bytes(32)
    bank = align(head + struct.pack("<Q", sample), 4)
    return bank + body, channels, rate, frames / rate


def audio_clip(name, channels, rate, length, offset, size):
    return (
        text(name)
        + struct.pack("<iiiif", 0, channels, rate, 16, length)
        + align(struct.pack("<B", 0), 4)
        + struct.pack("<i", 0)
        + struct.pack("<BBBB", 1, 0, 1, 0)
        + text("resources.resource")
        + struct.pack("<qq", offset, size)
        + struct.pack("<i", 0)
    )


def find_compiler():
    """Liefert dotnet und den csc.dll des neuesten SDK, unter Windows wie unter Linux."""
    roots = [os.environ.get("DOTNET_ROOT")]
    found = shutil.which("dotnet")
    if found:
        roots.append(os.path.dirname(os.path.realpath(found)))
    roots += [
        os.path.join(os.environ.get("ProgramFiles", r"C:\Program Files"), "dotnet"),
        "/usr/lib/dotnet",
        "/usr/share/dotnet",
    ]
    program = "dotnet.exe" if os.name == "nt" else "dotnet"
    for root in filter(None, roots):
        host = os.path.join(root, program)
        compilers = glob.glob(os.path.join(glob.escape(root), "sdk/*/Roslyn/bincore/csc.dll"))
        if os.path.isfile(host) and compilers:
            # Nach Zahlen ordnen, sonst läge SDK 10 vor SDK 8
            return host, max(compilers, key=sdk_version)
    raise SystemExit(".NET SDK fehlt")


def sdk_version(compiler):
    name = os.path.normpath(compiler).split(os.sep)[-4]
    return [int(part) for part in name.split("-")[0].split(".")]


def compile_scripts(managed, target):
    host, compiler = find_compiler()
    lines = [
        '-r:"%s"' % f
        for f in sorted(glob.glob(glob.escape(managed) + "/*.dll"))
        if os.path.basename(f) != "Assembly-CSharp.dll"
    ]
    lines += sorted(
        glob.glob(os.path.join(glob.escape(ROOT), "Unity/Assets/Scripts/**/*.cs"), recursive=True)
    )
    defines = (
        "UNITY_6000,UNITY_6000_3,UNITY_6000_3_OR_NEWER,UNITY_6000_0_OR_NEWER,UNITY_STANDALONE,"
        "UNITY_STANDALONE_WIN,UNITY_64,ENABLE_MONO,ENABLE_LEGACY_INPUT_MANAGER,NET_STANDARD_2_1,NET_STANDARD"
    )
    with tempfile.NamedTemporaryFile("w", suffix=".rsp", encoding="utf-8", delete=False) as f:
        f.write("\n".join(l if l.startswith("-r:") else '"%s"' % l for l in lines))
    try:
        subprocess.run(
            [host, compiler, "-noconfig", "-nologo", "-nostdlib+", "-langversion:9.0"]
            + ["-target:library", "-optimize+", "-debug-", "-deterministic", "-define:" + defines]
            + ["-nowarn:0169,0649,0414,1701,1702", "-out:" + target, "@" + f.name],
            check=True,
            # Ohne eigenes Fenster, damit Vollbildspiele den Fokus behalten
            creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0),
        )
    finally:
        os.remove(f.name)


def pack_resources(data):
    assets = Assets(os.path.join(data, "resources.assets"))
    main = Assets(os.path.join(data, "globalgamemanagers"))
    stream = os.path.join(data, "resources.resource")
    folder = os.path.join(ROOT, "Unity/Assets/Resources")
    manager = main.of(MANAGER)[0]
    raw = main.get(manager)
    count, p, paths = struct.unpack_from("<i", raw)[0], 4, []
    for _ in range(count):
        path, step = name_of(raw[p:])
        paths.append((path, *struct.unpack_from("<iq", raw, p + step)))
        p += step + 12
    tail = raw[p:]
    here = main.externals.index("resources.assets") + 1
    # Ein Pfad kann mehrfach vorkommen, etwa Breath als Shader und als Klang
    known = {
        (path, assets.types[assets.objects[key][2]]): key
        for path, place, key in paths
        if place == here
    }
    changed = []
    for file in sorted(glob.glob(glob.escape(folder) + "/**/*", recursive=True)):
        stem, ending = os.path.splitext(os.path.relpath(file, folder).replace(os.sep, "/"))
        if ending not in (".bytes", ".csv", ".txt", ".wav"):
            continue
        path, name = stem.lower(), os.path.basename(stem)
        old = known.get((path, AUDIO if ending == ".wav" else TEXT))
        key = old or max(assets.objects) + 1
        if ending == ".wav":
            if old:
                clip = assets.get(key)
                _, at = name_of(clip)
                if struct.unpack_from("<i", clip, len(clip) - 4)[0] != 0:
                    continue  # von Unity gepackt, unverändert
            bank, channels, rate, length = sound_bank(file)
            if old:
                offset, size = struct.unpack_from("<qq", clip, len(clip) - 20)
                with open(stream, "rb") as f:
                    f.seek(offset)
                    if f.read(size) == bank:
                        continue
            with open(stream, "ab") as f:
                f.write(b"\0" * (-f.tell() % 32))
                offset = f.tell()
                f.write(bank)
            assets.put(key, audio_clip(name, channels, rate, length, offset, len(bank)), AUDIO)
        else:
            body = open(file, "rb").read()
            value = text(name) + align(struct.pack("<i", len(body)) + body, 4)
            before = assets.get(key) if old else b""
            if before == value or ending == ".csv" and lines(before) == lines(value):
                continue
            assets.put(key, value, TEXT)
        if not old:
            paths.append((path, here, key))
        changed.append(stem + ending)
    if changed:
        raw = struct.pack("<i", len(paths))
        for path, place, key in sorted(paths, key=lambda e: e[0].encode()):
            raw += text(path) + struct.pack("<iq", place, key)
        main.put(manager, raw + tail, MANAGER)
        main.save()
        assets.save()
    return changed


def main():
    options = argparse.ArgumentParser()
    options.add_argument("--build", default=os.path.join(ROOT, "Game-Build"))
    options.add_argument("--dll", help="fertige Assembly statt eigener Übersetzung")
    options = options.parse_args()
    data = os.path.join(options.build, "Fernlicht_Data")
    target = os.path.join(data, "Managed", "Assembly-CSharp.dll")
    if options.dll:
        with open(options.dll, "rb") as a, open(target, "wb") as b:
            b.write(a.read())
    else:
        with tempfile.TemporaryDirectory() as temp:
            fresh = os.path.join(temp, "Assembly-CSharp.dll")
            compile_scripts(os.path.join(data, "Managed"), fresh)
            with open(fresh, "rb") as a, open(target, "wb") as b:
                b.write(a.read())
    print("Assembly:", os.path.getsize(target), "Byte")
    print("Ressourcen:", ", ".join(pack_resources(data)) or "unverändert")


if __name__ == "__main__":
    main()
