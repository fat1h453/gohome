---
tags:
  - ki-auftrag
  - go-home
status: offen
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 01 · Chareditor und Menüs

Teil von [[KI-PLAN]]. Stand 01.01.2027. Vor der Umsetzung [[CLAUDE]] lesen.

## 01 · Zahnrad im Chareditor

- **Was:** Das Zahnrad im Chareditor ist anklickbar und zeigt beim Überfahren einen Hovereffekt wie der Würfel. Es öffnet dasselbe Optionsmenü wie während des Spiels.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Hover-Helligkeit, Hover-Skalierung, Klickton-Lautstärke.
- **Abnahme:** Per Maus und Controller anwählbar, Hover sichtbar, Menü identisch mit dem Gameplay-Optionsmenü. Bei 1280 × 800 geprüft.

## 02 · Roboterarme im Zoommodus vor dem Menü

- **Was:** Bugfix: Im Zoommodus clippen die Roboterarme nicht mehr durch das Menü. Das Menü liegt korrekt vor allem dahinter.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Armabstand zur Kamera im Zoom, Tiefenversatz des Menüs.
- **Abnahme:** Im Zoom und bei Menübedienung erscheinen keine Arme durch das Menü. Geprüft mit Controller bei 1280 × 800.

