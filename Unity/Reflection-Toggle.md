# Reflection Toggle

## Installation

Unity schließen. Den Ordner Assets aus diesem Update mit dem vorhandenen Assets-Ordner im Projektstamm neben Packages und ProjectSettings zusammenführen. Die gleichnamigen Dateien überschreiben. Die elf zugehörigen Meta-Dateien enthalten die GUIDs aus dem hochgeladenen Projekt. Unity 6000.3.10f1 öffnen und die Shader neu importieren lassen. Für einen eigenständigen Player einen neuen Build erstellen.

## Bedienung

ESC → Graphics öffnen. Rechts unter Advanced graphics zeigt Reflection Toggle den aktuellen Modus. Ein Klick oder A am Controller wechselt den Modus. Auf der Unterseite Advanced graphics steht dieselbe Auswahl unter Color grading.

- **Normal** ist die Vorgabe. Die Stadtspiegel zeigen einen blickabhängigen Horizont und Glanz. Das Meer behält seinen bisherigen Glanz. Für beides entfällt die zusätzliche Umgebungskamera.
- **Planar** zeigt die gespiegelte Szene auf den Stadtspiegeln und am Meer in Küstennähe. Sichtbare Stadtspiegel teilen sich bis zu 30 Aktualisierungen pro Sekunde bei maximal 256 Pixeln Breite. Simple graphics reduziert die Grenzen auf 15 und 160 Pixel.

Das Spiel speichert die Wahl sofort unter `fernlicht.screen.reflectionMode`. Ein vorhandener Wert wird übernommen. Reset graphics wählt Normal. Die sieben weiteren Grafikeffekte behalten ihre eigenen Schlüssel.

## Prüfen

1. Im freien Stadtverkehr unter P → City Photos prüfen, dass Live mirrors eingeschaltet ist. Einen Standspiegel von vorn betrachten und den Modus wechseln. In Planar sollen vorbeifahrende Autos im Spiegel sichtbar sein.
2. Im anderen Grafikmenü und nach einem Neustart denselben Modus kontrollieren. Reset graphics muss wieder Normal anzeigen.
3. Am Ufer beide Modi vergleichen. In der Waschstraße bleiben Kamerabot und Vergleichsspiegel in beiden Modi aktiv. Der Handspiegel beim Vorher-Nachher-Vergleich eignet sich deshalb nicht zum Prüfen des Umschalters.
4. Im Unity-Editor prüft FernHolo.AdvancedGraphics das Speichern, Laden und Zurücksetzen. Für die Leistungsprüfung dieselbe Fahrt mit beiden Modi im Profiler aufzeichnen.

## Shader

BiomeLens und Painting verwenden für den Wechsel der Radien und Pinselrichtungen keinen ganzzahligen Restoperator mehr. Island liest die Schattenhöhe mit expliziter Mip-Stufe 0. Die Regenringe verwenden eine Ebene bei Simple graphics und drei Ebenen im normalen Grafikmodus.
