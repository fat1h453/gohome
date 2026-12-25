# Entwickler-Übersicht

Kurzer Einstieg in den Code von Fernlicht / Go Home. Bedienung und Installation stehen in `README.txt`, der Arbeitsplan in `KI-PLAN.md`.

## Werkzeuge

- Unity 6000.3.10f1 mit Windows Build Support
- Blender 5.3.1
- Zielplattformen: Windows und Steam Deck. Auf dem Steam Deck läuft der Windows-Build über Proton.

## Aufbau des Codes

Das Spiel besteht aus einer einzigen Unity-Komponente, `Fernlicht`. Sie ist als `partial class` auf mehrere Dateien unter `Unity/Assets/Scripts` verteilt. Alle Dateien gehören zur selben Klasse und teilen sich ihre Variablen.

| Ordner | Inhalt |
|---|---|
| `Fernlicht.cs` | Start (`Awake`), Hauptschleife (`Update`, `Tick`, `Sim`), Pause und Neustart |
| `Core` | Spielzustand, Konstanten, Datentypen, Mathematik, Speichern |
| `World` | Weltgenerierung, Weltdaten, Kollision, Klima und Wetter |
| `Player` | Bewegung, Interaktion, Gesundheit, Kampf, Aussehen, Animation |
| `Creatures` | Tiere, Inuit und ihre Darstellung |
| `Rendering` | Bildaufbau, Kamera, Figuren, Partikel |
| `Audio` | Klänge und Mischung |
| `UI` | Introscreen, Optionen, Kompass, Sprechblasen, Hologramm, Figureneditor, Menünavigation |
| `Input` | Tastatur, Controller und Touch |
| `Debug` | Debug-Menü und Einstellwerte |

`Fernlicht.cs` muss seinen Namen und seine `.meta`-Datei behalten. Die Szene `Lumen.unity` verweist darauf.

## Ablauf eines Bildes

1. `Update` liest die Eingaben und gibt sie an `InputFrame` weiter.
2. `Tick` führt `Sim` in festen Schritten von 1/90 Sekunde aus. Das Spielverhalten hängt dadurch nicht von der Bildrate ab.
3. `Sim` berechnet Bewegung, Biene, Interaktion, Klima, Tiere und Kampf.
4. `DrawScene` zeichnet alle Modelle direkt mit `Graphics.DrawMesh`. Für Modelle gibt es keine GameObjects und keine Prefabs.
5. `OnGUI` zeichnet Menüs und Anzeigen.

## Regeln, die nicht brechen dürfen

- **Reihenfolge der Weltdaten:** `Rand` ist der Zufallsgenerator des Seeds. Ein zusätzlicher Aufruf, ein verschobenes `Prop(...)` oder ein neues `Beast(...)` verändert alle bekannten Seeds.
- **Zufall im Spiel:** `Rand` nutzt den Seed nur zwischen `Roll` und dem Ende von `Layout`. Danach steht `layoutState` auf 0, und `Rand` liefert normale Unity-Zufallszahlen. Aufrufe während des Spiels verändern die Welt also nicht.
- **Reihenfolge der Tiere:** Code greift über feste Nummern auf `creatures` zu, zum Beispiel 7 bis 9 für Wölfe und 13 für den Gorilla. Neue Tiere nur am Ende von `Layout` ergänzen und `Ambush` beachten, das ab Nummer 21 Krabben erwartet.
- **Greifhaken-Route:** Das Tor und die fünf Plattformen drehen sich gemeinsam mit der Wüste. Sie müssen in Reihenfolge erreichbar bleiben, die Reichweite beträgt 37 Meter.
- **Konstanten:** Die Werte in `Core/Fernlicht.Constants.cs` stehen teilweise in Spielständen und dürfen sich nicht ändern.
- **Einstellwerte:** `ToolValues` und `toolNames` müssen dieselbe Reihenfolge haben.

## Neuen Einstellwert ergänzen

1. Feld mit Vorgabe in der Klasse `Tuning` anlegen (`Debug/Fernlicht.Tuning.cs`).
2. In `toolNames`, `ToolValues`, `LoadTuning` und `Preset` ergänzen.
3. Regler in `DrawDebugMenu` hinzufügen.

## Speicherdaten

Alles liegt in den Unity-PlayerPrefs:

- `fernlicht.*`: Spielstand, Fertigkeiten, Aussehen, Lautstärken und Anzeigegrößen
- `nacht.*`: letzte sichere Position
- `solstice.*`: automatisch gespeicherte Einstellwerte aus dem Debug-Menü
- `aurora.*`: ausdrücklich gespeichertes Preset

## Modelle und Bewegungen

- `Lumen.bytes` enthält alle Modelle. Den Aufbau beschreibt `LoadMeshes`.
- `RunCycle.csv` enthält 120 Bilder mit je 79 Bewegungskanälen und wird mit `Blender/bake_motion.py` aus `Fernlicht.blend` erzeugt.

## Headless bauen

```
"C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -quit -projectPath Unity -buildTarget Win64 -executeMethod FernBuild.Windows -logFile Unity-Build.log
```

Das Projekt darf dabei nicht im Unity-Editor geöffnet sein. Das Ergebnis liegt in `Windows/Fernlicht.exe`.

## Headless prüfen

```
"C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -quit -projectPath Unity -executeMethod FernCheck.Run -logFile check.log
```

`Assets/Editor/FernCheck.cs` prüft, ob bekannte Seeds dieselbe Welt ergeben, ob die Greifhaken-Route erreichbar ist und ob sich die Quest abschließen lässt. Vor jedem Commit ausführen. Neue Schaltflächen und Regler in Menüs mit `MenuButton`, `MenuSlider` und `MenuToggle` anlegen, sonst sind sie mit dem Controller nicht erreichbar.
