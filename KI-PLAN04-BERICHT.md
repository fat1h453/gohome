# KI-PLAN 04 · Bruchlandung und Erde

Ausgangsstand ist der gemeinsame Projektstand 0b8d263 mit lokalen Änderungen aus den vier Aufträgen, ergänzt um KI-PLAN1-3-FINISHED.rar. Dieser Patch setzt diesen Stand voraus. Unity 6000.3.10f1.

Die Erdkamera berücksichtigt die Kronenbreite und den Höhenabstand. Bleibt die Sicht zu schlecht, prüft sie einen Standort oberhalb der Kronen. Der Roboter zerfällt am Aufprall in getrennte Modelle. Die Teile beschleunigen nach oben und verschwinden. Nach dem Aufwachen stehen das Speicherterminal und der Schlüsselarm spielmechanisch wie zuvor zur Verfügung. Die alten Landebahnen von Arm und Kopf werden für den Effekt nicht mehr benutzt.

P → Robot Crash. Für die Visualisierung der Sichtachse zusätzlich die vorhandenen Earth-Regler verwenden. Der Editor-Test misst die Sicht in fünf Welten und rendert den Aufprall. Die tatsächliche Sicht und die Flugkurven sind im Editor zu beurteilen.

## Prüfung und Dateiliste

Die vier Quellen unterscheiden sich ausschließlich im jeweiligen Auftrag. Die gemeinsame Liste der geänderten Dateien und die Prüfgrenzen stehen in [KI-PLAN4-7-INSTALLATION.md](KI-PLAN4-7-INSTALLATION.md). Die statischen Prüfungen sind bestanden. Unity-Laufzeit, Bildqualität, Controller und Leistung sind noch offen.
