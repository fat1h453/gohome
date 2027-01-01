---
tags:
  - ki-auftrag
  - go-home
status: offen
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 04 · Bruchlandung und Erde

Teil von [[KI-PLAN]]. Stand 01.01.2027. Vor der Umsetzung [[CLAUDE]] lesen.

## 01 · Erde nach der Bruchlandung sichtbar

- **Was:** Bugfix: Nach der Flugzeugbruchlandung dürfen Baumkronen die Erde nicht komplett verdecken, sodass die Kameraanimation sie sieht. Die Biome sind zufallsgeneriert, die Lösung gilt daher für alle.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Mindestabstand der Baumkronen zur Sichtlinie, Kameraanfangshöhe.
- **Abnahme:** Für mehrere zufällige Seeds und Biome ist die Erde in der Kameraanimation sichtbar. Bei 1280 × 800 geprüft.

## 02 · Roboter explodiert bei der Bruchlandung

- **Was:** Bei der Bruchlandung explodiert der Roboter. Speicherarm und Terminal bleiben erhalten. Die übrigen Teile fliegen fort und verglühen.
- **Modelle (Opus):** Roboterteile als getrennte Objekte (Kopf, Arme, Beine, Rumpf), Explosionseffekt.
- **Regler (Debug-Menü P):** Explosionsstärke, Flugweite, Rotation, Dauer, Lautstärke, Teilanzahl.
- **Abnahme:** Explosion und beide Landungen bleiben im Bild. Am Speicherplatz stimmen Lage und Ausrichtung mit dem anschließenden Spiel überein. Ziel sind 60 Bilder/s bei 1280 × 800. Die Messung steht aus.

## Nachtrag · Selbstopfer und Übergabe

1. **Vor dem Treffer** stellt der Roboter 1,45 s vor dem Einschlag das Feuer ein. Er hebt sich aus der Mulde, umfasst die geschlossene Kabine und fängt den Schuss mit seinem Rücken ab.
2. **Beim Absturz** zieht er die Arme enger um die Spielfigur und schließt kurz vor dem Aufprall die Augen. Die Haltung soll seine Entscheidung auch ohne Dialog vermitteln.
3. **Nach der Explosion** folgt die Kamera der Mitte zwischen dem linken Unterarm und dem Kopf. Der Arm erreicht nach 1,25 s den Platz am Speicherknopf und federt nach. Nach 1,6 s schwebt der Kopf als Terminal an seinem tatsächlichen Standort. Das sind die Standardzeiten.
4. **Beim Aufwachen** müssen Knopf, Arm und Terminal ohne sichtbaren Sprung nutzbar sein. Mit kurzen und langen Flugzeiten, reduzierter Bewegung und mehreren Welten prüfen. Siehe [[BUGFIXES]].
