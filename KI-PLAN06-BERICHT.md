# KI-PLAN 06 · Alarm und SOS

Ausgangsstand ist der gemeinsame Projektstand 0b8d263 mit lokalen Änderungen aus den vier Aufträgen, ergänzt um KI-PLAN1-3-FINISHED.rar. Dieser Patch setzt diesen Stand voraus. Unity 6000.3.10f1.

Die Roboterquelle gibt zwei prozedurale, nicht geloopte Signale ab. Der Alarm wechselt die Tonhöhe. SOS verwendet drei kurze, drei lange und drei kurze Impulse. Ein eigener Abspielkanal stoppt bei Niederlage oder Abbruch. P → Intro Sound bietet beide Testknöpfe, zwei Lautstärken und den Abstand zwischen den Signalen.

Die Zeitrechnung wurde separat bei 30, 60, 90 und 144 Schritten pro Sekunde und den Geschwindigkeiten 0,4, 1 und 3 überprüft. Bei 20 Sekunden Kampf und 3,3 Sekunden Intervall ergeben sich sieben Auslösungen. Die berechneten Pufferlängen betragen 27.000 bzw. 48.600 Samples bei 24 kHz. Klang und Mischpegel müssen noch im Spiel geprüft werden.

## Prüfung und Dateiliste

Die vier Quellen unterscheiden sich ausschließlich im jeweiligen Auftrag. Die gemeinsame Liste der geänderten Dateien und die Prüfgrenzen stehen in [KI-PLAN4-7-INSTALLATION.md](KI-PLAN4-7-INSTALLATION.md). Die statischen Prüfungen sind bestanden. Unity-Laufzeit, Bildqualität, Controller und Leistung sind noch offen.
