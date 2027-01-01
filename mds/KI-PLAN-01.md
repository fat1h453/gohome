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

## 03 · Saugnapf und Finger im Optionsmenü

- **Was:** Die Saugnapfseite sitzt am Rand des Optionsterminals, der Drehregler rechts. Die Fingeranimationen bleiben realistisch: Daumen und Zeigefinger fassen den Mini-Drehregler von gegenüberliegenden Seiten und drehen ihn mit. Kein Finger dringt in irgendeiner Phase durchs Display. Die Finger sind gegliedert, in die Hand integriert und bewegen sich mit ihr, mit stimmigen Winkeln.
- **Modelle (Opus):** Hand mit Daumenballen und gegliederten Fingern, bei Bedarf neu; Posen für Saugnapf halten, Regler greifen und drehen; Saugnapf am Rand neu ausrichten.
- **Regler (Debug-Menü P):** Saugnapf-Position am Rand, Saugnapf-Drehung und -Abstand, Beugewinkel je Finger, Daumenstellung, Griffweite, Abstand zum Display, Drehtempo.
- **Abnahme:** Bilder jeder Pose frontal und seitlich bei 1280 × 800: Gummi am Rand, plan anliegend, kein Clipping, keine Lücke zwischen Finger und Hand. Beim Drehen per Controller bleiben beide Kuppen am Regler.

## Nachtrag · Erweiterte Grafik

Im gemeinsamen Optionsmenü führt **Graphics → Advanced graphics** zu sieben separat gespeicherten Schaltern. Namen, Vorgaben und Wechselwirkungen stehen in [[Debugmenu#Erweiterte Grafik im Pausenmenü]].

**Abnahme.** Mit Maus und Controller alle sieben Zeilen sowie beide unteren Schaltflächen erreichen. Eine Einstellung ändern, das Spiel neu starten und den Wert kontrollieren. Auf der Unterseite zurücksetzen und prüfen, dass Auflösung und Bildrate unverändert bleiben. Danach den Rückweg zur Grafikseite und zum Spiel prüfen.
