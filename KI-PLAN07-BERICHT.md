# KI-PLAN 07 · Schrottplatz und Stadt

Ausgangsstand ist der gemeinsame Projektstand 0b8d263 mit lokalen Änderungen aus den vier Aufträgen, ergänzt um KI-PLAN1-3-FINISHED.rar. Dieser Patch setzt diesen Stand voraus. Unity 6000.3.10f1.

Ab dem Aufsetzen verwenden die Szenen das Wetter des Schrottplatzes. Die zusätzlichen Gebäude der reichen Seite entfallen. Die Spielkamera übernimmt die letzte Kameraposition, Ausrichtung und Brennweite aus der Aufstehphase. Die Schranke steuert Wetter, Farbe und Musik über den gespeicherten Zustand barrierBroken. Die Prüfung umfasst auch Sprünge auf dem Highway. Nach dem Durchbruch erhalten Figur, Inuit und Motorrad getrennte lokale Regenschauer und eine eigene Farbkorrektur. Die Regenvolumen sind räumlich begrenzt. Bei dichtem Nebeneinander können Tropfen vor anderen Objekten sichtbar sein.

P → Yard Play enthält Übergabe, Niederschlag, Farbkorrektur, Überblendung und lokalen Regen. Der Editor-Test erzeugt Vorher-/Nachher-Bilder und prüft das geladene Schrankenflag in einer Simulation. Noch im Spiel prüfen, insbesondere Abprallen, Durchbrechen, tatsächliches Speichern und Laden, Innenräume, Fahrstuhl und Fahrzeuge direkt neben dem Motorrad.

## Prüfung und Dateiliste

Die vier Quellen unterscheiden sich ausschließlich im jeweiligen Auftrag. Die gemeinsame Liste der geänderten Dateien und die Prüfgrenzen stehen in [KI-PLAN4-7-INSTALLATION.md](KI-PLAN4-7-INSTALLATION.md). Die statischen Prüfungen sind bestanden. Unity-Laufzeit, Bildqualität, Controller und Leistung sind noch offen.
