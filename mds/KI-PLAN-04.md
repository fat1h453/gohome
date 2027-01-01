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

- **Was:** Bei der Bruchlandung explodiert der Roboter. Die restlichen Teile fliegen ins Weltall.
- **Modelle (Opus):** Roboterteile als getrennte Objekte (Kopf, Arme, Beine, Rumpf), Explosionseffekt.
- **Regler (Debug-Menü P):** Explosionsstärke, Flugweite, Rotation, Dauer, Lautstärke, Teilanzahl.
- **Abnahme:** Explosion und Flug der Teile ins Weltall sichtbar, keine Teile bleiben am Boden. Bei 1280 × 800 mit 60 Bildern/s geprüft.

