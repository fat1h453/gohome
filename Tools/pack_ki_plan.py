#!/usr/bin/env python3
# Packt KI-Pläne als RAR für einen externen Agenten. Aufruf: py -3 Tools/pack_ki_plan.py 2 3
import re
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
RAR = Path(r"C:\Program Files\WinRAR\Rar.exe")
PFADE = ["CLAUDE.md", ".gitignore", ".gitattributes", ".claude", "mds", "Tools", "Blender", "Unity"]
OHNE = re.compile(r"^Blender/(__pycache__/|.*\.(blend1|png)$)|^mds/\.obsidian/|^Unity/Assets/Unity/|\.rar$")
FENSTERLOS = 0x08000000

AUFTRAG = """# Auftrag: KI-Plan {nr} umsetzen

Dieses Archiv ist ein Ausschnitt des Projekts Where Is Home (Fernlicht), Stand `{stand}`.
In einen leeren Ordner entpacken und dort arbeiten.

## Lesen

1. `CLAUDE.md` und `mds/CLAUDE.md` (Arbeitsregeln)
2. `mds/KI-PLAN-{nr}.md` (der Auftrag). Nur diesen Plan umsetzen.

Die dort genannten Programmpfade gehören zum Rechner des Auftraggebers. Auf deinem die eigenen verwenden.
Unity-Version: 6000.3.10f1.

## Nicht enthalten

`Game-Build/`, `Unity/Library/` (erzeugt Unity selbst), Logs, Android-Build. Keinen Windows-Build erzeugen.

## Rückgabe: `KI-PLAN{nr}-ERGEBNIS.rar`

- Nur geänderte und neue Dateien, Pfade relativ zum Projektstamm, ohne umschließenden Ordner.
- Zu jeder neuen Datei unter `Unity/Assets/` die `.meta`. Vorhandene GUIDs nicht ändern.
- Keine `Library/`, Logs, `__pycache__`, `.blend1` und nicht diese Auftragsdatei.
- Möglichst nichts löschen oder umbenennen, Entpacken entfernt keine Dateien.
- Modelländerungen immer auch in den Skripten unter `Blender/`, damit sich `.bytes` neu erzeugen lassen.
- `KI-PLAN{nr}-BERICHT.md` beilegen: Ausgangsstand, geänderte Dateien, Prüfungen mit Ergebnis, nicht Geprüftes.
"""


def git(*args):
    aus = subprocess.run(["git", "-c", "core.quotepath=false", *args], cwd=ROOT, check=True,
                         capture_output=True, creationflags=FENSTERLOS)
    return aus.stdout.decode("utf-8").strip()


def rar(*args):
    subprocess.run([str(RAR), *args], cwd=ROOT, check=True, creationflags=FENSTERLOS)


def packe(nr, tmp):
    if not (ROOT / "mds" / f"KI-PLAN-{nr}.md").is_file():
        sys.exit(f"mds/KI-PLAN-{nr}.md fehlt")

    dateien = git("ls-files", "-co", "--exclude-standard", "--", *PFADE).splitlines()
    dateien = [d for d in dateien if not OHNE.search(d) and (ROOT / d).is_file()]
    liste = tmp / "liste.txt"
    liste.write_text("\n".join(dateien), encoding="utf-8")

    stand = git("rev-parse", "--short", "HEAD")
    if git("status", "--porcelain"):
        stand += " mit nicht committeten Änderungen"
    auftrag = tmp / f"KI-PLAN{nr}-AUFTRAG.md"
    auftrag.write_text(AUFTRAG.format(nr=nr, stand=stand), encoding="utf-8")

    ziel = ROOT / f"KI-PLAN{nr}.rar"
    ziel.unlink(missing_ok=True)
    rar("a", "-m5", "-scfl", "-idq", ziel.name, f"@{liste}")
    rar("a", "-ep", "-idq", ziel.name, str(auftrag))
    rar("t", "-idq", ziel.name)
    print(f"{ziel.name}: {len(dateien) + 1} Dateien, {ziel.stat().st_size / 1048576:.0f} MB, Test ok, Stand {stand}")


if __name__ == "__main__":
    if not sys.argv[1:]:
        sys.exit("Aufruf: py -3 Tools/pack_ki_plan.py 2 3")
    with tempfile.TemporaryDirectory() as ordner:
        for arg in sys.argv[1:]:
            packe(f"{int(arg):02d}", Path(ordner))
