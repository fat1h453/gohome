# KI-PLAN 05 · Intro, Weltraum und Kameraführung

Ausgangsstand ist der gemeinsame Projektstand 0b8d263 mit lokalen Änderungen aus den vier Aufträgen, ergänzt um KI-PLAN1-3-FINISHED.rar. Dieser Patch setzt diesen Stand voraus. Unity 6000.3.10f1.

Das Intro verwendet eine RGB-Karte mit 1024 × 512 Pixeln, Mipmaps, einstellbarer Schärfe und Detailgewichtung. Sechs zusätzliche Modellblöcke enthalten Mars, Venus, Mond, Saturn, Ringe und Komet. Der Schweif und die Trümmer nutzen vorhandene Ressourcen. Neugenerierung im Projektstamm mit `python Blender/build_sky.py --orbit`. Die Verteilung hat einen eigenen Seed. Der Weltgenerator bleibt unverändert.

P → Intro Flight, Story shortcuts und die bisherigen Story-Seiten bieten Sprünge. Diese wechseln den laufenden Spielzustand und können ungespeicherten Fortschritt verwerfen. B bzw. Escape lädt in der laufenden Debug-Filmsequenz den letzten Speicherstand. Der normale Start bleibt überspringbar. Der Startbildschirm hat eine eigene Überspringfunktion. Interaktive Kapitel behalten ihre Spielsteuerung. Die Sprünge sind keine isolierte Vorschau.

P → Quiet shots bietet getrennte Einstellungen für sieben Phasen. Die Kamera folgt aus der Distanz. Die Lautstärke wirkt auf die jeweiligen Kapitelquellen, Akzente und den Regen. Testen, ob alle Übergänge inklusive reduzierter Bewegung ohne Nahaufnahme funktionieren. Alle Sprünge einzeln mit Controller und Tastatur prüfen.

## Prüfung und Dateiliste

Die vier Quellen unterscheiden sich ausschließlich im jeweiligen Auftrag. Die gemeinsame Liste der geänderten Dateien und die Prüfgrenzen stehen in [KI-PLAN4-7-INSTALLATION.md](KI-PLAN4-7-INSTALLATION.md). Die statischen Prüfungen sind bestanden. Unity-Laufzeit, Bildqualität, Controller und Leistung sind noch offen.
