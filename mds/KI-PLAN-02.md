---
tags:
  - ki-auftrag
  - go-home
status: umgesetzt
stand: 2027-01-01
ziel: Steam Deck, 1280 × 800, 60 Bilder/s, Controller
---

# KI-Plan 02 · Stadt: Ruckler, Spiegel und Bilder

Rahmen und Stimmung: [[KI-PLAN]]. Ausführung: Sonnet (Messung, Code), Opus (Bildmotive, falls Modelle nötig).

Vor den Ausbauplänen 05 und 06 umsetzen, sonst verdeckt der Ausbau die Ursachen.

## 01 · Ruckler an der Schranke (Punkt 3)

- **Was:** Das Durchfahren der Schranke in Car City ruckelt. Ursache messen (Nachladen, Erzeugen, Sound, Zustandswechsel) und beheben.
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** keine neuen.
- **Abnahme:** Mehrfaches Durchfahren, auch das erste: keine Bildzeit über 16,7 ms durch die Schranke, Messwerte vorher und nachher in [[BUGFIXES]].

## 02 · Spiegel flüssig (Punkt 4)

- **Was:** Die Spiegelbilder sind wegen früherer FPS-Einbrüche sparsam gerendert. Spiegelbildrate erhöhen und die Kosten senken (Sichtprüfung, Auflösung, Auswahl der Objekte, nur nahe Spiegel).
- **Modelle (Opus):** keine
- **Regler (Debug-Menü P):** Spiegel-Bildrate, Spiegel-Auflösung, Reichweite, höchstens aktive Spiegel.
- **Abnahme:** Bewegung im Spiegel wirkt flüssig, 60 Bilder/s in der Stadt bei 1280 × 800, Messung mit FernPerf vorher und nachher.

## 03 · Bilder der Kamera-Bots und Werbebanner (Punkt 5)

- **Was:** Die Fotos des Kamera-Bots der Waschstraße und die Werbebanner zeigen nur den Rahmen. Bildinhalt wieder sichtbar machen.
- **Modelle (Opus):** Nur falls Bildflächen oder Motive fehlen.
- **Regler (Debug-Menü P):** Anzeigedauer der Fotos, Helligkeit, Wechselzeit der Banner.
- **Abnahme:** Jedes Foto und jedes Banner zeigt ein Motiv, auch im Windows-Player, nicht nur im Editor.
